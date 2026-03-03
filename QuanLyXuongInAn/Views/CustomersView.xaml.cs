using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using QuanLyXuongInAn.Models;

namespace QuanLyXuongInAn.Views
{
    public partial class CustomersView : UserControl
    {
        private string connectionString = ConfigurationManager.ConnectionStrings["DB"].ConnectionString;
        private List<Customer> customers = new List<Customer>();
        private List<Customer> filteredCustomers = new List<Customer>();

        public CustomersView()
        {
            InitializeComponent();
            LoadCustomers();
        }

        // Helper method to log actions to LichSu table within a transaction
        private void LogToHistory(string content, SqlConnection conn, SqlTransaction transaction)
        {
            SqlCommand cmd = new SqlCommand(
                "INSERT INTO LichSu (NoiDung) VALUES (@NoiDung)", conn, transaction);
            cmd.Parameters.AddWithValue("@NoiDung", content);
            cmd.ExecuteNonQuery();
        }

        private void LoadCustomers()
        {
            customers.Clear();
            filteredCustomers.Clear();

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                // Only load customers where HoatDong is not 0
                SqlCommand cmd = new SqlCommand("SELECT Id, Ten, DiaChi, SoDienThoai, HoatDong FROM KhachHang WHERE HoatDong != 0", conn);
                SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    var customer = new Customer
                    {
                        Id = reader.GetInt32(0),
                        Ten = reader.GetString(1),
                        DiaChi = reader.IsDBNull(2) ? null : reader.GetString(2),
                        SoDienThoai = reader.IsDBNull(3) ? null : reader.GetString(3),
                        HoatDong = reader.GetInt32(4)
                    };
                    customers.Add(customer);
                    filteredCustomers.Add(customer);
                }
                reader.Close();
            }

