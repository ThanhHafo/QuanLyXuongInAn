using OfficeOpenXml;
using OfficeOpenXml.Style;
using QuanLyXuongInAn.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Configuration;
using System.Data.SqlClient;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace QuanLyXuongInAn.Views.Dialogs
{
    public partial class AddOrderDialog : Window
    {
        private string connectionString = ConfigurationManager.ConnectionStrings["DB"].ConnectionString;
        private List<Customer> customers;
        private ObservableCollection<OrderDetail> _productDetails;
        public Order CreatedOrder { get; private set; }
        private int mauHienTai = 1;
        private bool _isLoaded = false;

        private Dictionary<string, decimal> _priceDict = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);

        public AddOrderDialog(List<Customer> customers)
        {
            InitializeComponent();

            this.customers = customers;
            cbKhachHang.ItemsSource = this.customers;
            cbKhachHang.DisplayMemberPath = "Ten";
            cbKhachHang.SelectedValuePath = "Id";

            _productDetails = new ObservableCollection<OrderDetail>();

            dgProductDetails.PreviewKeyDown += DgProductDetails_PreviewKeyDown;
            dgProductDetails.CellEditEnding += DgProductDetails_CellEditEnding;

            txtThue.Text = "8";
            dpNgayDatHang.SelectedDate = DateTime.Today;

            this.Loaded += AddOrderDialog_Loaded;
        }

        private void AddOrderDialog_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                if (dgProductDetails == null)
                {
                    MessageBox.Show("dgProductDetails chưa được tạo! Kiểm tra lại XAML x:Name.");
                    return;
                }

                dgProductDetails.PreviewKeyDown += DgProductDetails_PreviewKeyDown;
                dgProductDetails.CellEditEnding += DgProductDetails_CellEditEnding;

                SetupColumns(mauHienTai);
                LoadEmptyRows();

                _isLoaded = true; // <-- QUAN TRỌNG
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khi load form: " + ex.Message);
            }
        }

        private void CbMau_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isLoaded || cbMau.SelectedIndex == -1) return;

            mauHienTai = cbMau.SelectedIndex + 1;
            SetupColumns(mauHienTai);
            BtnClear_Click(null, null);

            if (mauHienTai == 2)
            {
                LoadLatestPriceListAndApply();
            }
        }

        private void CbKhachHang_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (mauHienTai == 2)
            {
                LoadLatestPriceListAndApply();
            }
        }

        private void LoadLatestPriceListAndApply()
        {
            _priceDict.Clear();

            if (!(cbKhachHang.SelectedValue is int khId)) return;

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                SqlCommand cmdQuote = new SqlCommand(@"
                                            SELECT TOP 1 Id
                                            FROM BaoGia
                                            WHERE IdKhachHang = @KhId
                                            ORDER BY NgayTao DESC, Id DESC", conn);

                cmdQuote.Parameters.AddWithValue("@KhId", khId);
                object quoteIdObj = cmdQuote.ExecuteScalar();

                if (quoteIdObj == null)
                {
                    MessageBox.Show("Khách hàng này không có bảng báo giá nào.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                    // Xóa giá cũ (nếu có)
                    foreach (var detail in _productDetails)
                    {
                        detail.DonGia = 0;
                        detail.ThanhTien = 0;
                    }
                    dgProductDetails.Items.Refresh();
                    UpdateSummary();
                    return;
                }

                int quoteId = (int)quoteIdObj;

                SqlCommand cmdPrices = new SqlCommand(
                    "SELECT Item, GiaMoi FROM ChiTietBaoGia WHERE IdBaoGia = @QuoteId AND GiaMoi IS NOT NULL", conn);
                cmdPrices.Parameters.AddWithValue("@QuoteId", quoteId);

                SqlDataReader reader = cmdPrices.ExecuteReader();
                while (reader.Read())
                {
                    string item = reader.GetString(0).Trim();
                    decimal gia = reader.GetDecimal(1);
                    if (!string.IsNullOrEmpty(item))
                    {
                        _priceDict[item] = gia;
                    }
                }
            }

            ApplyPricesToAllRows();
        }

        private void ApplyPriceToRow(OrderDetail detail)
        {
            if (detail == null) return;

            string inputTenSP = detail.TenSanPham?.Trim();

            if (string.IsNullOrWhiteSpace(inputTenSP))
            {
                detail.DonGia = 0;
                detail.ThanhTien = 0;
                return;
            }

            // check tên sản phẩm gốc trước
            if (_priceDict.TryGetValue(inputTenSP, out decimal gia))
            {
                detail.DonGia = gia;
            }
            else
            {
                // fallback: cắt sau dấu "-" cuối cùng
                string fallback = RemoveSuffixAfterLastDash(inputTenSP);

                if (!string.IsNullOrWhiteSpace(fallback) && _priceDict.TryGetValue(fallback, out decimal gia2))
                {
                    detail.DonGia = gia2;
                }
                else
                {
                    detail.DonGia = 0;
                }
            }

            detail.ThanhTien = (detail.SoLuong ?? 0) * (detail.DonGia ?? 0);
        }


        // Áp dụng giá cho tất cả các dòng
        private void ApplyPricesToAllRows()
        {
            foreach (var detail in _productDetails)
            {
                ApplyPriceToRow(detail);
            }

            dgProductDetails.Items.Refresh();
            UpdateSummary();
        }

        private void SetupColumns(int mau)
        {
            if (dgProductDetails == null) return;

            dgProductDetails.Columns.Clear();

            // ==========================
            // STT (dùng chung cả 2 mẫu)
            // ==========================
            var sttCol = new DataGridTextColumn
            {
                Header = "STT",
                Binding = new Binding("STT"),
                Width = 60,
                IsReadOnly = true
            };

            sttCol.ElementStyle = new Style(typeof(TextBlock))
            {
                Setters =
        {
            new Setter(TextBlock.HorizontalAlignmentProperty, HorizontalAlignment.Center),
            new Setter(TextBlock.FontWeightProperty, FontWeights.SemiBold),
            new Setter(TextBlock.ForegroundProperty, FindResource("DarkGrayBrush"))
        }
            };

            dgProductDetails.Columns.Add(sttCol);

            // ==========================
            // MẪU 1
            // ==========================
            if (mau == 1)
            {
                // MÃ ĐƠN HÀNG
                var maCol = new DataGridTextColumn
                {
                    Header = "MÃ ĐƠN HÀNG",
                    Binding = new Binding("MaDonHang"),
                    Width = 150
                };
                maCol.EditingElementStyle = new Style(typeof(TextBox))
                {
                    Setters =
            {
                new Setter(TextBox.PaddingProperty, new Thickness(8,4,0,0)),
                new Setter(TextBox.BorderThicknessProperty, new Thickness(0))
            }
                };
                dgProductDetails.Columns.Add(maCol);

                // TÊN SẢN PHẨM
                var tenCol = new DataGridTextColumn
                {
                    Header = "TÊN SẢN PHẨM",
                    Binding = new Binding("TenSanPham"),
                    Width = new DataGridLength(1, DataGridLengthUnitType.Star),
                    MinWidth = 200
                };
                tenCol.EditingElementStyle = new Style(typeof(TextBox))
                {
                    Setters =
            {
                new Setter(TextBox.PaddingProperty, new Thickness(8,4,0,0)),
                new Setter(TextBox.BorderThicknessProperty, new Thickness(0))
            }
                };
                dgProductDetails.Columns.Add(tenCol);

                // SKU
                var skuCol = new DataGridTextColumn
                {
                    Header = "SKU",
                    Binding = new Binding("SKU"),
                    Width = 120
                };
                skuCol.EditingElementStyle = new Style(typeof(TextBox))
                {
                    Setters =
            {
                new Setter(TextBox.PaddingProperty, new Thickness(8,4,0,0)),
                new Setter(TextBox.BorderThicknessProperty, new Thickness(0))
            }
                };
                dgProductDetails.Columns.Add(skuCol);

                // SỐ LƯỢNG
                var slCol = new DataGridTextColumn
                {
                    Header = "SỐ LƯỢNG",
                    Binding = new Binding("SoLuong"),
                    Width = 120
                };
                slCol.ElementStyle = new Style(typeof(TextBlock))
                {
                    Setters =
            {
                new Setter(TextBlock.HorizontalAlignmentProperty, HorizontalAlignment.Right),
                new Setter(TextBlock.FontWeightProperty, FontWeights.SemiBold),
                new Setter(TextBlock.ForegroundProperty, FindResource("PrimaryBlueBrush"))
            }
                };
                slCol.EditingElementStyle = new Style(typeof(TextBox))
                {
                    Setters =
            {
                new Setter(TextBox.PaddingProperty, new Thickness(8,4,0,0)),
                new Setter(TextBox.BorderThicknessProperty, new Thickness(0)),
                new Setter(TextBox.TextAlignmentProperty, TextAlignment.Right)
            }
                };
                dgProductDetails.Columns.Add(slCol);

                // ĐV
                var dvCol = new DataGridComboBoxColumn
                {
                    Header = "ĐV",
                    SelectedItemBinding = new Binding("DonViTinh"),
                    Width = 80,
                    ItemsSource = new string[] { "Cái", "Bộ", "Kg", "G" }
                };
                dgProductDetails.Columns.Add(dvCol);

                // ĐƠN GIÁ
                var dgCol = new DataGridTextColumn
                {
                    Header = "ĐƠN GIÁ",
                    Binding = new Binding("DonGia") { StringFormat = "{0:N0}" },
                    Width = 120
                };
                dgCol.ElementStyle = new Style(typeof(TextBlock))
                {
                    Setters =
            {
                new Setter(TextBlock.HorizontalAlignmentProperty, HorizontalAlignment.Right),
                new Setter(TextBlock.FontWeightProperty, FontWeights.Medium),
                new Setter(TextBlock.ForegroundProperty, FindResource("GreenBrush"))
            }
                };
                dgCol.EditingElementStyle = new Style(typeof(TextBox))
                {
                    Setters =
            {
                new Setter(TextBox.PaddingProperty, new Thickness(8,4,0,0)),
                new Setter(TextBox.BorderThicknessProperty, new Thickness(0)),
                new Setter(TextBox.TextAlignmentProperty, TextAlignment.Right)
            }
                };
                dgProductDetails.Columns.Add(dgCol);

                // THÀNH TIỀN
                var ttCol = new DataGridTextColumn
                {
                    Header = "THÀNH TIỀN",
                    Binding = new Binding("ThanhTien") { StringFormat = "{0:N0}" },
                    Width = 140,
                    IsReadOnly = true
                };
                ttCol.ElementStyle = new Style(typeof(TextBlock))
                {
                    Setters =
            {
                new Setter(TextBlock.HorizontalAlignmentProperty, HorizontalAlignment.Right),
                new Setter(TextBlock.FontWeightProperty, FontWeights.Bold),
                new Setter(TextBlock.ForegroundProperty, FindResource("OrangeBrush"))
            }
                };
                dgProductDetails.Columns.Add(ttCol);

                // KÍCH THƯỚC
                var ktCol = new DataGridTextColumn
                {
                    Header = "KÍCH THƯỚC",
                    Binding = new Binding("KichThuoc"),
                    Width = 120
                };
                ktCol.EditingElementStyle = new Style(typeof(TextBox))
                {
                    Setters =
            {
                new Setter(TextBox.PaddingProperty, new Thickness(8,4,0,0)),
                new Setter(TextBox.BorderThicknessProperty, new Thickness(0))
            }
                };
                dgProductDetails.Columns.Add(ktCol);

                return;
            }

            // ==========================
            // MẪU 2 (đúng thứ tự bạn cần)
            // ==========================
            if (mau == 2)
            {
                // TÊN SẢN PHẨM
                var tenCol = new DataGridTextColumn
                {
                    Header = "TÊN SẢN PHẨM",
                    Binding = new Binding("TenSanPham"),
                    Width = new DataGridLength(1, DataGridLengthUnitType.Star),
                    MinWidth = 250
                };
                tenCol.EditingElementStyle = new Style(typeof(TextBox))
                {
                    Setters =
            {
                new Setter(TextBox.PaddingProperty, new Thickness(8,4,0,0)),
                new Setter(TextBox.BorderThicknessProperty, new Thickness(0))
            }
                };
                dgProductDetails.Columns.Add(tenCol);

                // MÃ ĐƠN HÀNG
                var maCol = new DataGridTextColumn
                {
                    Header = "MÃ ĐƠN HÀNG",
                    Binding = new Binding("MaDonHang"),
                    Width = 180
                };
                maCol.EditingElementStyle = new Style(typeof(TextBox))
                {
                    Setters =
            {
                new Setter(TextBox.PaddingProperty, new Thickness(8,4,0,0)),
                new Setter(TextBox.BorderThicknessProperty, new Thickness(0))
            }
                };
                dgProductDetails.Columns.Add(maCol);

                // SỐ LƯỢNG
                var slCol = new DataGridTextColumn
                {
                    Header = "SỐ LƯỢNG",
                    Binding = new Binding("SoLuong"),
                    Width = 120
                };
                slCol.ElementStyle = new Style(typeof(TextBlock))
                {
                    Setters =
            {
                new Setter(TextBlock.HorizontalAlignmentProperty, HorizontalAlignment.Right),
                new Setter(TextBlock.FontWeightProperty, FontWeights.SemiBold),
                new Setter(TextBlock.ForegroundProperty, FindResource("PrimaryBlueBrush"))
            }
                };
                slCol.EditingElementStyle = new Style(typeof(TextBox))
                {
                    Setters =
            {
                new Setter(TextBox.PaddingProperty, new Thickness(8,4,0,0)),
                new Setter(TextBox.BorderThicknessProperty, new Thickness(0)),
                new Setter(TextBox.TextAlignmentProperty, TextAlignment.Right)
            }
                };
                dgProductDetails.Columns.Add(slCol);

                return;
            }
        }



        private void DgProductDetails_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            if (e.EditAction != DataGridEditAction.Commit) return;

            var detail = e.Row.Item as OrderDetail;
            if (detail == null) return;

            string columnName = e.Column.Header?.ToString() ?? "";

            if (mauHienTai == 1)
            {
                if (columnName == "SỐ LƯỢNG" || columnName == "ĐƠN GIÁ")
                {
                    detail.ThanhTien = (detail.SoLuong ?? 0) * (detail.DonGia ?? 0);
                    UpdateSummary();
                }
            }
            else if (mauHienTai == 2)
            {
                if (columnName == "TÊN SẢN PHẨM" || columnName == "SỐ LƯỢNG")
                {
                    ApplyPriceToRow(detail);
                    UpdateSummary();
                }
            }
            
        }

        private void BtnExcelSample_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                using (var package = new ExcelPackage())
                {
                    var ws = package.Workbook.Worksheets.Add("MauNhapDonHang");
                    ws.PrinterSettings.Scale = 70;
                    ws.PrinterSettings.Orientation = eOrientation.Portrait;
                    ws.PrinterSettings.PaperSize = ePaperSize.A4;
                    ws.Cells.Style.Font.Name = "Times New Roman";
                    int row = 1;

                    // Header chung (giữ nguyên)
                    ws.Cells[row, 1, row, (mauHienTai == 1 ? 9 : 7)].Merge = true;
                    var cell = ws.Cells[row, 1];
                    cell.RichText.Clear();
                    var rt = cell.RichText;
                    var title = rt.Add("CÔNG TY TNHH IN ẤN PHƯỚC THỊNH\r\n");
                    title.Bold = true;
                    title.Size = 16;

                    var address = rt.Add("Số 19/1A, Hoà Long, Phường Lái Thiêu, Thành phố Hồ Chí Minh\r\n");
                    address.Size = 16;

                    var phone = rt.Add("Tel: 0792274368 MR SANG");
                    phone.Italic = true;
                    phone.Size = 16;

                    cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    cell.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                    cell.Style.WrapText = true;
                    ws.Row(row).Height = 80;

                    // Chèn logo (giả sử Properties.Resources.logo tồn tại)
                    var image = Properties.Resources.logo;
                    var picture = ws.Drawings.AddPicture("Logo", image);
                    picture.SetPosition(0, 0, 0, 0);
                    picture.SetSize(100, 80);
                    row++;

                    ws.Cells[row, 1, row, (mauHienTai == 1 ? 9 : 7)].Merge = true;
                    ws.Cells[row, 1].Value = "MẪU NHẬP ĐƠN HÀNG";
                    ws.Cells[row, 1].Style.Font.Bold = true;
                    ws.Cells[row, 1].Style.Font.Size = 14;
                    ws.Cells[row, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    row++;

                    ws.Cells[row, 1, row, (mauHienTai == 1 ? 9 : 7)].Merge = true;
                    ws.Cells[row, 1].Value = $"Ngày {DateTime.Now:dd} Tháng {DateTime.Now:MM} Năm {DateTime.Now:yyyy}";
                    ws.Cells[row, 1].Style.Font.Size = 13;
                    ws.Cells[row, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    row++;

                    ws.Cells[row, 1, row, (mauHienTai == 1 ? 9 : 7)].Merge = true;
                    ws.Cells[row, 1].Value = "Người nhận hàng: ________________________";
                    ws.Cells[row, 1].Style.Font.Bold = true;
                    ws.Cells[row, 1].Style.Font.Size = 13;
                    ws.Cells[row, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    row++;

                    row++; // Dòng trống

                    if (mauHienTai == 1)
                    {
                        // Width cho mẫu 1
                        ws.Column(1).Width = 5;   // STT
                        ws.Column(2).Width = 20;  // MÃ ĐƠN HÀNG
                        ws.Column(3).Width = 30;  // TÊN SẢN PHẨM
                        ws.Column(4).Width = 18;  // SKU
                        ws.Column(5).Width = 12;  // SỐ LƯỢNG
                        ws.Column(6).Width = 15;  // ĐƠN VỊ TÍNH
                        ws.Column(7).Width = 18;  // ĐƠN GIÁ
                        ws.Column(8).Width = 20;  // THÀNH TIỀN
                        ws.Column(9).Width = 18;  // KÍCH THƯỚC

                        // Header
                        string[] headers = { "STT", "MÃ ĐƠN HÀNG", "TÊN SẢN PHẨM", "SKU", "SỐ LƯỢNG", "ĐƠN VỊ TÍNH", "ĐƠN GIÁ", "THÀNH TIỀN", "KÍCH THƯỚC" };
                        for (int i = 0; i < headers.Length; i++)
                        {
                            ws.Cells[row, i + 1].Value = headers[i];
                            ws.Cells[row, i + 1].Style.Font.Bold = true;
                            ws.Cells[row, i + 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                            ws.Cells[row, i + 1].Style.Border.BorderAround(ExcelBorderStyle.Thin);
                        }
                        row++;

                        // 40 dòng trống
                        for (int i = 1; i <= 40; i++)
                        {
                            ws.Cells[row, 1].Value = i;
                            ws.Cells[row, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                            ws.Cells[row, 2].Value = "";
                            ws.Cells[row, 3].Value = "";
                            ws.Cells[row, 4].Value = "";
                            ws.Cells[row, 5].Value = "";
                            ws.Cells[row, 5].Style.Numberformat.Format = "0";

                            ws.Cells[row, 6].Value = "";

                            ws.Cells[row, 7].Value = "";
                            ws.Cells[row, 7].Style.Numberformat.Format = "#,##0";

                            ws.Cells[row, 8].Formula = $"E{row}*G{row}";
                            ws.Cells[row, 8].Style.Numberformat.Format = "#,##0";

                            ws.Cells[row, 9].Value = "";

                            // Border
                            ws.Cells[row, 1, row, 9].Style.Border.BorderAround(ExcelBorderStyle.Thin);
                            row++;
                        }
                    }
                    else if (mauHienTai == 2)
                    {
                        // Width cho mẫu 2 (đúng theo DataGrid)
                        ws.Column(1).Width = 5;    // STT
                        ws.Column(2).Width = 35;   // TÊN SẢN PHẨM
                        ws.Column(3).Width = 25;   // MÃ ĐƠN HÀNG
                        ws.Column(4).Width = 12;   // SỐ LƯỢNG


                        string[] headers = { "STT", "TÊN SẢN PHẨM", "MÃ ĐƠN HÀNG", "SỐ LƯỢNG" };

                        for (int i = 0; i < headers.Length; i++)
                        {
                            ws.Cells[row, i + 1].Value = headers[i];
                            ws.Cells[row, i + 1].Style.Font.Bold = true;
                            ws.Cells[row, i + 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                            ws.Cells[row, i + 1].Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                            ws.Cells[row, i + 1].Style.Border.BorderAround(ExcelBorderStyle.Thin);
                        }

                        ws.Row(row).Height = 22;
                        row++;

                        // 40 dòng trống
                        for (int i = 1; i <= 40; i++)
                        {
                            ws.Cells[row, 1].Value = i;
                            ws.Cells[row, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                            ws.Cells[row, 2].Value = ""; // TenSanPham
                            ws.Cells[row, 3].Value = ""; // MaDonHang
                            ws.Cells[row, 4].Value = ""; // SoLuong
                            ws.Cells[row, 4].Style.Numberformat.Format = "0";

                            ws.Cells[row, 1, row, 4].Style.Border.Top.Style = ExcelBorderStyle.Thin;
                            ws.Cells[row, 1, row, 4].Style.Border.Left.Style = ExcelBorderStyle.Thin;
                            ws.Cells[row, 1, row, 4].Style.Border.Right.Style = ExcelBorderStyle.Thin;
                            ws.Cells[row, 1, row, 4].Style.Border.Bottom.Style = ExcelBorderStyle.Thin;

                            row++;
                        }
                    }


                    // Lưu file
                    string filePath = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                        $"MauNhapDonHang_Mau{mauHienTai}_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx"
                    );
                    package.SaveAs(new FileInfo(filePath));

                    MessageBox.Show($"Tải mẫu Excel thành công: {filePath}", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải mẫu Excel: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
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
            if (!ValidateOrderInput(out List<int> correctedRows)) return;

            // CHECK BẢNG GIÁ RIÊNG CHO MẪU 2
            if (mauHienTai == 2)
            {
                if (!ValidatePriceListForMau2())
                    return;
            }


            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                SqlTransaction transaction = conn.BeginTransaction();

                try
                {
                    // Thêm đơn hàng
                    SqlCommand cmd = new SqlCommand(
                        @"INSERT INTO DonHang (IdKhachHang, TinhTrang, NgayDatHang, NgayGiaoHang, GhiChu) 
                          VALUES (@IdKhachHang, @TinhTrang, @NgayDatHang, @NgayGiaoHang, @GhiChu);
                          SELECT SCOPE_IDENTITY();", conn, transaction);

                    cmd.Parameters.AddWithValue("@IdKhachHang", cbKhachHang.SelectedValue);
                    cmd.Parameters.AddWithValue("@NgayDatHang", dpNgayDatHang.SelectedDate.Value);
                    cmd.Parameters.AddWithValue("@NgayGiaoHang", (object)dpNgayGiaoHang.SelectedDate ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@GhiChu", string.IsNullOrWhiteSpace(txtGhiChu.Text) ? (object)DBNull.Value : txtGhiChu.Text);
                    cmd.Parameters.AddWithValue("@TinhTrang", "Đang xử lý");

                    int newOrderId = Convert.ToInt32(cmd.ExecuteScalar());

                    // Thêm chi tiết
                    foreach (var detail in _productDetails.Where(d => !string.IsNullOrWhiteSpace(d.TenSanPham) && d.SoLuong.HasValue && d.SoLuong > 0))
                    {
                        SqlCommand detailCmd = new SqlCommand(
                            @"INSERT INTO ChiTietDonHang (IdDonHang, MaDonHang, TenSanPham, SKU, SoLuong, DonViTinh, DonGia, KichThuoc, GhiChu)
                              VALUES (@IdDonHang, @MaDonHang, @TenSanPham, @SKU, @SoLuong, @DonViTinh, @DonGia, @KichThuoc, @GhiChu)",
                            conn, transaction);

                        if (mauHienTai == 2)
                        {
                            detail.SKU = "0";
                            detail.DonViTinh = "CÁI";
                            detail.KichThuoc = "0";
                        }


                        detailCmd.Parameters.AddWithValue("@IdDonHang", newOrderId);
                        detailCmd.Parameters.AddWithValue("@MaDonHang", detail.MaDonHang ?? (object)DBNull.Value);
                        detailCmd.Parameters.AddWithValue("@TenSanPham", detail.TenSanPham);
                        detailCmd.Parameters.AddWithValue("@SKU", string.IsNullOrWhiteSpace(detail.SKU) ? "0" : detail.SKU);
                        detailCmd.Parameters.AddWithValue("@SoLuong", detail.SoLuong ?? 0);
                        detailCmd.Parameters.AddWithValue("@DonViTinh", string.IsNullOrWhiteSpace(detail.DonViTinh) ? "CÁI" : detail.DonViTinh);
                        detailCmd.Parameters.AddWithValue("@DonGia", detail.DonGia ?? 0);
                        detailCmd.Parameters.AddWithValue("@KichThuoc", string.IsNullOrWhiteSpace(detail.KichThuoc) ? "0" : detail.KichThuoc);
                        detailCmd.Parameters.AddWithValue("@GhiChu", detail.GhiChu ?? (object)DBNull.Value);

                        detailCmd.ExecuteNonQuery();
                    }

                    // Cập nhật tổng
                    decimal thuePercent = 0;
                    if (!string.IsNullOrWhiteSpace(txtThue.Text) && !decimal.TryParse(txtThue.Text, out thuePercent))
                    {
                        MessageBox.Show("Thuế phải là số!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    SqlCommand updateCmd = new SqlCommand(
                        @"UPDATE DonHang
                          SET TongSoLuong = (SELECT SUM(SoLuong) FROM ChiTietDonHang WHERE IdDonHang = @IdDonHang),
                              ThanhTien = (SELECT SUM(SoLuong * DonGia) FROM ChiTietDonHang WHERE IdDonHang = @IdDonHang),
                              Thue = @Thue
                          WHERE Id = @IdDonHang", conn, transaction);

                    updateCmd.Parameters.AddWithValue("@IdDonHang", newOrderId);
                    updateCmd.Parameters.AddWithValue("@Thue", thuePercent);
                    updateCmd.ExecuteNonQuery();

                    transaction.Commit();

                    // Thông báo
                    if (correctedRows.Any())
                    {
                        string message = $"Thành tiền sai ở các dòng: {string.Join(", ", correctedRows)}. Đã sửa thành giá trị đúng: Số lượng * Đơn giá.\nLưu đơn hàng thành công!";
                        MessageBox.Show(message, "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        MessageBox.Show("Lưu đơn hàng thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                    }

                    CreatedOrder = new Order
                    {
                        Id = newOrderId,
                        IdKhachHang = (int)cbKhachHang.SelectedValue,
                        TongSoLuong = _productDetails.Sum(d => d.SoLuong ?? 0),
                        ThanhTien = _productDetails.Sum(d => (d.SoLuong ?? 0) * (d.DonGia ?? 0)),
                        Thue = (int)thuePercent,
                        ThanhTienSauThue = _productDetails.Sum(d => (d.SoLuong ?? 0) * (d.DonGia ?? 0)) * (1 + thuePercent / 100m),
                        TinhTrang = "Đang xử lý",
                        NgayDatHang = dpNgayDatHang.SelectedDate.Value,
                        NgayGiaoHang = dpNgayGiaoHang.SelectedDate.Value,
                        GhiChu = string.IsNullOrWhiteSpace(txtGhiChu.Text) ? null : txtGhiChu.Text,
                        KhachHang = customers.FirstOrDefault(c => c.Id == (int)cbKhachHang.SelectedValue)
                    };
                    DialogResult = true;
                    Close();
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    MessageBox.Show($"Lỗi khi lưu đơn hàng: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void LoadEmptyRows()
        {
            _productDetails.Clear();
            for (int i = 1; i <= 500; i++)
            {
                _productDetails.Add(new OrderDetail { STT = i });
            }
            dgProductDetails.ItemsSource = _productDetails;
            UpdateSummary();
        }

        private void txtThue_TextChanged(object sender, TextChangedEventArgs e)
        {
            UpdateSummary();
        }

        private void UpdateSummary()
        {
            int totalItems = _productDetails.Count(d => d.SoLuong.HasValue && d.SoLuong > 0);
            decimal totalAmount = _productDetails.Sum(d => d.ThanhTien ?? 0);
            decimal taxPercent = 0;

            int totalAllItems = _productDetails.Sum(d => d.SoLuong ?? 0);
            int totalSKU = _productDetails.Count(d => !string.IsNullOrEmpty(d.SKU));

            if (!string.IsNullOrWhiteSpace(txtThue.Text))
            {
                decimal.TryParse(txtThue.Text, out taxPercent);
            }
            decimal totalFinal = totalAmount + (totalAmount * taxPercent / 100m);
            decimal totalVAT = totalAmount * taxPercent / 100m;

            txtTotalItems.Text = totalItems.ToString();
            txtTotalAllItems.Text = totalAllItems.ToString();
            txtTotalSKU.Text = totalSKU.ToString();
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
        }

        private void PasteFromClipboard()
        {
            try
            {
                string clipboardText = Clipboard.GetText();
                if (string.IsNullOrEmpty(clipboardText)) return;

                if (!clipboardText.Contains("\r") && !clipboardText.Contains("\n"))
                {
                    PasteToSingleCell(clipboardText);
                }
                else
                {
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

            string columnName = dgProductDetails.CurrentCell.Column?.SortMemberPath ?? dgProductDetails.CurrentCell.Column.Header?.ToString();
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
                case "GhiChu":
                    detail.GhiChu = input;
                    break;
                case "SoLuong":
                    input = input.Replace(",", "").Replace(".", "");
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
                    var validUnits = new Dictionary<string, string> { { "cái", "Cái" }, { "bộ", "Bộ" }, { "kg", "Kg" }, { "g", "G" } };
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
                    // Ignore
                    break;
                default:
                    return;
            }

            if (mauHienTai == 2)
            {
                // Mẫu 2 chỉ cho phép dán 3 cột
                if (columnName == "SKU" || columnName == "DonViTinh" || columnName == "KichThuoc" || columnName == "DonGia")
                    return;
            }


            if (columnName == "SoLuong" || columnName == "DonGia")
            {
                detail.ThanhTien = (detail.SoLuong ?? 0) * (detail.DonGia ?? 0);
            }
        }

        private void PasteToMultipleRows(string clipboardText)
        {
            string[] rows = clipboardText.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

            int lastRowWithData = _productDetails.TakeWhile(d =>
                !string.IsNullOrWhiteSpace(d.TenSanPham) ||
                (d.SoLuong.HasValue && d.SoLuong > 0) ||
                !string.IsNullOrWhiteSpace(d.MaDonHang)
            ).Count();

            int startRow = dgProductDetails.SelectedIndex >= 0 ? dgProductDetails.SelectedIndex : lastRowWithData;

            var validUnits = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "cái", "Cái" },
                { "bộ", "Bộ" },
                { "kg", "Kg" },
                { "g", "G" }
            };

            for (int i = 0; i < rows.Length && (startRow + i) < _productDetails.Count; i++)
            {
                string[] columns = rows[i].Split('\t');
                OrderDetail detail = _productDetails[startRow + i];

                if (mauHienTai == 1)
                {
                    // Mẫu 1: Parse đúng thứ tự 8 cột (MÃ ĐƠN HÀNG, TÊN SẢN PHẨM, SKU, SỐ LƯỢNG, ĐV, ĐƠN GIÁ, THÀNH TIỀN (bỏ qua), KÍCH THƯỚC)
                    if (columns.Length >= 1) detail.MaDonHang = columns[0].Trim();
                    if (columns.Length >= 2) detail.TenSanPham = columns[1].Trim();
                    if (columns.Length >= 3) detail.SKU = columns[2].Trim();
                    if (columns.Length >= 4)
                    {
                        string slStr = columns[3].Replace(",", "").Replace(".", "").Trim();
                        detail.SoLuong = int.TryParse(slStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out int sl) && sl > 0 ? (int?)sl : null;
                    }
                    if (columns.Length >= 5)
                    {
                        string dvRaw = columns[4].Trim();
                        detail.DonViTinh = validUnits.ContainsKey(dvRaw.ToLower()) ? validUnits[dvRaw.ToLower()] : dvRaw;
                    }
                    if (columns.Length >= 6)
                    {
                        string dgStr = columns[5].Replace(",", "").Replace(".", "").Trim();
                        detail.DonGia = decimal.TryParse(dgStr, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal dg) && dg >= 0 ? (decimal?)dg : null;
                    }
                    // Bỏ qua cột 7 (Thành tiền) nếu có
                    if (columns.Length >= 8) detail.KichThuoc = columns[7].Trim();

                    // Tính ThanhTien thủ công cho Mẫu 1
                    detail.ThanhTien = (detail.SoLuong ?? 0) * (detail.DonGia ?? 0);
                }
                else if (mauHienTai == 2)
                {
                    // mẫu 2 chỉ parse 3 cột:
                    // 1 = TenSanPham
                    // 2 = MaDonHang
                    // 3 = SoLuong

                    detail.TenSanPham = (columns.Length >= 1) ? columns[0].Trim() : null;
                    detail.MaDonHang = (columns.Length >= 2) ? columns[1].Trim() : null;

                    if (columns.Length >= 3)
                    {
                        string slStr = columns[2].Replace(",", "").Replace(".", "").Trim();
                        detail.SoLuong = int.TryParse(slStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out int sl) && sl > 0 ? (int?)sl : null;
                    }
                    else
                    {
                        detail.SoLuong = null;
                    }

                    // set mặc định các cột ẩn
                    detail.SKU = "0";
                    detail.DonViTinh = "CÁI";
                    detail.KichThuoc = "0";

                    // giá sẽ tự load theo TenSanPham
                    detail.DonGia = 0;
                    detail.ThanhTien = 0;
                }

            }

            // Sau khi paste xong:
            if (mauHienTai == 2)
            {
                LoadLatestPriceListAndApply(); // Load bảng giá mới nhất và áp dụng giá tự động dựa trên MaDonHang match Item
            }
            else
            {
                UpdateSummary(); // Mẫu 1 chỉ cần update summary
            }

            dgProductDetails.Items.Refresh();
        }

        private bool ValidateOrderInput(out List<int> correctedRows)
        {
            correctedRows = new List<int>();

            // Validate chung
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
            if (string.IsNullOrWhiteSpace(txtThue.Text) || !decimal.TryParse(txtThue.Text, out decimal tax) || tax < 0)
            {
                MessageBox.Show("Thuế phải là số không âm.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            if (dpNgayDatHang.SelectedDate > DateTime.Now.Date)
            {
                MessageBox.Show("Ngày đặt hàng không được lớn hơn ngày hiện tại.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
            if (dpNgayGiaoHang.SelectedDate < dpNgayDatHang.SelectedDate)
            {
                MessageBox.Show("Ngày giao hàng không được nhỏ hơn ngày đặt hàng.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            // Validate chi tiết
            foreach (var detail in _productDetails)
            {
                bool hasData =
                    !string.IsNullOrWhiteSpace(detail.MaDonHang) ||
                    !string.IsNullOrWhiteSpace(detail.TenSanPham) ||
                    !string.IsNullOrWhiteSpace(detail.SKU) ||
                    (detail.SoLuong.HasValue && detail.SoLuong > 0);

                if (!hasData) continue;

                if (string.IsNullOrWhiteSpace(detail.TenSanPham))
                {
                    MessageBox.Show($"Dòng {detail.STT}: Tên sản phẩm không được để trống.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }

                if (!detail.SoLuong.HasValue || detail.SoLuong <= 0)
                {
                    MessageBox.Show($"Dòng {detail.STT}: Số lượng phải lớn hơn 0.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }

                if (mauHienTai == 1 && string.IsNullOrWhiteSpace(detail.DonViTinh))
                {
                    MessageBox.Show($"Dòng {detail.STT}: Đơn vị tính không được để trống cho Mẫu 1.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }

                // Nếu là mẫu 2 mà không có mã đơn hàng thì báo luôn
                if (mauHienTai == 2 && string.IsNullOrWhiteSpace(detail.MaDonHang))
                {
                    MessageBox.Show($"Dòng {detail.STT}: Mã đơn hàng không được để trống cho Mẫu 2.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }

                decimal expected = (detail.SoLuong ?? 0) * (detail.DonGia ?? 0);

                if (detail.ThanhTien != expected)
                {
                    correctedRows.Add(detail.STT);
                    detail.ThanhTien = expected;
                }
            }

            if (!_productDetails.Any(d => !string.IsNullOrWhiteSpace(d.TenSanPham) && d.SoLuong > 0))
            {
                MessageBox.Show("Đơn hàng phải có ít nhất 1 sản phẩm hợp lệ.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            if (correctedRows.Any())
            {
                dgProductDetails.Items.Refresh();
                UpdateSummary();
            }

            return true;
        }

        private bool ValidatePriceListForMau2()
        {
            if (!(cbKhachHang.SelectedValue is int khId))
            {
                MessageBox.Show("Vui lòng chọn khách hàng trước.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            var usedItems = _productDetails
                .Where(d => d.SoLuong.HasValue && d.SoLuong > 0 && !string.IsNullOrWhiteSpace(d.TenSanPham))
                .Select(d => d.TenSanPham.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();


            if (!usedItems.Any())
                return true;

            Dictionary<string, string> priceMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                SqlCommand getQuoteCmd = new SqlCommand(@"
                        SELECT TOP 1 Id
                        FROM BaoGia
                        WHERE IdKhachHang = @IdKhachHang
                        ORDER BY NgayTao DESC, Id DESC", conn);

                getQuoteCmd.Parameters.AddWithValue("@IdKhachHang", khId);

                object quoteIdObj = getQuoteCmd.ExecuteScalar();
                if (quoteIdObj == null)
                {
                    MessageBox.Show("Khách hàng này chưa có bảng báo giá nào.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }

                int latestQuoteId = Convert.ToInt32(quoteIdObj);

                SqlCommand cmd = new SqlCommand(@"
            SELECT Item, GiaMoi
            FROM ChiTietBaoGia
            WHERE IdBaoGia = @IdBaoGia", conn);

                cmd.Parameters.AddWithValue("@IdBaoGia", latestQuoteId);

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        string item = reader["Item"]?.ToString()?.Trim();
                        string giaStr = reader["GiaMoi"]?.ToString()?.Trim();

                        if (!string.IsNullOrWhiteSpace(item))
                        {
                            priceMap[item] = giaStr;
                        }
                    }
                }
            }

            List<string> notFound = new List<string>();
            List<string> invalidPrice = new List<string>();
            List<string> zeroPrice = new List<string>();

            foreach (var inputItem in usedItems)
            {
                // Check mã gốc, nếu không có thì check fallback (cắt sau dấu "-" cuối cùng)
                string matchedKey = GetBestMatchItemInPriceMap(inputItem, priceMap);

                if (!priceMap.ContainsKey(matchedKey))
                {
                    // Không tồn tại cả 2 kiểu
                    notFound.Add(inputItem);
                    continue;
                }

                string giaStr = priceMap[matchedKey];

                // giá null / rỗng
                if (string.IsNullOrWhiteSpace(giaStr))
                {
                    invalidPrice.Add($"{inputItem} (giá trống)");
                    continue;
                }

                string cleanedGia = giaStr.Replace(",", "").Trim();

                // giá không phải số
                if (!decimal.TryParse(cleanedGia, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal gia))
                {
                    invalidPrice.Add($"{inputItem} (giá không hợp lệ: \"{giaStr}\")");
                    continue;
                }

                // giá <= 0
                if (gia <= 0)
                {
                    zeroPrice.Add($"{inputItem} (giá = {gia})");
                    continue;
                }
            }

            if (notFound.Any() || invalidPrice.Any() || zeroPrice.Any())
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("❌ Không thể lưu đơn hàng (Mẫu 2) vì bảng báo giá lỗi:");

                if (notFound.Any())
                {
                    sb.AppendLine("\n🔻 Mã không tồn tại trong bảng báo giá:");
                    sb.AppendLine(string.Join("\n", notFound));
                }

                if (invalidPrice.Any())
                {
                    sb.AppendLine("\n🔻 Mã có trong bảng báo giá nhưng GIÁ không hợp lệ (chứa văn bản hoặc rỗng):");
                    sb.AppendLine(string.Join("\n", invalidPrice));
                }

                if (zeroPrice.Any())
                {
                    sb.AppendLine("\n🔻 Mã có trong bảng báo giá nhưng GIÁ <= 0:");
                    sb.AppendLine(string.Join("\n", zeroPrice));
                }

                MessageBox.Show(sb.ToString(), "Lỗi bảng giá", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            return true;
        }

        private string RemoveSuffixAfterLastDash(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return string.Empty;

            string text = input.Trim();

            int lastDashIndex = text.LastIndexOf('-');

            if (lastDashIndex == -1)
                return text;

            return text.Substring(0, lastDashIndex).Trim();
        }

        private string GetBestMatchItemInPriceMap(string input, Dictionary<string, string> priceMap)
        {
            if (string.IsNullOrWhiteSpace(input))
                return string.Empty;

            string original = input.Trim();

            // check lần 1: check y nguyên
            if (priceMap.ContainsKey(original))
                return original;

            // check lần 2: xóa phần sau dấu "-" cuối cùng
            string fallback = RemoveSuffixAfterLastDash(original);

            if (!string.IsNullOrWhiteSpace(fallback) && priceMap.ContainsKey(fallback))
                return fallback;

            return original; // trả về original để báo lỗi đúng cái user nhập
        }


    }
}