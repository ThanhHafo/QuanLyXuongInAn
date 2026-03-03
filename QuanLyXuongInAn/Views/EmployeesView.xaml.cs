using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using QuanLyXuongInAn.Models;
using QuanLyXuongInAn.Views.Dialogs;

namespace QuanLyXuongInAn.Views
{
    public partial class EmployeesView : UserControl
    {
        private string connectionString = ConfigurationManager.ConnectionStrings["DB"].ConnectionString;
        private List<Employee> employees = new List<Employee>();
        private List<Employee> filteredEmployees = new List<Employee>();

        public EmployeesView()
        {
            InitializeComponent();
            LoadEmployees();
        }

        private void LoadEmployees()
        {
            employees.Clear();
            filteredEmployees.Clear();

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                // Only load employees where HoatDong is not 0
                SqlCommand cmd = new SqlCommand("SELECT Id, Ten, SoDienThoai, NamSinh, HoatDong FROM NhanVien WHERE HoatDong != 0", conn);
                SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    var employee = new Employee
                    {
                        Id = reader.GetInt32(0),
                        Ten = reader.GetString(1),
                        SoDienThoai = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                        NamSinh = reader.IsDBNull(3) ? 0 : reader.GetInt32(3),
                        HoatDong = reader.GetInt32(4)
                    };
                    employees.Add(employee);
                    filteredEmployees.Add(employee);
                }
            }

