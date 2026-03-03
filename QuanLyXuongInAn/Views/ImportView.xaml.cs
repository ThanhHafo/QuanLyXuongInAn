using QuanLyXuongInAn.Models;
using QuanLyXuongInAn.Views.Dialogs;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace QuanLyXuongInAn.Views
{
    public partial class ImportView : UserControl
    {
        private string connectionString = ConfigurationManager.ConnectionStrings["DB"].ConnectionString;
        private List<ImportSummary> importSummaries = new List<ImportSummary>();
        private List<Material> materials = new List<Material>();

        public ImportView()
        {
            InitializeComponent();
            LoadYears();

            if (cbDay != null) cbDay.SelectedIndex = 0; // "Ngày"
            if (cbMonth != null) cbMonth.SelectedIndex = 0; // "Tháng"

            LoadMaterials();
            LoadImportData(); // load dữ liệu gốc

            // 👉 Gọi sau khi control đã load hoàn toàn
            Loaded += (s, e) =>
            {
                AutoSelectMonth(); // tự chọn tháng theo ngày 25 quy ước
                ApplyFilters();    // lọc ngay khi vừa mở
            };
        }


        private void AutoSelectMonth()
        {
            DateTime today = DateTime.Today;
            int displayMonth, displayYear;

            if (today.Day >= 25)
            {
                displayMonth = today.Month == 12 ? 1 : today.Month + 1;
                displayYear = today.Month == 12 ? today.Year + 1 : today.Year;
            }
            else
            {
                displayMonth = today.Month;
                displayYear = today.Year;
            }

            // 👉 Gán tháng
            if (cbMonth != null)
            {
                foreach (var item in cbMonth.Items)
                {
                    if (item is ComboBoxItem cbItem && cbItem.Content.ToString() == displayMonth.ToString())
                    {
                        cbMonth.SelectedItem = cbItem;
                        break;
                    }
                }
            }

            // 👉 Gán năm
            if (cbYear != null)
            {
                if (cbYear.Items.Contains(displayYear))
                    cbYear.SelectedItem = displayYear;
            }
        }


        private void LoadYears()
        {
            int startYear = 2025; // năm bắt đầu công ty
            int currentYear = DateTime.Now.Year;

            var years = new List<object> { "Năm" }
                .Concat(Enumerable.Range(startYear, currentYear - startYear + 1)
                .Cast<object>())
                .ToList();

            cbYear.ItemsSource = years;
            cbYear.SelectedItem = "Năm";
        }

        public class ImportSummary
        {
            public int Stt { get; set; }
            public int SoLuongCount { get; set; } // Count of entries per day and material
            public decimal TongTienSum { get; set; } // Sum of TongTien per day and material
            public DateTime NgayNhap { get; set; }
            public int? VatLieuId { get; set; } // Optional for linking to material
            public Material VatLieu { get; set; } // Link to material for display
        }

        private List<Material> LoadMaterials()
        {
            List<Material> materials = new List<Material>();
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand("SELECT Id, TenSanPham, DonVi FROM VatLieu WHERE HoatDong = 1", conn);
                SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    materials.Add(new Material
                    {
                        Id = reader.GetInt32(0),
                        TenSanPham = reader.GetString(1),
                        DonVi = reader.IsDBNull(2) ? null : reader.GetString(2)
                    });
                }
            }
            return materials;
        }

        private void LoadImportData()
        {
            importSummaries.Clear();
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string query = @"
            SELECT 
                NgayNhap,
                COUNT(*) as SoLuongCount,
                SUM(TongTien) as TongTienSum
            FROM NhapHang
            GROUP BY NgayNhap
            ORDER BY NgayNhap DESC";
                SqlCommand cmd = new SqlCommand(query, conn);
                SqlDataReader reader = cmd.ExecuteReader();
                int stt = 1;
                while (reader.Read())
                {
                    var summary = new ImportSummary
                    {
                        Stt = stt++,
                        NgayNhap = reader.GetDateTime(0),
                        SoLuongCount = reader.GetInt32(1),
                        TongTienSum = reader.GetDecimal(2)
                    };
                    importSummaries.Add(summary);
                }
            }
            ApplyFilters();
        }

        private void UpdateTotals()
        {
            var items = dgNhapHang?.ItemsSource as IEnumerable<ImportSummary> ?? new List<ImportSummary>();
            int totalCount = items.Count();
            decimal totalTien = items.Sum(i => i.TongTienSum);

            if (txtTotalNhapHang != null)
                txtTotalNhapHang.Text = totalCount.ToString();

            if (txtTotalTien != null)
                txtTotalTien.Text = totalTien.ToString("N0") + " VNĐ";
        }

        private void FilterNhapHang_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void BtnThemNhapHang_Click(object sender, RoutedEventArgs e)
        {
            List<Material> materials = LoadMaterials();
            AddImportDialog dialog = new AddImportDialog(materials);
            if (dialog.ShowDialog() == true)
            {
                LoadImportData();
            }
        }

        private void DgNhapHang_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgNhapHang != null && dgNhapHang.SelectedItem != null)
            {
                dgNhapHang.ContextMenu.IsEnabled = true;
            }
        }

        private void DgNhapHang_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (dgNhapHang != null)
            {
                var row = UIElementHelper.FindVisualParent<DataGridRow>((DependencyObject)e.OriginalSource);
                if (row != null)
                {
                    row.IsSelected = true;
                    e.Handled = true;
                }
            }
        }

        private void MenuViewDetail_Click(object sender, RoutedEventArgs e)
        {
            if (dgNhapHang?.SelectedItem is ImportSummary selectedSummary)
            {
                ViewImportDetailDialog dialog = new ViewImportDetailDialog(selectedSummary.NgayNhap);
                dialog.ShowDialog();
                LoadImportData();
            }
        }

        private void BtnDanhSachVatLieu_Click(object sender, RoutedEventArgs e)
        {
            MaterialListDialog dialog = new MaterialListDialog();
            if (dialog.ShowDialog() == true)
            {
                LoadImportData();
            }
        }

        private void ApplyFilters()
        {
            if (!IsLoaded) return;

            var filteredSummaries = importSummaries.AsEnumerable();

            // --- Xác định ngày/tháng/năm được chọn ---
            int? selectedDay = null;
            if (cbDay?.SelectedItem is ComboBoxItem dayItem &&
                int.TryParse(dayItem.Content.ToString(), out int d))
                selectedDay = d;

            int? selectedMonth = null;
            if (cbMonth?.SelectedItem is ComboBoxItem monthItem &&
                int.TryParse(monthItem.Content.ToString(), out int m))
                selectedMonth = m;

            int? selectedYear = null;
            if (cbYear?.SelectedItem != null)
            {
                string yearText = cbYear.SelectedItem.ToString();
                if (int.TryParse(yearText, out int y))
                    selectedYear = y;
            }

            // --- Lọc theo năm (nếu có chọn năm nhưng chưa chọn tháng) ---
            if (selectedYear.HasValue && !selectedMonth.HasValue)
            {
                filteredSummaries = filteredSummaries.Where(o => o.NgayNhap.Year == selectedYear.Value);
            }

            // --- Lọc theo kỳ tháng (25 -> 24) ---
            if (selectedMonth.HasValue)
            {
                int currentMonth = selectedMonth.Value;

                if (selectedYear.HasValue)
                {
                    // ✅ Có chọn năm → lọc đúng kỳ trong năm đó
                    int yearForPeriod = selectedYear.Value;
                    DateTime startDate = new DateTime(yearForPeriod, currentMonth, 25).AddMonths(-1);
                    DateTime endDate = new DateTime(yearForPeriod, currentMonth, 24);
                    if (currentMonth == 1)
                        startDate = new DateTime(yearForPeriod - 1, 12, 25);

                    filteredSummaries = filteredSummaries.Where(o =>
                        o.NgayNhap.Date >= startDate.Date &&
                        o.NgayNhap.Date <= endDate.Date);
                }
                else
                {
                    // ✅ Không chọn năm → lấy tất cả các năm nhưng kỳ đúng tháng
                    filteredSummaries = filteredSummaries.Where(o =>
                    {
                        int year = o.NgayNhap.Year;
                        DateTime startDate = new DateTime(year, currentMonth, 25).AddMonths(-1);
                        DateTime endDate = new DateTime(year, currentMonth, 24);
                        if (currentMonth == 1)
                            startDate = new DateTime(year - 1, 12, 25);

                        return o.NgayNhap.Date >= startDate.Date &&
                               o.NgayNhap.Date <= endDate.Date;
                    });
                }
            }

            // --- Lọc theo ngày (nếu có chọn) ---
            if (selectedDay.HasValue)
            {
                filteredSummaries = filteredSummaries.Where(o => o.NgayNhap.Day == selectedDay.Value);
            }

            // --- Cập nhật DataGrid ---
            if (dgNhapHang != null)
            {
                dgNhapHang.ItemsSource = filteredSummaries.ToList();
                dgNhapHang.Items.Refresh();
            }

            UpdateTotals();

            // --- Ghi chú kỳ tháng (hiển thị ở txtPeriodNote) ---
            if (txtPeriodNote != null)
            {
                if (selectedMonth.HasValue)
                {
                    int yearForPeriod = selectedYear ?? DateTime.Now.Year;
                    int currentMonth = selectedMonth.Value;
                    DateTime startDate = new DateTime(yearForPeriod, currentMonth, 25).AddMonths(-1);
                    DateTime endDate = new DateTime(yearForPeriod, currentMonth, 24);
                    if (currentMonth == 1)
                        startDate = new DateTime(yearForPeriod - 1, 12, 25);

                    txtPeriodNote.Text = $" (tháng {currentMonth} {startDate:dd/MM} - {endDate:dd/MM})";
                }
                else
                {
                    txtPeriodNote.Text = " (tất cả)";
                }
            }
        }


        private static class UIElementHelper
        {
            public static T FindVisualParent<T>(DependencyObject child) where T : DependencyObject
            {
                var parentObject = VisualTreeHelper.GetParent(child);
                if (parentObject == null) return null;
                if (parentObject is T parent) return parent;
                return FindVisualParent<T>(parentObject);
            }
        }
    }
}