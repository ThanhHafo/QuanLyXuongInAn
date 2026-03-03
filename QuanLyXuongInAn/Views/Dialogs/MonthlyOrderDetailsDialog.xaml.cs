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
    public partial class MonthlyOrderDetailsDialog : Window
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["DB"].ConnectionString;
        private ObservableCollection<OrderDetail> _monthlyOrderDetails;
        private ObservableCollection<OrderDetail> _rawOrderDetails;
        private readonly int _month;
        private readonly int _year;
        private readonly DateTime _startDate;
        private readonly DateTime _endDate;
        private string _selectedCompany;
        private string _selectedDisplayMode;

        public MonthlyOrderDetailsDialog(int month, int year)
        {
            InitializeComponent();
            _month = month;
            _year = year;

            int prevMonth = month == 1 ? 12 : month - 1;
            int prevYear = month == 1 ? year - 1 : year;
            _startDate = new DateTime(prevYear, prevMonth, 25);
            _endDate = new DateTime(year, month, 24);

            _monthlyOrderDetails = new ObservableCollection<OrderDetail>();
            _rawOrderDetails = new ObservableCollection<OrderDetail>();
            dgMonthlyOrderDetails.ItemsSource = _monthlyOrderDetails;
            txtMonthYear.Text = $" {_month}/{_year} ({_startDate:dd/MM/yyyy} - {_endDate:dd/MM/yyyy})";
            LoadCompanies();
            LoadMonthlyOrderDetails();
            cbDisplayMode.SelectedIndex = 0; // Default to "Thông thường"
            UpdateSummary();
        }

        private void LoadCompanies()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string query = @"
                SELECT DISTINCT kh.Ten
                FROM KhachHang kh
                JOIN DonHang dh ON kh.Id = dh.IdKhachHang
                WHERE kh.HoatDong = 1
                  AND dh.TinhTrang = N'Đã hoàn thành'
                  AND dh.NgayHoanThanh >= @StartDate
                  AND dh.NgayHoanThanh <= @EndDate
                ORDER BY kh.Ten";

                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@StartDate", _startDate);
                    cmd.Parameters.AddWithValue("@EndDate", _endDate);

                    var companies = new List<string> { "Tất cả" };
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            companies.Add(reader.GetString(0));
                        }
                    }
                    cbCompany.ItemsSource = companies;
                    cbCompany.SelectedIndex = 0; // Default to "Tất cả"
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải danh sách khách hàng: {ex.Message}");
            }
        }

        private void LoadMonthlyOrderDetails()
        {
            _rawOrderDetails.Clear();
            _monthlyOrderDetails.Clear();
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    // Load order details
                    string query = @"
                        SELECT ctdh.MaDonHang, ctdh.TenSanPham, ctdh.SKU, ctdh.SoLuong, ctdh.DonViTinh, 
                               ctdh.DonGia, ctdh.ThanhTien, ctdh.KichThuoc, kh.Ten
                        FROM ChiTietDonHang ctdh
                        JOIN DonHang dh ON ctdh.IdDonHang = dh.Id
                        JOIN KhachHang kh ON dh.IdKhachHang = kh.Id
                        WHERE dh.TinhTrang = N'Đã hoàn thành'
                        AND dh.NgayHoanThanh >= @StartDate
                        AND dh.NgayHoanThanh <= @EndDate";
                    if (_selectedCompany != null && _selectedCompany != "Tất cả")
                    {
                        query += " AND kh.Ten = @Company";
                    }
                    query += " ORDER BY dh.Id";

                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@StartDate", _startDate);
                    cmd.Parameters.AddWithValue("@EndDate", _endDate);
                    if (_selectedCompany != null && _selectedCompany != "Tất cả")
                    {
                        cmd.Parameters.AddWithValue("@Company", _selectedCompany);
                    }

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        int stt = 1;
                        while (reader.Read())
                        {
                            _rawOrderDetails.Add(new OrderDetail
                            {
                                STT = stt++,
                                MaDonHang = reader.GetString(0),
                                TenSanPham = reader.GetString(1),
                                SKU = reader.IsDBNull(2) ? "" : reader[2].ToString(),
                                SoLuong = reader.GetInt32(3),
                                DonViTinh = reader.IsDBNull(4) ? null : reader.GetString(4),
                                DonGia = reader.IsDBNull(5) ? (decimal?)null : reader.GetDecimal(5),
                                ThanhTien = reader.GetDecimal(6),
                                KichThuoc = reader.IsDBNull(7) ? null : reader.GetString(7),
                                TenKhachHang = reader.GetString(8)
                            });
                        }
                    }

                    // Apply display mode
                    ApplyDisplayMode();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải dữ liệu: {ex.Message}");
            }
        }

        private void ApplyDisplayMode()
        {
            _monthlyOrderDetails.Clear();
            IEnumerable<OrderDetail> orderedDetails = _rawOrderDetails;

            if (_selectedDisplayMode == "Sắp xếp theo tên")
            {
                orderedDetails = _rawOrderDetails.OrderBy(d => d.TenSanPham).Select((d, index) => new OrderDetail
                {
                    STT = index + 1,
                    MaDonHang = d.MaDonHang,
                    TenSanPham = d.TenSanPham,
                    SKU = d.SKU,
                    SoLuong = d.SoLuong,
                    DonViTinh = d.DonViTinh,
                    DonGia = d.DonGia,
                    ThanhTien = d.ThanhTien,
                    KichThuoc = d.KichThuoc,
                    TenKhachHang = d.TenKhachHang
                });
            }
            else if (_selectedDisplayMode == "Tổng hợp sản phẩm")
            {
                var groupedDetails = _rawOrderDetails.OrderBy(d => d.TenSanPham)
                    .GroupBy(d => new { d.TenSanPham, d.KichThuoc, d.DonViTinh, d.DonGia })
                    .Select((g, index) => new OrderDetail
                    {
                        STT = index + 1,
                        MaDonHang = string.Join(", ", g.Select(d => d.MaDonHang).Distinct()),
                        TenSanPham = g.Key.TenSanPham,
                        SKU = string.Join(", ", g.Select(d => d.SKU).Distinct()),
                        SoLuong = g.Sum(d => d.SoLuong),
                        DonViTinh = g.Key.DonViTinh,
                        DonGia = g.Key.DonGia,
                        ThanhTien = g.Sum(d => d.ThanhTien),
                        KichThuoc = g.Key.KichThuoc,
                        TenKhachHang = string.Join(", ", g.Select(d => d.TenKhachHang).Distinct())
                    });
                orderedDetails = groupedDetails;
            }
            else
            {
                // Thông thường: keep original order by dh.Id
                orderedDetails = _rawOrderDetails;
            }

            foreach (var detail in orderedDetails)
            {
                _monthlyOrderDetails.Add(detail);
            }

            UpdateSummary();
        }

        private void UpdateSummary()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    // Load summary metrics (Tổng tiền trước thuế, Thuế, Tổng tiền sau thuế)
                    string summaryQuery = @"
                        SELECT SUM(dh.ThanhTien), SUM(dh.ThanhTienSauThue - dh.ThanhTien), SUM(dh.ThanhTienSauThue)
                        FROM DonHang dh
                        JOIN KhachHang kh ON dh.IdKhachHang = kh.Id
                        WHERE dh.TinhTrang = N'Đã hoàn thành'
                        AND dh.NgayHoanThanh >= @StartDate
                        AND dh.NgayHoanThanh <= @EndDate";
                    if (_selectedCompany != null && _selectedCompany != "Tất cả")
                    {
                        summaryQuery += " AND kh.Ten = @Company";
                    }

                    SqlCommand summaryCmd = new SqlCommand(summaryQuery, conn);
                    summaryCmd.Parameters.AddWithValue("@StartDate", _startDate);
                    summaryCmd.Parameters.AddWithValue("@EndDate", _endDate);
                    if (_selectedCompany != null && _selectedCompany != "Tất cả")
                    {
                        summaryCmd.Parameters.AddWithValue("@Company", _selectedCompany);
                    }

                    using (SqlDataReader reader = summaryCmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            decimal totalAmount = reader.IsDBNull(0) ? 0 : reader.GetDecimal(0);
                            decimal totalVAT = reader.IsDBNull(1) ? 0 : reader.GetDecimal(1);
                            decimal totalFinal = reader.IsDBNull(2) ? 0 : reader.GetDecimal(2);

                            txtTotalAmount.Text = totalAmount.ToString("N0") + " VNĐ";
                            txtVAT.Text = totalVAT.ToString("N0") + " VNĐ";
                            txtTotalFinal.Text = totalFinal.ToString("N0") + " VNĐ";
                        }
                    }
                }

                int totalItems = _monthlyOrderDetails.Count(d => d.SoLuong.HasValue && d.SoLuong > 0);
                int totalAllItems = _monthlyOrderDetails.Sum(d => d.SoLuong ?? 0);
                int totalSKU = _monthlyOrderDetails
                    .Where(d => !string.IsNullOrEmpty(d.SKU))
                    .Sum(d =>
                    {
                        // Cố gắng parse SKU sang số
                        if (int.TryParse(d.SKU, out int skuValue))
                            return skuValue;
                        return 0; // Nếu không phải số thì bỏ qua
                    });

                txtTotalItems.Text = totalItems.ToString();
                txtTotalAllItems.Text = totalAllItems.ToString();
                txtTotalSKU.Text = totalSKU.ToString();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi cập nhật tóm tắt: {ex.Message}");
            }
        }

        private void CbCompany_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _selectedCompany = cbCompany.SelectedItem?.ToString();
            LoadMonthlyOrderDetails();
        }

        private void CbDisplayMode_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _selectedDisplayMode = (cbDisplayMode.SelectedItem as ComboBoxItem)?.Content.ToString();
            ApplyDisplayMode();
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }

}