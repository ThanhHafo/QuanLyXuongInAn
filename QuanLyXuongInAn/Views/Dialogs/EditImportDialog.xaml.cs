using QuanLyXuongInAn.Models;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace QuanLyXuongInAn.Views.Dialogs
{
    public partial class EditImportDialog : Window
    {
        private string connectionString = ConfigurationManager.ConnectionStrings["DB"].ConnectionString;
        private int importId;
        private List<Material> materials = new List<Material>();
        private Import editedImport = new Import();

        public EditImportDialog(int importId, List<Material> materials)
        {
            InitializeComponent();
            this.importId = importId;
            this.materials = materials;
            LoadMaterials();
            LoadImportData();
            DataContext = editedImport; // Bind to the editedImport object
        }

        private void LoadMaterials()
        {
            cbVatLieu.ItemsSource = materials;
            cbVatLieu.DisplayMemberPath = "TenSanPham";
            cbVatLieu.SelectedValuePath = "Id";
        }

        private void LoadImportData()
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string query = "SELECT VatLieuId, SoLuong, TongTien, GhiChu FROM NhapHang WHERE Id = @Id";
                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@Id", importId);
                SqlDataReader reader = cmd.ExecuteReader();

                if (reader.Read())
                {
                    editedImport.VatLieuId = reader.GetInt32(0);
                    editedImport.SoLuong = reader.GetDecimal(1);
                    editedImport.TongTien = reader.GetDecimal(2);
                    editedImport.GhiChu = reader.IsDBNull(3) ? "" : reader.GetString(3);
                    cbVatLieu.SelectedValue = editedImport.VatLieuId; // Set selected material
                }
            }
        }

        private void CbVatLieu_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cbVatLieu.SelectedItem is Material material)
            {
                editedImport.VatLieuId = material.Id;
            }
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateInput()) return;

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string query = @"
                    UPDATE NhapHang 
                    SET VatLieuId = @VatLieuId, SoLuong = @SoLuong, TongTien = @TongTien, GhiChu = @GhiChu 
                    WHERE Id = @Id";
                SqlCommand cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@VatLieuId", editedImport.VatLieuId);
                cmd.Parameters.AddWithValue("@SoLuong", editedImport.SoLuong);
                cmd.Parameters.AddWithValue("@TongTien", editedImport.TongTien);
                cmd.Parameters.AddWithValue("@GhiChu", (object)editedImport.GhiChu ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Id", importId);

                int rowsAffected = cmd.ExecuteNonQuery();
                if (rowsAffected > 0)
                {
                    MessageBox.Show("Cập nhật thành công!", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                    DialogResult = true;
                }
                else
                {
                    MessageBox.Show("Cập nhật thất bại!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private bool ValidateInput()
        {
            if (editedImport.VatLieuId == 0)
            {
                MessageBox.Show("Vui lòng chọn tên vật liệu!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            if (editedImport.SoLuong <= 0)
            {
                MessageBox.Show("Số lượng phải lớn hơn 0!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            if (editedImport.TongTien <= 0)
            {
                MessageBox.Show("Tổng tiền phải lớn hơn 0!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            return true;
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}