            dgEmployees.ItemsSource = null;
            dgEmployees.ItemsSource = filteredEmployees;
            txtTotalEmployees.Text = filteredEmployees.Count.ToString();
        }

        private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            string searchText = txtSearch.Text.Trim().ToLower();
            filteredEmployees = employees
                .Where(g => g.Ten.ToLower().Contains(searchText))
                .ToList();

            dgEmployees.ItemsSource = null;
            dgEmployees.ItemsSource = filteredEmployees;
            txtTotalEmployees.Text = filteredEmployees.Count.ToString();
        }

        private void AddEmployee(Employee employee)
        {
            if (!ValidateEmployee(employee, isUpdate: false)) return;

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                // 🔍 Kiểm tra số điện thoại đã tồn tại hay chưa
                SqlCommand checkPhoneCmd = new SqlCommand(
                    "SELECT Id, NamSinh, HoatDong FROM NhanVien WHERE SoDienThoai = @SoDienThoai", conn);
                checkPhoneCmd.Parameters.AddWithValue("@SoDienThoai", (object)employee.SoDienThoai ?? DBNull.Value);

                using (SqlDataReader reader = checkPhoneCmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        int existingId = reader.GetInt32(0);
                        int existingNamSinh = reader.IsDBNull(1) ? 0 : reader.GetInt32(1);
                        int hoatDong = reader.GetInt32(2);

                        // ✅ Trường hợp kích hoạt lại
                        if (hoatDong == 0 && existingNamSinh == employee.NamSinh)
                        {
                            reader.Close();
                            SqlCommand reactiveCmd = new SqlCommand(
                                "UPDATE NhanVien SET HoatDong = 1, Ten=@Ten WHERE Id=@Id", conn);
                            reactiveCmd.Parameters.AddWithValue("@Ten", employee.Ten);
                            reactiveCmd.Parameters.AddWithValue("@Id", existingId);
                            reactiveCmd.ExecuteNonQuery();

                            MessageBox.Show("Đã kích hoạt lại nhân viên cũ!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                            LogToHistory($"Kích hoạt lại nhân viên '{employee.Ten}' (Id={existingId}) theo số điện thoại {employee.SoDienThoai}");
                        }
                        else
                        {
                            MessageBox.Show("Nhân viên với số điện thoại này đã tồn tại và nghỉ việc!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                        }
                        return;
                    }
                }

                // ➕ Nếu chưa có số điện thoại đó ⇒ thêm mới
                SqlCommand insertCmd = new SqlCommand(
                    "INSERT INTO NhanVien (Ten, SoDienThoai, NamSinh, HoatDong) VALUES (@Ten, @SoDienThoai, @NamSinh, 1)", conn);
                insertCmd.Parameters.AddWithValue("@Ten", employee.Ten);
                insertCmd.Parameters.AddWithValue("@SoDienThoai", (object)employee.SoDienThoai ?? DBNull.Value);
                insertCmd.Parameters.AddWithValue("@NamSinh", employee.NamSinh != 0 ? employee.NamSinh : (object)DBNull.Value);
                insertCmd.ExecuteNonQuery();

                MessageBox.Show("Đã thêm nhân viên mới!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                LogToHistory($"Thêm nhân viên mới tên '{employee.Ten}' với số điện thoại {employee.SoDienThoai}");
            }

            txtTen.Clear();
            txtSDT.Clear();
            txtNamSinh.Clear();
            LoadEmployees();
        }

        private void UpdateEmployee(Employee employee)
        {
            if (!ValidateEmployee(employee, isUpdate: true)) return;

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                // 🔍 Kiểm tra số điện thoại đã tồn tại ở nhân viên khác
                SqlCommand checkPhoneCmd = new SqlCommand(@"
            SELECT TOP 1 HoatDong 
            FROM NhanVien 
            WHERE SoDienThoai = @SoDienThoai AND Id != @Id", conn);

                checkPhoneCmd.Parameters.AddWithValue("@SoDienThoai", (object)employee.SoDienThoai ?? DBNull.Value);
                checkPhoneCmd.Parameters.AddWithValue("@Id", employee.Id);

                object result = checkPhoneCmd.ExecuteScalar();

                if (result != null)
                {
                    int hoatDong = Convert.ToInt32(result);

                    if (hoatDong == 1) // đang làm việc
                    {
                        MessageBox.Show("❌ Số điện thoại này đã được sử dụng bởi một nhân viên khác đang làm việc!",
                            "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                    else if (hoatDong == 0) // đã nghỉ
                    {
                        MessageBox.Show("⚠️ Số điện thoại này đã từng được sử dụng bởi một nhân viên đã nghỉ việc!",
                            "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                        // 👉 Tùy yêu cầu: có thể cho phép dùng lại hoặc return để cấm luôn
                        return; // nếu muốn cấm hẳn thì giữ dòng này
                    }
                }

                // ✅ Nếu hợp lệ → cập nhật
                SqlCommand cmd = new SqlCommand(
                    "UPDATE NhanVien SET Ten=@Ten, SoDienThoai=@SoDienThoai, NamSinh=@NamSinh WHERE Id=@Id", conn);
                cmd.Parameters.AddWithValue("@Ten", employee.Ten);
                cmd.Parameters.AddWithValue("@SoDienThoai", (object)employee.SoDienThoai ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@NamSinh", employee.NamSinh != 0 ? employee.NamSinh : (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@Id", employee.Id);
                cmd.ExecuteNonQuery();
            }

            LogToHistory($"Cập nhật thông tin nhân viên '{employee.Ten}' (Id={employee.Id})");
            LoadEmployees();
        }


        private void DeleteEmployee(int id, string ten, string sdt)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                // Update HoatDong to 0 instead of deleting
                SqlCommand cmd = new SqlCommand("UPDATE NhanVien SET HoatDong = 0 WHERE Id = @Id", conn);
                cmd.Parameters.AddWithValue("@Id", id);
                cmd.ExecuteNonQuery();
                LogToHistory($"Ngừng hoạt động nhân viên {ten} Id={id} Sđt:{sdt}");

            }

            LoadEmployees();
        }

        private void AddSalary(int idNhanVien, string tenNhanVien, decimal luongCoBan, DateTime ngayApDung, bool isEditMode)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                // Kiểm tra xem đã có mức lương áp dụng cho ngày này chưa
                SqlCommand checkCmd = new SqlCommand(
                    "SELECT Id FROM LuongNhanVien WHERE IdNhanVien = @IdNhanVien AND NgayApDung = @NgayApDung", conn);
                checkCmd.Parameters.AddWithValue("@IdNhanVien", idNhanVien);
                checkCmd.Parameters.AddWithValue("@NgayApDung", ngayApDung);
                object existingId = checkCmd.ExecuteScalar();

                if (existingId != null)
                {
                    if (isEditMode)
                    {
                        // Update existing salary record
                        SqlCommand updateCmd = new SqlCommand(
                            "UPDATE LuongNhanVien SET LuongCoBan = @LuongCoBan WHERE Id = @Id", conn);
                        updateCmd.Parameters.AddWithValue("@LuongCoBan", luongCoBan);
                        updateCmd.Parameters.AddWithValue("@Id", existingId);
                        updateCmd.ExecuteNonQuery();
                        MessageBox.Show("Đã cập nhật mức lương cơ bản!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                        LogToHistory($"Cập nhật lương cơ bản = {luongCoBan} cho nhân viên {tenNhanVien} Id={idNhanVien}, Ngày áp dụng {ngayApDung:dd/MM/yyyy}");
                    }
                    else
                    {
                        MessageBox.Show("Đã tồn tại mức lương cho ngày áp dụng này!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                }
                else
                {
                    // Insert new salary record
                    SqlCommand insertCmd = new SqlCommand(
                        "INSERT INTO LuongNhanVien (IdNhanVien, LuongCoBan, NgayApDung) VALUES (@IdNhanVien, @LuongCoBan, @NgayApDung)", conn);
                    insertCmd.Parameters.AddWithValue("@IdNhanVien", idNhanVien);
                    insertCmd.Parameters.AddWithValue("@LuongCoBan", luongCoBan);
                    insertCmd.Parameters.AddWithValue("@NgayApDung", ngayApDung);
                    insertCmd.ExecuteNonQuery();
                    MessageBox.Show("Đã thêm mức lương cơ bản cho nhân viên!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                    LogToHistory($"Cập nhật lương cơ bản = {luongCoBan} cho nhân viên {tenNhanVien} Id={idNhanVien}, Ngày áp dụng {ngayApDung:dd/MM/yyyy}");
                }
            }
        }

        private void BtnThem_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtTen.Text))
            {
                MessageBox.Show("Tên nhân viên không được để trống.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (!int.TryParse(txtNamSinh.Text, out int namSinh) || namSinh < 1900 || namSinh > DateTime.Now.Year)
            {
                MessageBox.Show("Năm sinh không hợp lệ. Vui lòng nhập một số từ 1900 đến năm hiện tại.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            Employee newEmployee = new Employee
            {
                Ten = txtTen.Text,
                SoDienThoai = txtSDT.Text,
                NamSinh = namSinh,
                HoatDong = 1 // Set HoatDong to 1 for new employees
            };

            AddEmployee(newEmployee);
        }

        private void MenuEdit_Click(object sender, RoutedEventArgs e)
        {
            if (dgEmployees.SelectedItem is Employee selected)
            {
                // Tạo bản sao để chỉnh sửa tạm
                Employee tempEmployee = new Employee
                {
                    Id = selected.Id,
                    Ten = selected.Ten,
                    SoDienThoai = selected.SoDienThoai,
                    NamSinh = selected.NamSinh,
                    HoatDong = selected.HoatDong
                };

                EditEmployeeWindow editWindow = new EditEmployeeWindow(tempEmployee);
                if (editWindow.ShowDialog() == true)
                {
                    // Nếu bấm OK và validate thành công → update DB bằng dữ liệu bản sao
                    UpdateEmployee(tempEmployee);
                }
                else
                {
                    // Cancel hoặc validate fail → không đụng tới object gốc
                    LoadEmployees(); // đảm bảo DataGrid refresh lại dữ liệu gốc từ DB
                }
            }
        }

        private void MenuAddSalary_Click(object sender, RoutedEventArgs e)
        {
            if (dgEmployees.SelectedItem is Employee selected)
            {
                var dialog = new AddSalaryDialog(selected.Id, selected.Ten);
                dialog.Owner = Window.GetWindow(this);
                if (dialog.ShowDialog() == true)
                {
                    AddSalary(selected.Id, selected.Ten, dialog.LuongCoBan, dialog.NgayApDung, dialog.IsEditMode);
                }
            }
        }

        private void MenuViewSalaryHistory_Click(object sender, RoutedEventArgs e)
        {
            if (dgEmployees.SelectedItem is Employee selected)
            {
                var dialog = new SalaryHistoryDialog(selected.Id, selected.Ten);
                dialog.Owner = Window.GetWindow(this);
                dialog.ShowDialog();
            }
        }

        private void MenuDelete_Click(object sender, RoutedEventArgs e)
        {
            if (dgEmployees.SelectedItem is Employee selected)
            {
                var result = MessageBox.Show(
                    $"Bạn có chắc muốn xóa nhân viên '{selected.Ten}' không?",
                    "Xác nhận xóa",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    DeleteEmployee(selected.Id, selected.Ten, selected.SoDienThoai);
                }
            }
        }

        private void DgEmployees_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Có thể thêm logic nếu cần khi chọn nhân viên
        }

        private bool ValidateEmployee(Employee employee, bool isUpdate)
        {
            // Check for empty or null required fields
            if (string.IsNullOrWhiteSpace(employee.Ten))
            {
                MessageBox.Show("Tên nhân viên không được để trống!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            if (string.IsNullOrWhiteSpace(employee.SoDienThoai))
            {
                MessageBox.Show("Số điện thoại không được để trống!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            if (employee.NamSinh == 0 || employee.NamSinh < 1900 || employee.NamSinh > DateTime.Now.Year)
            {
                MessageBox.Show("Năm sinh không hợp lệ. Vui lòng nhập một số từ 1900 đến năm hiện tại.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            // Check for duplicate name among active employees (excluding self if updating)
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string query = isUpdate
                    ? "SELECT COUNT(*) FROM NhanVien WHERE Ten = @Ten AND HoatDong != 0 AND Id != @Id"
                    : "SELECT COUNT(*) FROM NhanVien WHERE Ten = @Ten AND HoatDong != 0";
                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@Ten", employee.Ten);
                if (isUpdate) cmd.Parameters.AddWithValue("@Id", employee.Id);
                int count = (int)cmd.ExecuteScalar();

                if (count > 0)
                {
                    MessageBox.Show("Tên nhân viên đã tồn tại!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return false;
                }
            }

            // Validate phone number
            if (!string.IsNullOrWhiteSpace(employee.SoDienThoai))
            {
                if (!Regex.IsMatch(employee.SoDienThoai, @"^\d{10}$"))
                {
                    MessageBox.Show("Số điện thoại phải là số và có đúng 10 chữ số!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return false;
                }
            }

            return true;
        }
        private void LogToHistory(string content)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand(
                    "INSERT INTO LichSu (NoiDung, NgayGhi) VALUES (@NoiDung, GETDATE())", conn);
                cmd.Parameters.AddWithValue("@NoiDung", content);
                cmd.ExecuteNonQuery();
            }
        }
    }
}