            dgCustomers.ItemsSource = null;
            dgCustomers.ItemsSource = filteredCustomers;
            txtTotalCustomers.Text = filteredCustomers.Count.ToString();
        }

        private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            string searchText = txtSearch.Text.Trim().ToLower();
            filteredCustomers = customers
                .Where(c => c.Ten.ToLower().Contains(searchText))
                .ToList();

            dgCustomers.ItemsSource = null;
            dgCustomers.ItemsSource = filteredCustomers;
            txtTotalCustomers.Text = filteredCustomers.Count.ToString();
        }

        private void UpdateCustomer(Customer customer)
        {
            if (!ValidateCustomer(customer, isUpdate: true)) return;

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        SqlCommand cmd = new SqlCommand(
                            "UPDATE KhachHang SET Ten=@Ten, DiaChi=@DiaChi, SoDienThoai=@SoDienThoai WHERE Id=@Id", conn, transaction);
                        cmd.Parameters.AddWithValue("@Ten", customer.Ten);
                        cmd.Parameters.AddWithValue("@DiaChi", (object)customer.DiaChi ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@SoDienThoai", (object)customer.SoDienThoai ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Id", customer.Id);
                        cmd.ExecuteNonQuery();

                        // Log update action
                        LogToHistory($"Cập nhật khách hàng {customer.Ten}", conn, transaction);

                        transaction.Commit();
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        MessageBox.Show($"Lỗi khi cập nhật khách hàng: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                }
            }

            LoadCustomers();
        }

        private void DeleteCustomer(int id, string customerName)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        // Check if customer has any invoices
                        SqlCommand checkCmd = new SqlCommand("SELECT COUNT(*) FROM DonHang WHERE IdKhachHang = @Id", conn, transaction);
                        checkCmd.Parameters.AddWithValue("@Id", id);
                        int countHoaDon = (int)checkCmd.ExecuteScalar();

                        SqlCommand cmd;
                        string logMessage;
                        if (countHoaDon > 0)
                        {
                            // If customer has invoices, set HoatDong = 0
                            cmd = new SqlCommand("UPDATE KhachHang SET HoatDong = 0 WHERE Id = @Id", conn, transaction);
                            logMessage = $"Ngừng hoạt động khách hàng {customerName}";
                        }
                        else
                        {
                            // If no invoices, delete customer
                            cmd = new SqlCommand("DELETE FROM KhachHang WHERE Id = @Id", conn, transaction);
                            logMessage = $"Xóa khách hàng {customerName}";
                        }

                        cmd.Parameters.AddWithValue("@Id", id);
                        cmd.ExecuteNonQuery();

                        // Log delete or deactivate action
                        LogToHistory(logMessage, conn, transaction);

                        transaction.Commit();
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        MessageBox.Show($"Lỗi khi xóa khách hàng: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                }
            }

            LoadCustomers();
        }

        private void AddCustomer(Customer customer)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        // Check if the name exists
                        SqlCommand checkCmd = new SqlCommand(
                            "SELECT Id, HoatDong FROM KhachHang WHERE Ten = @Ten", conn, transaction);
                        checkCmd.Parameters.AddWithValue("@Ten", customer.Ten);

                        SqlDataReader reader = checkCmd.ExecuteReader();
                        if (reader.Read())
                        {
                            int existingId = reader.GetInt32(0);
                            int hoatDong = reader.GetInt32(1);
                            reader.Close();

                            if (hoatDong == 0)
                            {
                                // Reactivate customer
                                SqlCommand updateCmd = new SqlCommand(
                                    "UPDATE KhachHang SET DiaChi=@DiaChi, SoDienThoai=@SoDienThoai, HoatDong=1 WHERE Id=@Id", conn, transaction);
                                updateCmd.Parameters.AddWithValue("@DiaChi", (object)customer.DiaChi ?? DBNull.Value);
                                updateCmd.Parameters.AddWithValue("@SoDienThoai", (object)customer.SoDienThoai ?? DBNull.Value);
                                updateCmd.Parameters.AddWithValue("@Id", existingId);
                                updateCmd.ExecuteNonQuery();

                                LogToHistory($"Kích hoạt lại khách hàng {customer.Ten}", conn, transaction);
                            }
                            else
                            {
                                MessageBox.Show("Tên khách hàng đã tồn tại!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                                transaction.Rollback();
                                return;
                            }
                        }
                        else
                        {
                            reader.Close();
                            // Add new
                            SqlCommand insertCmd = new SqlCommand(
                                "INSERT INTO KhachHang (Ten, DiaChi, SoDienThoai, HoatDong) VALUES (@Ten, @DiaChi, @SoDienThoai, 1)", conn, transaction);
                            insertCmd.Parameters.AddWithValue("@Ten", customer.Ten);
                            insertCmd.Parameters.AddWithValue("@DiaChi", (object)customer.DiaChi ?? DBNull.Value);
                            insertCmd.Parameters.AddWithValue("@SoDienThoai", (object)customer.SoDienThoai ?? DBNull.Value);
                            insertCmd.ExecuteNonQuery();

                            LogToHistory($"Thêm khách hàng {customer.Ten}", conn, transaction);
                        }

                        transaction.Commit();
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        MessageBox.Show($"Lỗi khi thêm khách hàng: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                }
            }

            txtTen.Clear();
            txtDiaChi.Clear();
            txtSDT.Clear();
            LoadCustomers();
        }

        private bool ValidateCustomer(Customer customer, bool isUpdate)
        {
            if (string.IsNullOrWhiteSpace(customer.Ten))
            {
                MessageBox.Show("Tên khách hàng không được để trống!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            if (string.IsNullOrWhiteSpace(customer.DiaChi))
            {
                MessageBox.Show("Địa chỉ không được để trống!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            if (string.IsNullOrWhiteSpace(customer.SoDienThoai))
            {
                MessageBox.Show("Số điện thoại không được để trống!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string query = isUpdate
                    ? "SELECT Id, HoatDong FROM KhachHang WHERE Ten = @Ten AND Id != @Id"
                    : "SELECT Id, HoatDong FROM KhachHang WHERE Ten = @Ten";

                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@Ten", customer.Ten);
                if (isUpdate) cmd.Parameters.AddWithValue("@Id", customer.Id);

                SqlDataReader reader = cmd.ExecuteReader();
                if (reader.Read())
                {
                    int hoatDong = reader.GetInt32(1);
                    reader.Close();

                    if (hoatDong == 1)
                    {
                        MessageBox.Show("Tên khách hàng đã tồn tại!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return false;
                    }
                    else
                    {
                        MessageBox.Show(
                            "Tên khách hàng này đã tồn tại nhưng đang ở trạng thái NGỪNG HOẠT ĐỘNG.\n" +
                            "Vui lòng kích hoạt lại khách hàng này thay vì đổi tên hoặc thêm mới.",
                            "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                        return false;
                    }
                }
            }

            if (!Regex.IsMatch(customer.SoDienThoai, @"^\d{10}$"))
            {
                MessageBox.Show("Số điện thoại phải là số và có đúng 10 chữ số!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            return true;
        }

        private void BtnThem_Click(object sender, RoutedEventArgs e)
        {
            Customer newCustomer = new Customer
            {
                Ten = txtTen.Text.Trim(),
                DiaChi = txtDiaChi.Text.Trim(),
                SoDienThoai = txtSDT.Text.Trim(),
                HoatDong = 1
            };

            // Chạy validate trước khi thêm
            if (ValidateCustomer(newCustomer, isUpdate: false))
            {
                AddCustomer(newCustomer);
            }
        }

        private void MenuEdit_Click(object sender, RoutedEventArgs e)
        {
            if (dgCustomers.SelectedItem is Customer selected)
            {
                // Create a copy for editing
                Customer tempCustomer = new Customer
                {
                    Id = selected.Id,
                    Ten = selected.Ten,
                    DiaChi = selected.DiaChi,
                    SoDienThoai = selected.SoDienThoai,
                    HoatDong = selected.HoatDong
                };

                EditCustomerWindow editWindow = new EditCustomerWindow(tempCustomer);
                if (editWindow.ShowDialog() == true)
                {
                    // If OK and validation passes, update DB with the copy
                    UpdateCustomer(tempCustomer);
                }
                else
                {
                    // Cancel or validation fail, refresh from DB
                    LoadCustomers();
                }
            }
        }

        private void MenuDelete_Click(object sender, RoutedEventArgs e)
        {
            if (dgCustomers.SelectedItem is Customer selected)
            {
                var result = MessageBox.Show(
                    $"Bạn có chắc muốn xóa khách hàng '{selected.Ten}' không?",
                    "Xác nhận xóa",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    DeleteCustomer(selected.Id, selected.Ten);
                }
            }
        }

        private void DgCustomers_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgCustomers.SelectedItem is Customer selectedCustomer)
            {
                // Add logic if needed when selecting a customer
            }
        }
    }
}