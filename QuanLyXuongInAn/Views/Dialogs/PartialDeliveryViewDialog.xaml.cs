using QuanLyXuongInAn.Models;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace QuanLyXuongInAn.Views.Dialogs
{
    public partial class PartialDeliveryViewDialog : Window
    {
        private string connectionString = ConfigurationManager.ConnectionStrings["DB"].ConnectionString;
        private int _orderId;

        public PartialDeliveryViewDialog(int orderId)
        {
            InitializeComponent();
            _orderId = orderId;
            LoadPartialDeliveryDetails();
        }

        private void LoadPartialDeliveryDetails()
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand(@"
                    SELECT gt.Id, gt.SoLuongGiaoThieu AS SoLuongThieu, gt.GhiChu AS GhiChuThieu, gt.NgayGiaoThieu,
                           ctdh.MaDonHang, ctdh.TenSanPham, ctdh.SKU, ctdh.DonGia
                    FROM GiaoThieu gt
                    INNER JOIN ChiTietDonHang ctdh ON gt.IdChiTietDonHang = ctdh.Id
                    WHERE gt.IdDonHang = @IdDonHang
                    ORDER BY gt.NgayGiaoThieu DESC", conn);
                cmd.Parameters.AddWithValue("@IdDonHang", _orderId);
                SqlDataReader reader = cmd.ExecuteReader();
                var details = new List<OrderDetailViewModel>();
                while (reader.Read())
                {
                    details.Add(new OrderDetailViewModel
                    {
                        Id = reader.GetInt32(0),  // Thêm Id từ cơ sở dữ liệu
                        MaDonHang = reader.GetString(4),
                        TenSanPham = reader.GetString(5),
                        SKU = reader.IsDBNull(6) ? "" : reader[6].ToString(),
                        SoLuongThieu = reader.GetInt32(1),
                        DonGia = reader.IsDBNull(7) ? 0m : reader.GetDecimal(7),
                        GhiChuThieu = reader.IsDBNull(2) ? "" : reader.GetString(2),
                        NgayGiaoThieu = reader.GetDateTime(3)
                    });
                }
                dgPartialDetails.ItemsSource = details;
            }
        }

        private void DeleteMenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (dgPartialDetails.SelectedItem is OrderDetailViewModel selectedItem && selectedItem.Id > 0)
            {
                var result = MessageBox.Show("Bạn có chắc chắn muốn xóa dữ liệu này?", "Xác nhận xóa", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (result == MessageBoxResult.Yes)
                {
                    try
                    {
                        DeleteFromDatabase(selectedItem.Id);
                        LoadPartialDeliveryDetails();  // Tải lại dữ liệu sau khi xóa
                        MessageBox.Show("Xóa dữ liệu thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Lỗi khi xóa dữ liệu: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            else
            {
                MessageBox.Show("Vui lòng chọn một dòng dữ liệu để xóa.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void DeleteFromDatabase(int id)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand("DELETE FROM GiaoThieu WHERE Id = @Id", conn))
                {
                    cmd.Parameters.AddWithValue("@Id", id);
                    int rowsAffected = cmd.ExecuteNonQuery();
                    if (rowsAffected == 0)
                    {
                        throw new Exception("Không tìm thấy dữ liệu để xóa.");
                    }
                }
            }
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}