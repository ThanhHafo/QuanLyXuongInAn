using QuanLyXuongInAn.Models;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Linq;
using System.Windows;

namespace QuanLyXuongInAn.Views.Dialogs
{
    public partial class ViewImportDetailDialog : Window
    {
        private string connectionString = ConfigurationManager.ConnectionStrings["DB"].ConnectionString;
        private DateTime ngayNhap;
        private List<Material> materials = new List<Material>();

        public ViewImportDetailDialog(DateTime ngayNhap)
        {
            InitializeComponent();
            this.ngayNhap = ngayNhap;
            txtTitle.Text = $"Chi tiết nhập hàng ngày {ngayNhap:dd/MM/yyyy}";
            LoadMaterials();
            LoadDetails();
        }

        private void LoadMaterials()
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string query = "SELECT Id, TenSanPham, DonVi FROM VatLieu";
                SqlCommand cmd = new SqlCommand(query, conn);
                SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    string tenSanPham = reader.GetString(1);
                    string donVi = reader.IsDBNull(2) ? "" : reader.GetString(2);
                    materials.Add(new Material
                    {
                        Id = reader.GetInt32(0),
                        TenSanPham = string.IsNullOrEmpty(donVi) ? tenSanPham : $"{tenSanPham} ({donVi})",
                        DonVi = donVi // Keep DonVi for reference, though not used directly here
                    });
                }
            }
        }

        private void LoadDetails()
        {
            List<Import> details = new List<Import>();

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string query = @"
                    SELECT n.Id, v.TenSanPham, v.DonVi, n.SoLuong, n.TongTien, n.GhiChu
                    FROM NhapHang n
                    INNER JOIN VatLieu v ON n.VatLieuId = v.Id
                    WHERE n.NgayNhap = @NgayNhap
                    ORDER BY n.Id ASC";
                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@NgayNhap", ngayNhap.Date);
                SqlDataReader reader = cmd.ExecuteReader();

                int stt = 1;
                while (reader.Read())
                {
                    string tenVatLieu = reader.GetString(1);
                    string donVi = reader.IsDBNull(2) ? "" : reader.GetString(2);
                    details.Add(new Import
                    {
                        Id = reader.GetInt32(0),
                        Stt = stt++,
                        TenVatLieu = string.IsNullOrEmpty(donVi) ? tenVatLieu : $"{tenVatLieu} ({donVi})",
                        SoLuong = reader.GetDecimal(3),
                        TongTien = reader.GetDecimal(4),
                        GhiChu = reader.IsDBNull(5) ? "" : reader.GetString(5)
                    });
                }
            }

            dgChiTiet.ItemsSource = details;
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void MenuEdit_Click(object sender, RoutedEventArgs e)
        {
            if (dgChiTiet.SelectedItem is Import selectedImport)
            {
                EditImportDialog editDialog = new EditImportDialog(selectedImport.Id, materials);
                if (editDialog.ShowDialog() == true)
                {
                    LoadDetails();
                    using (SqlConnection conn = new SqlConnection(connectionString))
                    {
                        conn.Open();
                        string logContent = $"Chỉnh sửa chi tiết nhập hàng (Id={selectedImport.Id}), Vật liệu='{selectedImport.TenVatLieu}', Ngày={ngayNhap:dd/MM/yyyy}";
                        SqlCommand logCmd = new SqlCommand("INSERT INTO LichSu (NoiDung, NgayGhi) VALUES (@NoiDung, GETDATE())", conn);
                        logCmd.Parameters.AddWithValue("@NoiDung", logContent);
                        logCmd.ExecuteNonQuery();
                    }
                }
            }
            else
            {
                MessageBox.Show("Vui lòng chọn một dòng để chỉnh sửa!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void MenuDelete_Click(object sender, RoutedEventArgs e)
        {
            if (dgChiTiet.SelectedItem is Import selectedImport)
            {
                // Confirm deletion with the user
                MessageBoxResult result = MessageBox.Show(
                    $"Bạn có chắc chắn muốn xóa bản ghi '{selectedImport.TenVatLieu}' không?",
                    "Xác nhận xóa",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    try
                    {
                        using (SqlConnection conn = new SqlConnection(connectionString))
                        {
                            conn.Open();
                            string query = "DELETE FROM NhapHang WHERE Id = @Id";
                            SqlCommand cmd = new SqlCommand(query, conn);
                            cmd.Parameters.AddWithValue("@Id", selectedImport.Id);

                            int rowsAffected = cmd.ExecuteNonQuery();
                            if (rowsAffected > 0)
                            {
                                MessageBox.Show("Xóa thành công!", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                                LoadDetails(); // Refresh the grid
                                string logContent = $"Xóa chi tiết nhập hàng (Id={selectedImport.Id}), Vật liệu='{selectedImport.TenVatLieu}', Ngày={ngayNhap:dd/MM/yyyy}";
                                SqlCommand logCmd = new SqlCommand("INSERT INTO LichSu (NoiDung, NgayGhi) VALUES (@NoiDung, GETDATE())", conn);
                                logCmd.Parameters.AddWithValue("@NoiDung", logContent);
                                logCmd.ExecuteNonQuery();

                            }
                            else
                            {
                                MessageBox.Show("Xóa thất bại! Không tìm thấy bản ghi.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                            }
                        }
                    }
                    catch (SqlException ex)
                    {
                        MessageBox.Show($"Lỗi cơ sở dữ liệu: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Lỗi không xác định: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            else
            {
                MessageBox.Show("Vui lòng chọn một dòng để xóa!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}