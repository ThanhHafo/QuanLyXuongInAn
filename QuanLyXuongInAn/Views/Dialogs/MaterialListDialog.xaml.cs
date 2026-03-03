using QuanLyXuongInAn.Models;
using System;
using System.Collections.ObjectModel;
using System.Configuration;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace QuanLyXuongInAn.Views.Dialogs
{
    public partial class MaterialListDialog : Window
    {
        private ObservableCollection<Material> materials;
        private string connectionString = ConfigurationManager.ConnectionStrings["DB"].ConnectionString;

        public MaterialListDialog()
        {
            InitializeComponent();
            materials = new ObservableCollection<Material>();
            dgVatLieu.ItemsSource = materials;
            LoadMaterials();
        }

        private void LoadMaterials()
        {
            materials.Clear();
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string query = "SELECT Id, TenSanPham, DonVi, HoatDong FROM VatLieu WHERE HoatDong = 1";
                SqlCommand cmd = new SqlCommand(query, conn);
                SqlDataReader reader = cmd.ExecuteReader();

                while (reader.Read())
                {
                    materials.Add(new Material
                    {
                        Id = reader.GetInt32(0),
                        TenSanPham = reader.GetString(1),
                        DonVi = reader.IsDBNull(2) ? "" : reader.GetString(2),
                        HoatDong = reader.GetInt32(3)
                    });
                }
            }
        }

        private void BtnThemVatLieu_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtTenSanPham.Text))
            {
                MessageBox.Show("Vui lòng nhập tên sản phẩm");
                return;
            }

            string selectedDonVi = (cbDonVi.SelectedItem as ComboBoxItem)?.Content.ToString();

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                // 1. Kiểm tra trùng tên + đơn vị (cả active và inactive)
                string checkQuery = @"
            SELECT Id, HoatDong 
            FROM VatLieu 
            WHERE TenSanPham = @TenSanPham
              AND (DonVi = @DonVi OR (DonVi IS NULL AND @DonVi IS NULL))";

                SqlCommand checkCmd = new SqlCommand(checkQuery, conn);
                checkCmd.Parameters.AddWithValue("@TenSanPham", txtTenSanPham.Text.Trim());
                checkCmd.Parameters.AddWithValue("@DonVi", string.IsNullOrEmpty(selectedDonVi) ? (object)DBNull.Value : selectedDonVi);

                SqlDataReader reader = checkCmd.ExecuteReader();

                int? existingId = null;
                int? hoatDong = null;

                if (reader.Read())
                {
                    existingId = reader.GetInt32(0);
                    hoatDong = reader.GetInt32(1);
                }
                reader.Close();

                if (existingId.HasValue)
                {
                    if (hoatDong == 1)
                    {
                        // 2. Nếu đã tồn tại và đang hoạt động → báo lỗi
                        MessageBox.Show($"Vật liệu '{txtTenSanPham.Text}' với đơn vị '{(string.IsNullOrEmpty(selectedDonVi) ? "Không có" : selectedDonVi)}' đã tồn tại.",
                            "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                    else
                    {
                        // 3. Nếu tồn tại nhưng HoatDong = 0 → reactive lại
                        string updateQuery = "UPDATE VatLieu SET HoatDong = 1 WHERE Id = @Id";
                        SqlCommand updateCmd = new SqlCommand(updateQuery, conn);
                        updateCmd.Parameters.AddWithValue("@Id", existingId.Value);
                        updateCmd.ExecuteNonQuery();

                        // 📝 Ghi vào lịch sử
                        string logContent1 = $"Kích hoạt lại vật liệu '{txtTenSanPham.Text}' với đơn vị '{(string.IsNullOrEmpty(selectedDonVi) ? "Không có" : selectedDonVi)}'";
                        SqlCommand logCmd1 = new SqlCommand("INSERT INTO LichSu (NoiDung, NgayGhi) VALUES (@NoiDung, GETDATE())", conn);
                        logCmd1.Parameters.AddWithValue("@NoiDung", logContent1);
                        logCmd1.ExecuteNonQuery();

                        MessageBox.Show($"Vật liệu '{txtTenSanPham.Text}' đã được kích hoạt lại.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                else
                {
                    // 4. Nếu chưa tồn tại → thêm mới
                    string insertQuery = "INSERT INTO VatLieu (TenSanPham, DonVi, HoatDong) VALUES (@TenSanPham, @DonVi, 1)";
                    SqlCommand cmd = new SqlCommand(insertQuery, conn);
                    cmd.Parameters.AddWithValue("@TenSanPham", txtTenSanPham.Text.Trim());
                    cmd.Parameters.AddWithValue("@DonVi", string.IsNullOrEmpty(selectedDonVi) ? (object)DBNull.Value : selectedDonVi);
                    cmd.ExecuteNonQuery();

                    // 📝 Ghi vào lịch sử
                    string logContent2 = $"Thêm mới vật liệu '{txtTenSanPham.Text}' với đơn vị '{(string.IsNullOrEmpty(selectedDonVi) ? "Không có" : selectedDonVi)}'";
                    SqlCommand logCmd2 = new SqlCommand("INSERT INTO LichSu (NoiDung, NgayGhi) VALUES (@NoiDung, GETDATE())", conn);
                    logCmd2.Parameters.AddWithValue("@NoiDung", logContent2);
                    logCmd2.ExecuteNonQuery();

                    MessageBox.Show($"Đã thêm mới vật liệu '{txtTenSanPham.Text}'.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }

            // Refresh lại danh sách
            LoadMaterials();

            // Reset form
            txtTenSanPham.Clear();
            cbDonVi.SelectedIndex = 0;
        }


        private void BtnDong_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void dgVatLieu_ContextMenuOpening(object sender, ContextMenuEventArgs e)
        {
            if (dgVatLieu.SelectedItem == null)
            {
                e.Handled = true; // Disable context menu if no item is selected
            }
        }

        private void MenuItemDelete_Click(object sender, RoutedEventArgs e)
        {
            if (dgVatLieu.SelectedItem is Material selectedMaterial)
            {
                var result = MessageBox.Show(
                    $"Bạn có chắc muốn xóa vật liệu '{selectedMaterial.TenSanPham}' không?",
                    "Xác nhận xóa",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    using (SqlConnection conn = new SqlConnection(connectionString))
                    {
                        conn.Open();

                        // Kiểm tra xem vật liệu có đang được dùng trong NhapHang không
                        string checkQuery = "SELECT COUNT(*) FROM NhapHang WHERE VatLieuId = @Id";
                        SqlCommand checkCmd = new SqlCommand(checkQuery, conn);
                        checkCmd.Parameters.AddWithValue("@Id", selectedMaterial.Id);
                        int count = (int)checkCmd.ExecuteScalar();

                        if (count > 0)
                        {
                            // Nếu có dữ liệu trong NhapHang => chỉ set HoatDong = 0
                            string updateQuery = "UPDATE VatLieu SET HoatDong = 0 WHERE Id = @Id";
                            SqlCommand updateCmd = new SqlCommand(updateQuery, conn);
                            updateCmd.Parameters.AddWithValue("@Id", selectedMaterial.Id);
                            updateCmd.ExecuteNonQuery();

                            // 📝 Ghi log
                            string logContent = $"Ngưng hoạt động vật liệu '{selectedMaterial.TenSanPham}' (Id={selectedMaterial.Id})";
                            SqlCommand logCmd = new SqlCommand("INSERT INTO LichSu (NoiDung, NgayGhi) VALUES (@NoiDung, GETDATE())", conn);
                            logCmd.Parameters.AddWithValue("@NoiDung", logContent);
                            logCmd.ExecuteNonQuery();

                            MessageBox.Show($"Vật liệu '{selectedMaterial.TenSanPham}' đang có dữ liệu liên quan, đã được chuyển sang trạng thái ngưng hoạt động.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                        else
                        {
                            // Nếu chưa từng dùng trong NhapHang => xóa hẳn
                            string deleteQuery = "DELETE FROM VatLieu WHERE Id = @Id";
                            SqlCommand deleteCmd = new SqlCommand(deleteQuery, conn);
                            deleteCmd.Parameters.AddWithValue("@Id", selectedMaterial.Id);
                            deleteCmd.ExecuteNonQuery();

                            // 📝 Ghi log
                            string logContent = $"Xóa hoàn toàn vật liệu '{selectedMaterial.TenSanPham}' (Id={selectedMaterial.Id})";
                            SqlCommand logCmd = new SqlCommand("INSERT INTO LichSu (NoiDung, NgayGhi) VALUES (@NoiDung, GETDATE())", conn);
                            logCmd.Parameters.AddWithValue("@NoiDung", logContent);
                            logCmd.ExecuteNonQuery();

                            MessageBox.Show($"Vật liệu '{selectedMaterial.TenSanPham}' đã được xóa hoàn toàn.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                    }

                    // Refresh lại danh sách
                    LoadMaterials();
                }
            }
        }

        private void MenuItemEdit_Click(object sender, RoutedEventArgs e)
        {
            if (dgVatLieu.SelectedItem is Material selectedMaterial)
            {
                // 👉 Tạo bản sao để chỉnh sửa tạm
                Material tempMaterial = new Material
                {
                    Id = selectedMaterial.Id,
                    TenSanPham = selectedMaterial.TenSanPham,
                    DonVi = selectedMaterial.DonVi,
                    HoatDong = selectedMaterial.HoatDong
                };

                EditMaterialDialog editDialog = new EditMaterialDialog(tempMaterial);
                if (editDialog.ShowDialog() == true)
                {
                    using (SqlConnection conn = new SqlConnection(connectionString))
                    {
                        conn.Open();

                        // 👉 Kiểm tra trùng tên + đơn vị (không tính bản ghi hiện tại)
                        string checkQuery = @"
                    SELECT COUNT(*) 
                    FROM VatLieu 
                    WHERE TenSanPham = @TenSanPham 
                      AND (DonVi = @DonVi OR (DonVi IS NULL AND @DonVi IS NULL)) 
                      AND Id != @Id 
                      AND HoatDong = 1";

                        SqlCommand checkCmd = new SqlCommand(checkQuery, conn);
                        checkCmd.Parameters.AddWithValue("@TenSanPham", tempMaterial.TenSanPham);
                        checkCmd.Parameters.AddWithValue("@DonVi", string.IsNullOrEmpty(tempMaterial.DonVi) ? (object)DBNull.Value : tempMaterial.DonVi);
                        checkCmd.Parameters.AddWithValue("@Id", tempMaterial.Id);

                        int count = (int)checkCmd.ExecuteScalar();
                        if (count > 0)
                        {
                            MessageBox.Show(
                                $"Vật liệu '{tempMaterial.TenSanPham}' với đơn vị '{(string.IsNullOrEmpty(tempMaterial.DonVi) ? "Không có" : tempMaterial.DonVi)}' đã tồn tại.",
                                "Lỗi",
                                MessageBoxButton.OK,
                                MessageBoxImage.Error);
                            return;
                        }

                        // 👉 Cập nhật thông tin nếu không trùng
                        string updateQuery = "UPDATE VatLieu SET TenSanPham = @TenSanPham, DonVi = @DonVi WHERE Id = @Id";
                        SqlCommand cmd = new SqlCommand(updateQuery, conn);
                        cmd.Parameters.AddWithValue("@TenSanPham", tempMaterial.TenSanPham);
                        cmd.Parameters.AddWithValue("@DonVi", string.IsNullOrEmpty(tempMaterial.DonVi) ? (object)DBNull.Value : tempMaterial.DonVi);
                        cmd.Parameters.AddWithValue("@Id", tempMaterial.Id);
                        cmd.ExecuteNonQuery();

                        // 📝 Ghi log
                        string logContent = $"Chỉnh sửa vật liệu (Id={tempMaterial.Id}): Tên='{tempMaterial.TenSanPham}', Đơn vị='{(string.IsNullOrEmpty(tempMaterial.DonVi) ? "Không có" : tempMaterial.DonVi)}'";
                        SqlCommand logCmd = new SqlCommand("INSERT INTO LichSu (NoiDung, NgayGhi) VALUES (@NoiDung, GETDATE())", conn);
                        logCmd.Parameters.AddWithValue("@NoiDung", logContent);
                        logCmd.ExecuteNonQuery();
                    }

                    // Refresh lại danh sách
                    LoadMaterials();
                }
                else
                {
                    // 👉 Cancel hoặc validate fail → load lại dữ liệu gốc từ DB
                    LoadMaterials();
                }
            }
        }


    }
}