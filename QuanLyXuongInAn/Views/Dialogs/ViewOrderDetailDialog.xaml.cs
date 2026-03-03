using QuanLyXuongInAn.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Configuration;
using System.Data.SqlClient;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace QuanLyXuongInAn.Views.Dialogs
{
    public partial class ViewOrderDetailDialog : Window
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["DB"].ConnectionString;
        private readonly ObservableCollection<OrderDetail> _productDetails;
        private readonly int _orderId;

        public ViewOrderDetailDialog(int orderId)
        {
            InitializeComponent();
            _orderId = orderId;
            _productDetails = new ObservableCollection<OrderDetail>();
            LoadOrderDetails();
            dgProductDetails.ItemsSource = _productDetails;
            UpdateSummary();
        }

        private void LoadOrderDetails()
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                // Load order header
                SqlCommand cmdOrder = new SqlCommand(
                    @"SELECT dh.IdKhachHang, dh.Thue,dh.NgayDatHang, dh.NgayGiaoHang,dh.NgayHoanThanh,dh.TinhTrang, dh.GhiChu, kh.Ten, dh.ThanhTien, dh.ThanhTienSauThue
                      FROM DonHang dh 
                      LEFT JOIN KhachHang kh ON dh.IdKhachHang = kh.Id 
                      WHERE dh.Id = @Id", conn);
                cmdOrder.Parameters.AddWithValue("@Id", _orderId);
                using (SqlDataReader reader = cmdOrder.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        int customerId = reader.GetInt32(0);
                        int tax = reader.IsDBNull(1) ? 0 : reader.GetInt32(1);
                        DateTime? orderedDate = reader.IsDBNull(2) ? (DateTime?)null : reader.GetDateTime(2);
                        DateTime? deliveryDate = reader.IsDBNull(3) ? (DateTime?)null : reader.GetDateTime(3);
                        DateTime? doneDate = reader.IsDBNull(4) ? (DateTime?)null : reader.GetDateTime(4);
                        string state = reader.IsDBNull(5) ? "Đang xử lý" : reader.GetString(5);
                        string note = reader.IsDBNull(6) ? "Không có ghi chú" : reader.GetString(6);
                        string customerName = reader.IsDBNull(7) ? "Chưa chọn" : reader.GetString(7);
                        decimal thanhTien = reader.IsDBNull(8) ? 0 : reader.GetDecimal(8);
                        decimal thanhTienSauThue = reader.IsDBNull(9) ? 0 : reader.GetDecimal(9);

                        tbKhachHang.Text = customerName;
                        tbThue.Text = tax.ToString(); // lưu số, không gắn dấu %
                        tbNgayGiaoHang.Text = deliveryDate?.ToString("dd/MM/yyyy") ?? "Chưa đặt";
                        tbGhiChu.Text = note;
                        tbNgayHoanThanh.Text = doneDate?.ToString("dd/MM/yyyy") ?? "Chưa hoàn thành";
                        tbNgayDatHang.Text = orderedDate?.ToString("dd/MM/yyyy") ?? "Chưa đặt hàng";
                        tbTinhTrang.Text = state;

                        // Hiển thị tổng từ DB
                        txtTotalAmount.Text = thanhTien.ToString("N0") + " VNĐ";
                        txtTotalFinal.Text = thanhTienSauThue.ToString("N0") + " VNĐ";
                        txtVAT.Text = (thanhTienSauThue - thanhTien).ToString("N0") + " VNĐ";
                    }
                }

                // Load order details
                SqlCommand cmdDetails = new SqlCommand(
                    @"SELECT MaDonHang, TenSanPham, SKU, SoLuong, DonViTinh, DonGia, ThanhTien, KichThuoc 
                      FROM ChiTietDonHang 
                      WHERE IdDonHang = @Id", conn);
                cmdDetails.Parameters.AddWithValue("@Id", _orderId);
                using (SqlDataReader reader = cmdDetails.ExecuteReader())
                {
                    int stt = 1;
                    while (reader.Read())
                    {
                        _productDetails.Add(new OrderDetail
                        {
                            STT = stt++,
                            MaDonHang = reader.IsDBNull(0) ? "" : reader.GetString(0),
                            TenSanPham = reader.IsDBNull(1) ? "" : reader.GetString(1),
                            SKU = reader.IsDBNull(2) ? "" : reader[2].ToString(),
                            SoLuong = reader.IsDBNull(3) ? 0 : reader.GetInt32(3),
                            DonViTinh = reader.IsDBNull(4) ? null : reader.GetString(4),
                            DonGia = reader.IsDBNull(5) ? 0 : Convert.ToInt32(reader[5]),
                            ThanhTien = reader.IsDBNull(6) ? 0 : Convert.ToInt32(reader[6]),
                            KichThuoc = reader.IsDBNull(7) ? null : reader.GetString(7)
                        });
                    }
                }
            }
        }

        private void UpdateSummary()
        {
            int totalItems = _productDetails.Count(d => d.SoLuong.HasValue && d.SoLuong > 0);
            int totalAllItems = _productDetails.Sum(d => d.SoLuong ?? 0);

            // ✅ Tính tổng SKU (thay vì đếm)
            int totalSKU = _productDetails
                .Where(d => !string.IsNullOrEmpty(d.SKU))
                .Sum(d =>
                {
                    // Nếu SKU là số hợp lệ → cộng lại
                    if (int.TryParse(d.SKU, out int skuValue))
                        return skuValue;
                    return 0; // Nếu SKU không phải số thì bỏ qua
                });

            txtTotalItems.Text = totalItems.ToString("N0");
            txtTotalAllItems.Text = totalAllItems.ToString("N0");
            txtTotalSKU.Text = totalSKU.ToString("N0");
        }



        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}