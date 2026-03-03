using QuanLyXuongInAn.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Configuration;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;

namespace QuanLyXuongInAn.Views.Dialogs
{
    public partial class EditOrderDialog : Window, INotifyPropertyChanged
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["DB"].ConnectionString;
        private readonly List<Customer> customers;
        private readonly ObservableCollection<OrderDetail> _productDetails;
        private readonly int _orderId;
        private DateTime? _ngayDatHang;
        private DateTime? _ngayGiaoHang;
        private DateTime? _ngayHoanThanh;
        private bool _isOrderCompleted;

        public event PropertyChangedEventHandler PropertyChanged;

        public DateTime? NgayDatHang
        {
            get => _ngayDatHang;
            set
            {
                _ngayDatHang = value;
                OnPropertyChanged(nameof(NgayDatHang));
            }
        }

        public DateTime? NgayGiaoHang
        {
            get => _ngayGiaoHang;
            set
            {
                _ngayGiaoHang = value;
                OnPropertyChanged(nameof(NgayGiaoHang));
            }
        }

        public DateTime? NgayHoanThanh
        {
            get => _ngayHoanThanh;
            set
            {
                _ngayHoanThanh = value;
                OnPropertyChanged(nameof(NgayHoanThanh));
            }
        }

        public bool IsOrderCompleted
        {
            get => _isOrderCompleted;
            set
            {
                _isOrderCompleted = value;
                OnPropertyChanged(nameof(IsOrderCompleted));
            }
        }

        public EditOrderDialog(int orderId, List<Customer> customers)
        {
            InitializeComponent();
            DataContext = this;
            _orderId = orderId;
            this.customers = customers;
            cbKhachHang.ItemsSource = this.customers;
            _productDetails = new ObservableCollection<OrderDetail>();
            LoadOrderData();
            dgProductDetails.ItemsSource = _productDetails;
            dgProductDetails.PreviewKeyDown += DgProductDetails_PreviewKeyDown;
            UpdateSummary();
        }

