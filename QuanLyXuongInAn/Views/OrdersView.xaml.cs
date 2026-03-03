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
    public partial class OrdersView : UserControl
    {
        private string connectionString = ConfigurationManager.ConnectionStrings["DB"].ConnectionString;
        private List<QuanLyXuongInAn.Models.Order> orders = new List<QuanLyXuongInAn.Models.Order>();
        private List<Customer> allCustomers = new List<Customer>();    // tất cả KH
        private List<Customer> activeCustomers = new List<Customer>(); // KH đang hoạt động
        public OrdersView()
        {
            InitializeComponent();

            LoadYears();
            LoadCustomers();
            LoadOrders();

            // ✅ Mặc định hiển thị tất cả đơn
            if (cbMonth != null) cbMonth.SelectedIndex = 0; // "Tháng"
            if (cbYear != null) cbYear.SelectedItem = "Năm"; // "Năm"
            if (cbDay != null) cbDay.SelectedIndex = 0; // "Ngày"

            if (cbFilterStatus != null)
            {
                // Nếu combobox status có item "Tất cả" ở index 0
                cbFilterStatus.SelectedIndex = 0;
            }

            if (dgOrders != null) dgOrders.ItemsSource = orders;

            Loaded += (s, e) =>
            {
                ApplyFilters(); // hiển thị tất cả đơn
                UpdateTotalOrders();
            };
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

        private void LoadCustomers()
        {
            allCustomers.Clear();
            activeCustomers.Clear();

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                // Lấy tất cả khách hàng (dùng cho DataGrid hiển thị)
                SqlCommand cmdAll = new SqlCommand("SELECT Id, Ten, HoatDong FROM KhachHang", conn);
                SqlDataReader readerAll = cmdAll.ExecuteReader();
                while (readerAll.Read())
                {
                    var customer = new Customer
                    {
                        Id = readerAll.GetInt32(0),
                        Ten = readerAll.GetString(1)
                    };
                    allCustomers.Add(customer);

                    // Lọc thêm HoatDong != 0 cho dialog
                    if (readerAll.GetInt32(2) != 0)
                    {
                        activeCustomers.Add(customer);
                    }
                }
                readerAll.Close();
            }
        }

        private void LoadOrders()
        {
            orders.Clear();
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand(
                    "SELECT dh.Id, dh.IdKhachHang, dh.TongSoLuong, dh.ThanhTien, " +
                    "dh.Thue, dh.ThanhTienSauThue, dh.TinhTrang, dh.NgayDatHang, " +
                    "dh.NgayGiaoHang, dh.NgayHoanThanh, dh.GhiChu, kh.Ten AS KhachHangTen " +
                    "FROM DonHang dh " +
                    "LEFT JOIN KhachHang kh ON dh.IdKhachHang = kh.Id " +
                    "ORDER BY dh.Id DESC", conn);
                SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    var order = new QuanLyXuongInAn.Models.Order
                    {
                        Id = reader.GetInt32(0),
                        IdKhachHang = reader.GetInt32(1),
                        TongSoLuong = reader.IsDBNull(2) ? 0 : reader.GetInt32(2),
                        ThanhTien = reader.IsDBNull(3) ? 0 : reader.GetDecimal(3),
                        Thue = reader.GetInt32(4),
                        ThanhTienSauThue = reader.IsDBNull(5) ? 0 : reader.GetDecimal(5),
                        TinhTrang = reader.IsDBNull(6) ? "Đang xử lý" : reader.GetString(6).Trim(),
                        NgayDatHang = reader.IsDBNull(7) ? DateTime.Now : reader.GetDateTime(7),
                        NgayGiaoHang = reader.IsDBNull(8) ? DateTime.Now : reader.GetDateTime(8),
                        NgayHoanThanh = reader.IsDBNull(9) ? (DateTime?)null : reader.GetDateTime(9), // ✅ thêm dòng này
                        GhiChu = reader.IsDBNull(10) ? string.Empty : reader.GetString(10),
                        KhachHang = allCustomers.FirstOrDefault(c => c.Id == reader.GetInt32(1))
                    };
                    orders.Add(order);
                }
            }

            ApplyFilters(); // Refresh grid theo filter hiện tại
        }

        private void UpdateTotalOrders()
        {
            if (txtTotalOrders != null && dgOrders != null)
                txtTotalOrders.Text = dgOrders.Items.Count.ToString();
            else
                txtTotalOrders.Text = "0";
        }

        private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (IsLoaded) ApplyFilters();
        }

        private void CbFilterStatus_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (IsLoaded) ApplyFilters();
        }

        private void BtnThemDonHang_Click(object sender, RoutedEventArgs e)
        {
            AddOrderDialog dialog = new AddOrderDialog(activeCustomers);
            if (dialog.ShowDialog() == true)
            {
                LoadOrders();
                string khachHangTen = activeCustomers.FirstOrDefault(c => c.Id == dialog.CreatedOrder.IdKhachHang)?.Ten ?? "khách hàng không rõ";
                LogToHistory($"Đã thêm đơn hàng mới của công ty {khachHangTen} (ID={dialog.CreatedOrder.Id})");
            }
        }

        private void DgOrders_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgOrders?.SelectedItem != null)
            {
                dgOrders.ContextMenu.IsEnabled = true;
            }
        }

        private void DgOrders_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (dgOrders != null)
            {
                var row = UIElementHelper.FindVisualParent<DataGridRow>((DependencyObject)e.OriginalSource);
                if (row != null)
                {
                    row.IsSelected = true;
                    e.Handled = true;

                    var selectedOrder = dgOrders.SelectedItem as QuanLyXuongInAn.Models.Order;
                    if (selectedOrder != null)
                    {
                        // Ẩn/hiện menu xuất hóa đơn
                        var menuExportInvoice = dgOrders.ContextMenu.Items
                            .OfType<MenuItem>()
                            .FirstOrDefault(m => m.Name == "menuExportInvoice");
                        if (menuExportInvoice != null)
                        {
                            menuExportInvoice.Visibility = (selectedOrder.TinhTrang == "Đã hoàn thành" || selectedOrder.TinhTrang == "Giao thiếu")
                                ? Visibility.Visible
                                : Visibility.Collapsed;
                        }

                        // Ẩn/hiện menu xem sản phẩm giao thiếu (cập nhật để bao gồm cả đơn đã hoàn thành có lịch sử giao thiếu)
                        var menuViewPartial = dgOrders.ContextMenu.Items
                            .OfType<MenuItem>()
                            .FirstOrDefault(m => m.Name == "menuViewPartial");
                        if (menuViewPartial != null)
                        {
                            bool hasPartialDelivery = selectedOrder.TinhTrang == "Giao thiếu" || (selectedOrder.TinhTrang == "Đã hoàn thành" && HasGiaoThieuHistory(selectedOrder.Id));
                            menuViewPartial.Visibility = hasPartialDelivery ? Visibility.Visible : Visibility.Collapsed;
                        }
                    }
                }
            }
        }

        private void MenuEdit_Click(object sender, RoutedEventArgs e)
        {
            if (dgOrders?.SelectedItem is QuanLyXuongInAn.Models.Order selectedOrder)
            {
                EditOrderDialog dialog = new EditOrderDialog(selectedOrder.Id, allCustomers);
                if (dialog.ShowDialog() == true)
                {
                    LoadOrders();
                    LogToHistory($"Đã chỉnh sửa đơn hàng ID={selectedOrder.Id} của công ty {selectedOrder.KhachHang?.Ten}");
                }
            }
        }

        private void MenuViewDetail_Click(object sender, RoutedEventArgs e)
        {
            if (dgOrders?.SelectedItem is QuanLyXuongInAn.Models.Order selectedOrder)
            {
                ViewOrderDetailDialog dialog = new ViewOrderDetailDialog(selectedOrder.Id);
                if (dialog.ShowDialog() == true)
                {
                    LoadOrders();
                }
            }
        }

        private void MenuEditState_Click(object sender, RoutedEventArgs e)
        {
            if (dgOrders?.SelectedItem is QuanLyXuongInAn.Models.Order selectedOrder)
            {
                EditStateDialog dialog = new EditStateDialog(selectedOrder.Id);
                if (dialog.ShowDialog() == true)
                {
                    LoadOrders();
                }
            }
        }

        private void MenuViewPartialDelivery_Click(object sender, RoutedEventArgs e)
        {
            if (dgOrders?.SelectedItem is QuanLyXuongInAn.Models.Order selectedOrder)
            {
                var dialog = new PartialDeliveryViewDialog(selectedOrder.Id);
                dialog.ShowDialog();
            }
        }

        private void MenuExportInvoice_Click(object sender, RoutedEventArgs e)
        {
            if (dgOrders?.SelectedItem is QuanLyXuongInAn.Models.Order selectedOrder)
            {
                ExportInvoiceDialog dialog = new ExportInvoiceDialog(selectedOrder.Id);
                if (dialog.ShowDialog() == true)
                {
                    LoadOrders();
                }
            }
        }

        private void FilterOrders_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (IsLoaded) ApplyFilters();
        }

        private bool HasGiaoThieuHistory(int orderId)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand("SELECT COUNT(*) FROM GiaoThieu WHERE IdDonHang = @Id", conn);
                cmd.Parameters.AddWithValue("@Id", orderId);
                int count = (int)cmd.ExecuteScalar();
                return count > 0;
            }
        }

        private void ApplyFilters()
        {
            if (!IsLoaded) return;

            var filteredOrders = orders.AsEnumerable();

            // Xác định giá trị ngày/tháng/năm được chọn
            int? selectedDay = null;
            if (cbDay?.SelectedItem is ComboBoxItem dayItem &&
                int.TryParse(dayItem.Content.ToString(), out int d))
                selectedDay = d;

            int? selectedMonth = null;
            if (cbMonth?.SelectedItem is ComboBoxItem monthItem &&
                int.TryParse(monthItem.Content.ToString(), out int m))
                selectedMonth = m;

            // 👉 Xử lý năm: nếu chọn "Năm" thì selectedYear = null (để hiển thị tất cả)
            int? selectedYear = null;
            if (cbYear?.SelectedItem != null)
            {
                string yearText = cbYear.SelectedItem.ToString();
                if (int.TryParse(yearText, out int y))
                    selectedYear = y;
            }


            // Áp dụng filter năm trước
            if (selectedYear.HasValue && !selectedMonth.HasValue)
            {
                filteredOrders = filteredOrders.Where(o => o.NgayGiaoHang.Year == selectedYear.Value);
            }

            // Áp dụng period nếu chọn tháng
            // ✅ Áp dụng lọc theo kỳ tháng
            if (selectedMonth.HasValue)
            {
                int currentMonth = selectedMonth.Value;

                if (selectedYear.HasValue)
                {
                    // Nếu chọn cả năm → lọc kỳ tháng đó trong năm cụ thể
                    int yearForPeriod = selectedYear.Value;

                    DateTime startDate = new DateTime(yearForPeriod, currentMonth, 25).AddMonths(-1);
                    DateTime endDate = new DateTime(yearForPeriod, currentMonth, 24);

                    if (currentMonth == 1)
                        startDate = new DateTime(yearForPeriod - 1, 12, 25);

                    filteredOrders = filteredOrders.Where(o =>
                        o.NgayGiaoHang.Date >= startDate.Date &&
                        o.NgayGiaoHang.Date <= endDate.Date);
                }
                else
                {
                    // ✅ Nếu chọn "Năm" → lấy tất cả các năm nhưng đúng kỳ tháng (25 -> 24)
                    filteredOrders = filteredOrders.Where(o =>
                    {
                        int year = o.NgayGiaoHang.Year;
                        DateTime startDate = new DateTime(year, currentMonth, 25).AddMonths(-1);
                        DateTime endDate = new DateTime(year, currentMonth, 24);

                        if (currentMonth == 1)
                            startDate = new DateTime(year - 1, 12, 25);

                        return o.NgayGiaoHang.Date >= startDate.Date &&
                               o.NgayGiaoHang.Date <= endDate.Date;
                    });
                }
            }


            // Áp dụng filter ngày
            if (selectedDay.HasValue)
            {
                filteredOrders = filteredOrders.Where(o => o.NgayGiaoHang.Day == selectedDay.Value);
            }

            // Lọc theo trạng thái (cập nhật để filter "Giao thiếu" bao gồm cả đơn đã hoàn thành có lịch sử giao thiếu)
            if (cbFilterStatus?.SelectedItem is ComboBoxItem statusItem && statusItem.Content.ToString() != "Tất cả")
            {
                string status = statusItem.Content.ToString();
                if (status == "Giao thiếu")
                {
                    // Bao gồm cả "Giao thiếu" và "Đã hoàn thành" với lịch sử giao thiếu
                    filteredOrders = filteredOrders.Where(o => o.TinhTrang == "Giao thiếu" || (o.TinhTrang == "Đã hoàn thành" && HasGiaoThieuHistory(o.Id)));
                }
                else if (status == "Giao thiếu đã hoàn thành")
                {
                    filteredOrders = filteredOrders.Where(o => o.TinhTrang == "Đã hoàn thành" && HasGiaoThieuHistory(o.Id));
                }
                else
                {
                    filteredOrders = filteredOrders.Where(o => o.TinhTrang == status);
                }
            }

            // Lọc theo tìm kiếm
            if (!string.IsNullOrWhiteSpace(txtSearch?.Text))
            {
                string keyword = txtSearch.Text.ToLower();
                filteredOrders = filteredOrders.Where(o =>
                    (o.KhachHang?.Ten?.ToLower().Contains(keyword) ?? false) ||
                    o.Id.ToString().Contains(keyword));
            }

            // Cập nhật DataGrid
            if (dgOrders != null)
            {
                dgOrders.ItemsSource = filteredOrders.ToList();
                dgOrders.Items.Refresh();
            }
            UpdateTotalOrders();

            // Cập nhật ghi chú kỳ
            if (txtPeriodNote != null)
            {
                if (selectedMonth.HasValue)
                {
                    int yearForPeriod = selectedYear ?? DateTime.Now.Year;
                    int currentMonth = selectedMonth.Value;
                    DateTime startDate = new DateTime(yearForPeriod, currentMonth, 25).AddMonths(-1);
                    DateTime endDate = new DateTime(yearForPeriod, currentMonth, 24);

                    if (currentMonth == 1)
                    {
                        startDate = new DateTime(yearForPeriod - 1, 12, 25);
                    }

                    txtPeriodNote.Text = $" (tháng {currentMonth} {startDate:dd/MM} - {endDate:dd/MM})";
                }
                else
                {
                    txtPeriodNote.Text = " (tất cả)";
                }
            }
        }

        private void LogToHistory(string noiDung)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand(
                    "INSERT INTO LichSu (NoiDung, NgayGhi) VALUES (@NoiDung, GETDATE())", conn);
                cmd.Parameters.AddWithValue("@NoiDung", noiDung);
                cmd.ExecuteNonQuery();
            }
        }
    }

    public static class UIElementHelper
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