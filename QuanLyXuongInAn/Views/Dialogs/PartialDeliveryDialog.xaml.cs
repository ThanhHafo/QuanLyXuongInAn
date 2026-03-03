using QuanLyXuongInAn.Models;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace QuanLyXuongInAn.Views.Dialogs
{
    public partial class PartialDeliveryDialog : Window
    {
        private string connectionString = ConfigurationManager.ConnectionStrings["DB"].ConnectionString;
        private int _orderId;
        private List<OrderDetailViewModel> _chiTietList = new List<OrderDetailViewModel>();

        public PartialDeliveryDialog(int orderId)
        {
            InitializeComponent();
            _orderId = orderId;
            LoadChiTietDonHang();
        }

        private void LoadChiTietDonHang()
        {
            _chiTietList.Clear();
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand(
                    @"SELECT c.Id, c.MaDonHang, c.TenSanPham, c.SKU, c.SoLuong, c.DonViTinh, c.DonGia, c.KichThuoc, c.GhiChu,
                             g.SoLuongGiaoThieu, g.GhiChu AS GhiChuThieu
                      FROM ChiTietDonHang c
                      LEFT JOIN GiaoThieu g ON c.IdDonHang = g.IdDonHang AND c.Id = g.IdChiTietDonHang
                      WHERE c.IdDonHang = @IdDonHang", conn);
                cmd.Parameters.AddWithValue("@IdDonHang", _orderId);
                SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    var chiTiet = new OrderDetailViewModel
                    {
                        Id = reader.GetInt32(0),
                        MaDonHang = reader.GetString(1),
                        TenSanPham = reader.GetString(2),
                        SKU = reader.IsDBNull(3) ? "" : reader[3].ToString(),
                        SoLuong = reader.GetInt32(4),
                        DonViTinh = reader.IsDBNull(5) ? null : reader.GetString(5),
                        DonGia = reader.IsDBNull(6) ? (decimal?)null : reader.GetDecimal(6),
                        KichThuoc = reader.IsDBNull(7) ? null : reader.GetString(7),
                        GhiChu = reader.IsDBNull(8) ? null : reader.GetString(8),
                        // Tự động load dữ liệu từ GiaoThieu nếu có
                        SoLuongThieu = reader.IsDBNull(9) ? 0 : reader.GetInt32(9),  // Mặc định 0 nếu chưa có dữ liệu thiếu
                        IsThieu = !reader.IsDBNull(9),  // Tích sẵn checkbox nếu đã có dữ liệu thiếu
                        GhiChuThieu = reader.IsDBNull(10) ? "" : reader.GetString(10)  // Hiển thị ghi chú có sẵn nếu có
                    };
                    _chiTietList.Add(chiTiet);
                }
            }
            dgChiTiet.ItemsSource = _chiTietList;
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            var thieuItems = _chiTietList.Where(item => item.IsThieu && item.SoLuongThieu > 0).ToList();
            if (!thieuItems.Any())
            {
                MessageBox.Show("Vui lòng chọn ít nhất một sản phẩm thiếu với số lượng > 0!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                using (SqlTransaction tran = conn.BeginTransaction())
                {
                    try
                    {
                        foreach (var item in thieuItems)
                        {
                            // Kiểm tra xem đã tồn tại record trong GiaoThieu cho IdDonHang và IdChiTietDonHang chưa
                            SqlCommand checkCmd = new SqlCommand(
                                @"SELECT COUNT(*) FROM GiaoThieu 
                                  WHERE IdDonHang = @IdDonHang AND IdChiTietDonHang = @IdChiTiet", conn, tran);
                            checkCmd.Parameters.AddWithValue("@IdDonHang", _orderId);
                            checkCmd.Parameters.AddWithValue("@IdChiTiet", item.Id);
                            int existingCount = (int)checkCmd.ExecuteScalar();

                            if (existingCount > 0)
                            {
                                // Cập nhật record hiện có
                                SqlCommand updateCmd = new SqlCommand(
                                    @"UPDATE GiaoThieu 
                                      SET SoLuongGiaoThieu = @SoLuongThieu, GhiChu = @GhiChu 
                                      WHERE IdDonHang = @IdDonHang AND IdChiTietDonHang = @IdChiTiet", conn, tran);
                                updateCmd.Parameters.AddWithValue("@SoLuongThieu", item.SoLuongThieu);
                                updateCmd.Parameters.AddWithValue("@GhiChu", (object)item.GhiChuThieu ?? DBNull.Value);
                                updateCmd.Parameters.AddWithValue("@IdDonHang", _orderId);
                                updateCmd.Parameters.AddWithValue("@IdChiTiet", item.Id);
                                updateCmd.ExecuteNonQuery();
                            }
                            else
                            {
                                // Thêm record mới
                                SqlCommand insertCmd = new SqlCommand(
                                    @"INSERT INTO GiaoThieu (IdDonHang, IdChiTietDonHang, SoLuongGiaoThieu, GhiChu) 
                                      VALUES (@IdDonHang, @IdChiTiet, @SoLuongThieu, @GhiChu)", conn, tran);
                                insertCmd.Parameters.AddWithValue("@IdDonHang", _orderId);
                                insertCmd.Parameters.AddWithValue("@IdChiTiet", item.Id);
                                insertCmd.Parameters.AddWithValue("@SoLuongThieu", item.SoLuongThieu);
                                insertCmd.Parameters.AddWithValue("@GhiChu", (object)item.GhiChuThieu ?? DBNull.Value);
                                insertCmd.ExecuteNonQuery();
                            }
                        }

                        tran.Commit();
                        MessageBox.Show("Lưu giao thiếu thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                        DialogResult = true;
                        Close();
                    }
                    catch (Exception ex)
                    {
                        tran.Rollback();
                        MessageBox.Show("Lỗi khi lưu giao thiếu: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
        }
    }
}