        private void LoadOrderData()
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                // Load order header
                SqlCommand cmdOrder = new SqlCommand(
                    @"SELECT dh.IdKhachHang, dh.Thue, dh.NgayDatHang, dh.NgayGiaoHang, dh.NgayHoanThanh, dh.TinhTrang, dh.GhiChu 
                      FROM DonHang dh 
                      WHERE dh.Id = @Id", conn);
                cmdOrder.Parameters.AddWithValue("@Id", _orderId);
                using (SqlDataReader reader = cmdOrder.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        int customerId = reader.GetInt32(0);
                        int tax = reader.IsDBNull(1) ? 0 : reader.GetInt32(1);
                        NgayDatHang = reader.IsDBNull(2) ? (DateTime?)null : reader.GetDateTime(2);
                        NgayGiaoHang = reader.IsDBNull(3) ? (DateTime?)null : reader.GetDateTime(3);
                        NgayHoanThanh = reader.IsDBNull(4) ? (DateTime?)null : reader.GetDateTime(4);
                        IsOrderCompleted = reader.GetString(5) == "Đã hoàn thành";
                        string note = reader.IsDBNull(6) ? "" : reader.GetString(6);

                        cbKhachHang.SelectedValue = customerId;
                        txtThue.Text = tax.ToString();
                        txtGhiChu.Text = note;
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
                            SKU = reader.IsDBNull(2) ? "" : reader[2].ToString(), // Đọc an toàn cho cả INT/VARCHAR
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

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void BtnClear_Click(object sender, RoutedEventArgs e)
        {
            _productDetails.Clear();
            LoadEmptyRows();
            UpdateSummary();
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateOrderInput()) return;

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                SqlTransaction transaction = conn.BeginTransaction();

                try
                {
                    // 1. Cập nhật đơn hàng (không cập nhật TinhTrang)
                    SqlCommand cmd = new SqlCommand(
                        @"UPDATE DonHang 
                          SET IdKhachHang = @IdKhachHang, 
                              Thue = @Thue, 
                              NgayDatHang = @NgayDatHang, 
                              NgayGiaoHang = @NgayGiaoHang, 
                              NgayHoanThanh = @NgayHoanThanh, 
                              GhiChu = @GhiChu
                          WHERE Id = @Id", conn, transaction);

                    cmd.Parameters.AddWithValue("@Id", _orderId);
                    cmd.Parameters.AddWithValue("@IdKhachHang", cbKhachHang.SelectedValue);
                    cmd.Parameters.AddWithValue("@Thue", int.TryParse(txtThue.Text, out int taxx) ? taxx : 0);
                    cmd.Parameters.AddWithValue("@NgayDatHang", (object)dpNgayDatHang.SelectedDate ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@NgayGiaoHang", (object)dpNgayGiaoHang.SelectedDate ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@NgayHoanThanh", (object)dpNgayHoanThanh.SelectedDate ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@GhiChu", (object)txtGhiChu.Text ?? DBNull.Value);

                    cmd.ExecuteNonQuery();

                    // 2. Xóa chi tiết đơn hàng cũ
                    SqlCommand deleteCmd = new SqlCommand(
                        @"DELETE FROM ChiTietDonHang WHERE IdDonHang = @Id", conn, transaction);
                    deleteCmd.Parameters.AddWithValue("@Id", _orderId);
                    deleteCmd.ExecuteNonQuery();

                    // 3. Thêm chi tiết đơn hàng mới
                    foreach (var detail in _productDetails.Where(d => !string.IsNullOrWhiteSpace(d.TenSanPham) && d.SoLuong > 0))
                    {
                        SqlCommand detailCmd = new SqlCommand(
                            @"INSERT INTO ChiTietDonHang (IdDonHang, MaDonHang, TenSanPham, SKU, SoLuong, DonViTinh, DonGia, KichThuoc)
                              VALUES (@IdDonHang, @MaDonHang, @TenSanPham, @SKU, @SoLuong, @DonViTinh, @DonGia, @KichThuoc)",
                            conn, transaction);

                        detailCmd.Parameters.AddWithValue("@IdDonHang", _orderId);
                        detailCmd.Parameters.AddWithValue("@MaDonHang", detail.MaDonHang);
                        detailCmd.Parameters.AddWithValue("@TenSanPham", detail.TenSanPham);
                        detailCmd.Parameters.AddWithValue("@SKU", detail.SKU);
                        detailCmd.Parameters.AddWithValue("@SoLuong", detail.SoLuong);
                        detailCmd.Parameters.AddWithValue("@DonViTinh", (object)detail.DonViTinh ?? DBNull.Value);
                        detailCmd.Parameters.AddWithValue("@DonGia", (object)detail.DonGia ?? DBNull.Value);
                        detailCmd.Parameters.AddWithValue("@KichThuoc", (object)detail.KichThuoc ?? DBNull.Value);

                        detailCmd.ExecuteNonQuery();
                    }

                    // 4. Cập nhật tổng số lượng, thành tiền, thuế
                    SqlCommand updateCmd = new SqlCommand(
                        @"UPDATE DonHang
                          SET TongSoLuong = (SELECT SUM(SoLuong) FROM ChiTietDonHang WHERE IdDonHang = @IdDonHang),
                              ThanhTien = (SELECT SUM(SoLuong * DonGia) FROM ChiTietDonHang WHERE IdDonHang = @IdDonHang),
                              Thue = @Thue
                          WHERE Id = @IdDonHang", conn, transaction);

                    updateCmd.Parameters.AddWithValue("@IdDonHang", _orderId);
                    updateCmd.Parameters.AddWithValue("@Thue", int.TryParse(txtThue.Text, out int tax) ? tax : 0);
                    updateCmd.ExecuteNonQuery();

                    transaction.Commit();

                    MessageBox.Show("Cập nhật đơn hàng thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                    DialogResult = true;
                    Close();
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    MessageBox.Show($"Lỗi khi cập nhật đơn hàng: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private bool ValidateOrderInput()
        {
            // Check for required fields
            if (cbKhachHang.SelectedValue == null)
            {
                MessageBox.Show("Vui lòng chọn khách hàng.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
            if (dpNgayDatHang.SelectedDate == null)
            {
                MessageBox.Show("Vui lòng chọn ngày đặt hàng.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
            if (dpNgayGiaoHang.SelectedDate == null)
            {
                MessageBox.Show("Vui lòng chọn ngày giao hàng.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
            if (string.IsNullOrWhiteSpace(txtThue.Text))
            {
                MessageBox.Show("Vui lòng nhập thuế.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
            if (!decimal.TryParse(txtThue.Text, out decimal tax) || tax < 0)
            {
                MessageBox.Show("Thuế phải là số và không âm.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            // Format and validate dates
            dpNgayDatHang.SelectedDate = dpNgayDatHang.SelectedDate?.Date;
            dpNgayGiaoHang.SelectedDate = dpNgayGiaoHang.SelectedDate?.Date;
            dpNgayHoanThanh.SelectedDate = dpNgayHoanThanh.SelectedDate?.Date;

            if (dpNgayGiaoHang.SelectedDate < dpNgayDatHang.SelectedDate)
            {
                MessageBox.Show("Ngày giao hàng không được nhỏ hơn ngày đặt hàng.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            if (IsOrderCompleted && dpNgayHoanThanh.SelectedDate == null)
            {
                MessageBox.Show("Vui lòng chọn ngày hoàn thành cho đơn hàng đã hoàn thành.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            if (dpNgayHoanThanh.SelectedDate != null && dpNgayHoanThanh.SelectedDate < dpNgayDatHang.SelectedDate)
            {
                MessageBox.Show("Ngày hoàn thành không được nhỏ hơn ngày đặt hàng.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            if (!IsOrderCompleted && dpNgayHoanThanh.SelectedDate != null)
            {
                MessageBox.Show("Ngày hoàn thành chỉ được nhập khi trạng thái đơn hàng là 'Đã hoàn thành'.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            // Validate product details
            foreach (var detail in _productDetails)
            {
                bool hasAnyData = !string.IsNullOrWhiteSpace(detail.TenSanPham) ||
                                  !string.IsNullOrWhiteSpace(detail.SKU) ||
                                  !string.IsNullOrWhiteSpace(detail.DonViTinh) ||
                                  !string.IsNullOrWhiteSpace(detail.KichThuoc) ||
                                  detail.SoLuong > 0 ||
                                  detail.DonGia.HasValue;

                if (hasAnyData)
                {
                    if (string.IsNullOrWhiteSpace(detail.TenSanPham))
                    {
                        MessageBox.Show("Tên sản phẩm không được để trống.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                        return false;
                    }
                    if (string.IsNullOrWhiteSpace(detail.SKU))
                    {
                        MessageBox.Show("SKU không được để trống.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                        return false;
                    }
                    if (string.IsNullOrWhiteSpace(detail.DonViTinh))
                    {
                        MessageBox.Show("Đơn vị tính không được để trống.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                        return false;
                    }
                    if (string.IsNullOrWhiteSpace(detail.KichThuoc))
                    {
                        MessageBox.Show("Kích thước không được để trống.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                        return false;
                    }
                    if (!detail.SoLuong.HasValue || detail.SoLuong <= 0)
                    {
                        MessageBox.Show("Số lượng phải lớn hơn 0.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                        return false;
                    }
                    if (!detail.DonGia.HasValue || detail.DonGia <= 0)
                    {
                        MessageBox.Show("Đơn giá phải lớn hơn 0.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                        return false;
                    }
                }
            }

            // Nếu không có dòng nào hợp lệ thì cũng báo lỗi
            if (!_productDetails.Any(d =>
                    !string.IsNullOrWhiteSpace(d.TenSanPham) &&
                    !string.IsNullOrWhiteSpace(d.SKU) &&
                    d.SoLuong > 0 &&
                    d.DonGia.HasValue))
            {
                MessageBox.Show("Đơn hàng phải có ít nhất 1 sản phẩm hợp lệ.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            return true;
        }

        private void LoadEmptyRows()
        {
            _productDetails.Clear();
            for (int i = 1; i <= 500; i++)
            {
                _productDetails.Add(new OrderDetail
                {
                    STT = i
                });
            }
            dgProductDetails.ItemsSource = _productDetails;
            UpdateSummary();
        }

        private void TxtThue_TextChanged(object sender, TextChangedEventArgs e)
        {
            UpdateSummary();
        }

        private void UpdateSummary()
        {
            int totalItems = _productDetails.Count(d => d.SoLuong > 0);
            decimal totalAmount = _productDetails.Sum(d => d.ThanhTien ?? 0);
            decimal taxPercent = 0;
            if (!string.IsNullOrWhiteSpace(txtThue.Text))
            {
                decimal.TryParse(txtThue.Text, out taxPercent);
            }
            int totalAllItems = _productDetails.Sum(d => (int?)d.SoLuong) ?? 0;
            int totalSKU = _productDetails
                .Where(d => !string.IsNullOrEmpty(d.SKU))
                .Sum(d =>
                {
                    // Nếu SKU là số hợp lệ → cộng lại
                    if (int.TryParse(d.SKU, out int skuValue))
                        return skuValue;
                    return 0; // Nếu SKU không phải số thì bỏ qua
                });

            decimal totalFinal = totalAmount + (totalAmount * taxPercent / 100m);
            decimal totalVAT = totalAmount * taxPercent / 100m;

            txtTotalItems.Text = totalItems.ToString("N0");        // ví dụ 1,000
            txtTotalAllItems.Text = totalAllItems.ToString("N0");  // ví dụ 10,000
            txtTotalSKU.Text = totalSKU.ToString("N0");            // ví dụ 100
            txtTotalAmount.Text = totalAmount.ToString("N0") + " VNĐ";
            txtTotalFinal.Text = totalFinal.ToString("N0") + " VNĐ";
            txtVAT.Text = totalVAT.ToString("N0") + " VNĐ";
        }

        private void DgProductDetails_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.V && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            {
                e.Handled = true;
                PasteFromClipboard();
            }
            else if (e.Key == Key.Delete)
            {
                e.Handled = true;
                // Xóa các row được select (hỗ trợ multiple select nếu cần)
                var selectedItems = dgProductDetails.SelectedItems.Cast<OrderDetail>().ToList();
                if (selectedItems.Any())
                {
                    foreach (var item in selectedItems)
                    {
                        _productDetails.Remove(item);
                    }
                    RenumberSTT();
                    UpdateSummary();
                }
            }
        }

        private void PasteFromClipboard()
        {
            try
            {
                string clipboardText = Clipboard.GetText();
                if (string.IsNullOrEmpty(clipboardText)) return;

                // Check if the clipboard contains newlines (multi-row paste) or not (single-cell paste)
                if (!clipboardText.Contains("\r") && !clipboardText.Contains("\n"))
                {
                    // Single-cell paste
                    PasteToSingleCell(clipboardText);
                }
                else
                {
                    // Multi-row paste
                    PasteToMultipleRows(clipboardText);
                }

                dgProductDetails.Items.Refresh();
                UpdateSummary();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi dán dữ liệu: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void PasteToSingleCell(string clipboardText)
        {
            if (dgProductDetails.CurrentCell == null || !(dgProductDetails.CurrentCell.Item is OrderDetail detail)) return;

            int rowIndex = _productDetails.IndexOf(detail);
            if (rowIndex < 0) return;

            string columnName = dgProductDetails.CurrentCell.Column?.GetCellContent(detail)?.GetBindingExpression(TextBlock.TextProperty)?.ParentBinding?.Path?.Path;
            if (string.IsNullOrEmpty(columnName)) return;

            string input = clipboardText.Trim();

            switch (columnName)
            {
                case "MaDonHang":
                    detail.MaDonHang = input;
                    break;
                case "TenSanPham":
                    detail.TenSanPham = input;
                    break;
                case "SKU":
                    detail.SKU = input;
                    break;
                case "SoLuong":
                    input = input.Replace(",", "").Replace(".", ""); // bỏ dấu phẩy hoặc chấm
                    if (int.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out int soLuong) && soLuong >= 0)
                    {
                        detail.SoLuong = soLuong;
                    }
                    else
                    {
                        MessageBox.Show("Số lượng phải là số nguyên không âm.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                    break;
                case "DonViTinh":
                    string normalized = input.ToLower();
                    var validUnits = new Dictionary<string, string>
                    {
                        { "cái", "Cái" },
                        { "bộ", "Bộ" },
                        { "kg", "Kg" },
                        { "g", "G" }
                    };
                    if (validUnits.ContainsKey(normalized))
                    {
                        detail.DonViTinh = validUnits[normalized];
                    }
                    else
                    {
                        MessageBox.Show("Đơn vị tính phải là một trong: Cái, Bộ, Kg, G.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                    break;
                case "DonGia":
                    input = input.Replace(",", "").Replace(".", "");
                    if (decimal.TryParse(input, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal donGia) && donGia >= 0)
                    {
                        detail.DonGia = donGia;
                    }
                    else
                    {
                        MessageBox.Show("Đơn giá phải là số không âm.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                    break;
                case "KichThuoc":
                    detail.KichThuoc = input;
                    break;
                case "ThanhTien":
                    // Bỏ qua, sẽ tự tính lại
                    break;
                default:
                    return;
            }

            // Luôn tính lại thành tiền
            if (columnName == "SoLuong" || columnName == "DonGia")
            {
                detail.ThanhTien = (detail.SoLuong ?? 0) * (detail.DonGia ?? 0);
            }
        }

        private void PasteToMultipleRows(string clipboardText)
        {
            string[] rows = clipboardText.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

            int lastRowWithData = _productDetails
                .TakeWhile(d => !string.IsNullOrWhiteSpace(d.TenSanPham) || (d.SoLuong.HasValue && d.SoLuong > 0))
                .Count();

            int startRow = dgProductDetails.SelectedIndex >= 0 ? dgProductDetails.SelectedIndex : lastRowWithData;

            var validUnits = new Dictionary<string, string>
            {
                { "cái", "Cái" },
                { "bộ", "Bộ" },
                { "kg", "Kg" },
                { "g", "G" }
            };

            for (int i = 0; i < rows.Length && (startRow + i) < _productDetails.Count; i++)
            {
                string[] columns = rows[i].Split('\t'); // tab-separated values
                if (columns.Length >= 8)
                {
                    OrderDetail detail = _productDetails[startRow + i];
                    detail.MaDonHang = columns[0].Trim();
                    detail.TenSanPham = columns[1].Trim();
                    detail.SKU = columns[2].Trim();

                    string soLuongStr = columns[3].Replace(",", "").Replace(".", "").Trim();
                    detail.SoLuong = int.TryParse(soLuongStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out int sl) && sl > 0 ? (int?)sl : null;

                    string donViRaw = columns[4].Trim().ToLower();
                    detail.DonViTinh = validUnits.ContainsKey(donViRaw) ? validUnits[donViRaw] : columns[4].Trim();

                    string donGiaStr = columns[5].Replace(",", "").Replace(".", "").Trim();
                    detail.DonGia = decimal.TryParse(donGiaStr, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal dg) && dg >= 0 ? (decimal?)dg : null;

                    detail.KichThuoc = columns[7].Trim();

                    // Tính lại Thành Tiền
                    detail.ThanhTien = (detail.SoLuong ?? 0) * (detail.DonGia ?? 0);
                }
            }
        }

        // Method mới: Xử lý click nút xóa row
        private void DeleteRow_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is OrderDetail detailToDelete)
            {
                _productDetails.Remove(detailToDelete);
                RenumberSTT();  // Đánh số lại STT
                UpdateSummary();
            }
        }

        // Method hỗ trợ: Đánh số lại STT sau khi xóa hoặc thêm
        private void RenumberSTT()
        {
            for (int i = 0; i < _productDetails.Count; i++)
            {
                _productDetails[i].STT = i + 1;
            }
        }

        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}