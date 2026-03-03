using QuanLyXuongInAn.Models;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace QuanLyXuongInAn.Views.Dialogs
{
    public partial class PurchaseDetailsDialog : Window
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["DB"].ConnectionString;
        private readonly int month;
        private readonly int year;
        private readonly DateTime startDate;
        private readonly DateTime endDate;
        private int _viewMode = 0; // 0: By Date, 1: By Material
        private List<PurchaseRecord> purchaseRecords;

        public string TitleWithMonth
        {
            get
            {
                // "tháng {month} (25/{prevMonth} - 24/{month})"
                string prevMonthStr = startDate.ToString("MM");
                string prevDayMonth = startDate.ToString("dd/MM");
                string endDayMonth = endDate.ToString("dd/MM");

                return $"Chi tiết chi phí tháng {month} ({prevDayMonth} - {endDayMonth})";
            }
        }

        public int ViewMode
        {
            get => _viewMode;
            set
            {
                _viewMode = value;
                LoadDataGrid();
            }
        }

        public PurchaseDetailsDialog(int month, int year)
        {
            this.month = month;
            this.year = year;

            int prevMonth = month == 1 ? 12 : month - 1;
            int prevYear = month == 1 ? year - 1 : year;
            startDate = new DateTime(prevYear, prevMonth, 25);
            endDate = new DateTime(year, month, 24);

            InitializeComponent();
            DataContext = this;
            LoadPurchaseData();
            LoadDataGrid();
        }

        private void LoadPurchaseData()
        {
            purchaseRecords = new List<PurchaseRecord>();
            try
            {
                using (var conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    var cmd = new SqlCommand(
                        @"SELECT nh.Id, nh.VatLieuId, vl.TenSanPham, vl.DonVi, nh.SoLuong, nh.TongTien, nh.GhiChu, nh.NgayNhap
                          FROM NhapHang nh
                          JOIN VatLieu vl ON nh.VatLieuId = vl.Id
                          WHERE nh.NgayNhap >= @StartDate AND nh.NgayNhap <= @EndDate
                          ORDER BY nh.NgayNhap ASC", conn);
                    cmd.Parameters.AddWithValue("@StartDate", startDate);
                    cmd.Parameters.AddWithValue("@EndDate", endDate);

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            purchaseRecords.Add(new PurchaseRecord
                            {
                                Id = reader.GetInt32(0),
                                VatLieuId = reader.GetInt32(1),
                                TenSanPham = reader.GetString(2),
                                DonVi = reader.IsDBNull(3) ? null : reader.GetString(3),
                                SoLuong = reader.GetDecimal(4),
                                TongTien = reader.GetDecimal(5),
                                GhiChu = reader.IsDBNull(6) ? null : reader.GetString(6),
                                NgayNhap = reader.GetDateTime(7)
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải dữ liệu nhập hàng: {ex.Message}");
            }
        }

        private void LoadDataGrid()
        {
            dgPurchaseDetails.Columns.Clear();
            dgPurchaseDetails.ItemsSource = null;

            if (_viewMode == 0) // By Date
            {
                dgPurchaseDetails.Columns.Add(new DataGridTextColumn
                {
                    Header = "Ngày nhập",
                    Binding = new System.Windows.Data.Binding("NgayNhap") { StringFormat = "dd/MM/yyyy" },
                    Width = new DataGridLength(1, DataGridLengthUnitType.Star)
                });
                dgPurchaseDetails.Columns.Add(new DataGridTextColumn
                {
                    Header = "Tên chi phí",
                    Binding = new System.Windows.Data.Binding("TenSanPham"),
                    Width = new DataGridLength(2, DataGridLengthUnitType.Star)
                });
                dgPurchaseDetails.Columns.Add(new DataGridTextColumn
                {
                    Header = "Đơn vị",
                    Binding = new System.Windows.Data.Binding("DonVi"),
                    Width = new DataGridLength(1, DataGridLengthUnitType.Star)
                });
                dgPurchaseDetails.Columns.Add(new DataGridTextColumn
                {
                    Header = "Số lượng",
                    Binding = new System.Windows.Data.Binding("SoLuong") { StringFormat = "{0:N2}" },
                    Width = new DataGridLength(1, DataGridLengthUnitType.Star)
                });
                dgPurchaseDetails.Columns.Add(new DataGridTextColumn
                {
                    Header = "Tổng tiền",
                    Binding = new System.Windows.Data.Binding("TongTien") { StringFormat = "{0:N0}" },
                    Width = new DataGridLength(1, DataGridLengthUnitType.Star)
                });
                dgPurchaseDetails.Columns.Add(new DataGridTextColumn
                {
                    Header = "Ghi chú",
                    Binding = new System.Windows.Data.Binding("GhiChu"),
                    Width = new DataGridLength(2, DataGridLengthUnitType.Star)
                });

                dgPurchaseDetails.ItemsSource = purchaseRecords;
            }
            else // By Material
            {
                dgPurchaseDetails.Columns.Add(new DataGridTextColumn
                {
                    Header = "Tên chi phí",
                    Binding = new System.Windows.Data.Binding("TenSanPham"),
                    Width = new DataGridLength(2, DataGridLengthUnitType.Star)
                });
                dgPurchaseDetails.Columns.Add(new DataGridTextColumn
                {
                    Header = "Đơn vị",
                    Binding = new System.Windows.Data.Binding("DonVi"),
                    Width = new DataGridLength(1, DataGridLengthUnitType.Star)
                });
                dgPurchaseDetails.Columns.Add(new DataGridTextColumn
                {
                    Header = "Tổng số lượng",
                    Binding = new System.Windows.Data.Binding("TotalSoLuong") { StringFormat = "{0:N2}" },
                    Width = new DataGridLength(1, DataGridLengthUnitType.Star)
                });
                dgPurchaseDetails.Columns.Add(new DataGridTextColumn
                {
                    Header = "Tổng tiền",
                    Binding = new System.Windows.Data.Binding("TotalTongTien") { StringFormat = "{0:N0} VNĐ" },
                    Width = new DataGridLength(1, DataGridLengthUnitType.Star)
                });

                var groupedRecords = purchaseRecords
                    .GroupBy(r => new { r.VatLieuId, r.TenSanPham, r.DonVi })
                    .Select(g => new
                    {
                        VatLieuId = g.Key.VatLieuId,
                        TenSanPham = g.Key.TenSanPham,
                        DonVi = g.Key.DonVi,
                        TotalSoLuong = g.Sum(r => r.SoLuong),
                        TotalTongTien = g.Sum(r => r.TongTien)
                    })
                    .OrderBy(g => g.TenSanPham)
                    .ToList();

                dgPurchaseDetails.ItemsSource = groupedRecords;
            }
        }

        private void CbViewMode_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cbViewMode != null && DataContext != null)
            {
                ViewMode = cbViewMode.SelectedIndex;
            }
        }
    }

    public class PurchaseRecord
    {
        public int Id { get; set; }
        public int VatLieuId { get; set; }
        public string TenSanPham { get; set; }
        public string DonVi { get; set; }
        public decimal SoLuong { get; set; }
        public decimal TongTien { get; set; }
        public string GhiChu { get; set; }
        public DateTime NgayNhap { get; set; }
    }
}