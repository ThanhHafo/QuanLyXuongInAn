using OfficeOpenXml;
using QuanLyXuongInAn.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Configuration;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;

namespace QuanLyXuongInAn.Views.Dialogs
{
    public partial class AddQuoteDialog : Window
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["DB"].ConnectionString;
        private readonly List<Customer> customers;
        private ObservableCollection<QuoteDetail> details;
        public Quote CreatedQuote { get; private set; }

        public AddQuoteDialog(List<Customer> customers)
        {
            InitializeComponent();
            this.customers = customers;

            cbKhachHang.ItemsSource = customers;
            dpNgayTao.SelectedDate = DateTime.Today;

            details = new ObservableCollection<QuoteDetail>();
            SetupColumns();
            LoadEmptyRows();
            dgDetails.ItemsSource = details;
        }

        private void SetupColumns()
        {
            dgDetails.Columns.Clear();

            dgDetails.Columns.Add(new DataGridTextColumn
            {
                Header = "STT",
                Binding = new Binding("STT"),
                Width = 60,
                IsReadOnly = true
            });

            dgDetails.Columns.Add(new DataGridTextColumn
            {
                Header = "ITEM",
                Binding = new Binding("Item"),
                Width = 160
            });

            dgDetails.Columns.Add(new DataGridTextColumn
            {
                Header = "QUY CÁCH",
                Binding = new Binding("QuyCach"),
                Width = new DataGridLength(1, DataGridLengthUnitType.Star)
            });

            dgDetails.Columns.Add(new DataGridTextColumn
            {
                Header = "GIÁ MỚI",
                Binding = new Binding("GiaMoi") { StringFormat = "{0:N0}" },
                Width = 140
            });

            dgDetails.Columns.Add(new DataGridTextColumn
            {
                Header = "NGÀY CẬP NHẬT",
                Binding = new Binding("NgayCapNhat") { StringFormat = "{0:dd/MM/yyyy}" },
                Width = 120
            });

            dgDetails.Columns.Add(new DataGridTextColumn
            {
                Header = "TRẠNG THÁI",
                Binding = new Binding("TrangThai"),
                Width = 180
            });

            dgDetails.Columns.Add(new DataGridTextColumn
            {
                Header = "ĐÃ NHẬP MISA",
                Binding = new Binding("DaNhapMISA"),
                Width = 120
            });

            dgDetails.Columns.Add(new DataGridTextColumn
            {
                Header = "GHI CHÚ",
                Binding = new Binding("GhiChu"),
                Width = 200
            });
        }


        private void LoadEmptyRows()
        {
            details.Clear();
            for (int i = 1; i <= 500; i++)
            {
                details.Add(new QuoteDetail { STT = i });
            }
        }

        private void BtnClear_Click(object sender, RoutedEventArgs e)
        {
            LoadEmptyRows();
        }

        private void BtnExcelSample_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                using (var package = new ExcelPackage())
                {
                    var ws = package.Workbook.Worksheets.Add("MauBaoGia");
                    int row = 1;

                    ws.Cells[row, 1, row, 8].Merge = true;
                    ws.Cells[row, 1].Value = "MẪU BẢNG BÁO GIÁ";
                    ws.Cells[row, 1].Style.Font.Bold = true;
                    ws.Cells[row, 1].Style.Font.Size = 16;
                    ws.Cells[row, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                    row += 2;

                    string[] headers = { "STT", "ITEM", "QUY CÁCH", "GIÁ MỚI", "NGÀY CẬP NHẬT", "TRẠNG THÁI", "ĐÃ NHẬP MISA", "GHI CHÚ" };
                    for (int i = 0; i < headers.Length; i++)
                    {
                        ws.Cells[row, i + 1].Value = headers[i];
                        ws.Cells[row, i + 1].Style.Font.Bold = true;
                        ws.Cells[row, i + 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                    }
                    row++;

                    for (int i = 1; i <= 100; i++)
                    {
                        ws.Cells[row, 1].Value = i;
                        row++;
                    }

                    ws.Column(1).Width = 8;
                    ws.Column(2).Width = 20;
                    ws.Column(3).Width = 40;
                    ws.Column(4).Width = 20;
                    ws.Column(5).Width = 18;
                    ws.Column(6).Width = 25;
                    ws.Column(7).Width = 18;
                    ws.Column(8).Width = 30;


                    string filePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                        $"MauBaoGia_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");
                    package.SaveAs(new FileInfo(filePath));

                    MessageBox.Show($"Tải mẫu thành công: {filePath}", "Thông báo");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi: {ex.Message}");
            }
        }

        private void DgDetails_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.V && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            {
                e.Handled = true;
                PasteFromClipboard();
            }
        }

        private void DgDetails_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            // Có thể thêm logic validate nếu cần
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (cbKhachHang.SelectedValue == null)
            {
                MessageBox.Show("Vui lòng chọn khách hàng.");
                return;
            }

            var validDetails = details.Where(d =>
                                        !string.IsNullOrWhiteSpace(d.Item) ||
                                        !string.IsNullOrWhiteSpace(d.QuyCach) ||
                                        d.GiaMoi.HasValue ||
                                        !string.IsNullOrWhiteSpace(d.TrangThai)
                                    ).ToList();
            if (!validDetails.Any())
            {
                MessageBox.Show("Phải có ít nhất một dòng chi tiết hợp lệ.");
                return;
            }

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                SqlTransaction transaction = conn.BeginTransaction();

                try
                {
                    // Insert header
                    SqlCommand cmd = new SqlCommand(
                        @"INSERT INTO BaoGia (IdKhachHang, NgayTao, GhiChu)
                          VALUES (@IdKhachHang, @NgayTao, @GhiChu);
                          SELECT SCOPE_IDENTITY();", conn, transaction);

                    cmd.Parameters.AddWithValue("@IdKhachHang", cbKhachHang.SelectedValue);
                    cmd.Parameters.AddWithValue("@NgayTao", dpNgayTao.SelectedDate.Value);
                    cmd.Parameters.AddWithValue("@GhiChu", string.IsNullOrWhiteSpace(txtGhiChu.Text) ? (object)DBNull.Value : txtGhiChu.Text);

                    int newQuoteId = Convert.ToInt32(cmd.ExecuteScalar());

                    // Insert chi tiết
                    foreach (var d in validDetails)
                    {
                        SqlCommand detailCmd = new SqlCommand(
                            @"INSERT INTO ChiTietBaoGia (IdBaoGia, Item, QuyCach, GiaMoi, NgayCapNhat, TrangThai, DaNhapMISA, GhiChu)
                                VALUES (@IdBaoGia, @Item, @QuyCach, @GiaMoi, @NgayCapNhat, @TrangThai, @DaNhapMISA, @GhiChu)", conn, transaction);

                        detailCmd.Parameters.AddWithValue("@IdBaoGia", newQuoteId);
                        detailCmd.Parameters.AddWithValue("@Item", string.IsNullOrWhiteSpace(d.Item) ? (object)DBNull.Value : d.Item);
                        detailCmd.Parameters.AddWithValue("@QuyCach", string.IsNullOrWhiteSpace(d.QuyCach) ? (object)DBNull.Value : d.QuyCach);
                        detailCmd.Parameters.AddWithValue("@GiaMoi", d.GiaMoi ?? (object)DBNull.Value);
                        detailCmd.Parameters.AddWithValue("@NgayCapNhat", d.NgayCapNhat ?? (object)DBNull.Value);
                        detailCmd.Parameters.AddWithValue("@TrangThai", string.IsNullOrWhiteSpace(d.TrangThai) ? (object)DBNull.Value : d.TrangThai);
                        detailCmd.Parameters.AddWithValue("@DaNhapMISA", string.IsNullOrWhiteSpace(d.DaNhapMISA) ? (object)DBNull.Value : d.DaNhapMISA);
                        detailCmd.Parameters.AddWithValue("@GhiChu", string.IsNullOrWhiteSpace(d.GhiChu) ? (object)DBNull.Value : d.GhiChu);

                        detailCmd.ExecuteNonQuery();
                    }

                    transaction.Commit();

                    MessageBox.Show("Lưu bảng báo giá thành công!", "Thông báo");

                    CreatedQuote = new Quote
                    {
                        Id = newQuoteId,
                        IdKhachHang = (int)cbKhachHang.SelectedValue,
                        NgayTao = dpNgayTao.SelectedDate.Value,
                        GhiChu = txtGhiChu.Text,
                        KhachHang = customers.FirstOrDefault(c => c.Id == (int)cbKhachHang.SelectedValue),
                        SoItem = validDetails.Count
                    };

                    DialogResult = true;
                    Close();
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    MessageBox.Show($"Lỗi: {ex.Message}");
                }
            }
        }

        private void PasteFromClipboard()
        {
            try
            {
                string clipboardText = Clipboard.GetText();
                if (string.IsNullOrEmpty(clipboardText)) return;

                // Nếu chỉ có 1 giá trị (không có line break) → paste vào ô hiện tại
                if (!clipboardText.Contains("\r") && !clipboardText.Contains("\n"))
                {
                    PasteToSingleCell(clipboardText.Trim());
                }
                else
                {
                    PasteToMultipleRows(clipboardText);
                }

                dgDetails.Items.Refresh();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi dán dữ liệu: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void PasteToSingleCell(string clipboardText)
        {
            if (dgDetails.CurrentCell == null || !(dgDetails.CurrentCell.Item is QuoteDetail detail)) return;

            string columnHeader = dgDetails.CurrentCell.Column.Header?.ToString() ?? "";
            string input = clipboardText.Trim();

            switch (columnHeader)
            {
                case "ITEM":
                    detail.Item = input;
                    break;

                case "QUY CÁCH":
                    detail.QuyCach = input;
                    break;

                case "GIÁ MỚI":
                    input = input.Replace(",", "").Trim();
                    if (decimal.TryParse(input, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal gia))
                    {
                        detail.GiaMoi = gia;
                        detail.TrangThai = string.Empty;
                    }
                    else
                    {
                        detail.GiaMoi = null;
                        detail.TrangThai = input;
                    }
                    break;

                case "NGÀY CẬP NHẬT":
                    if (DateTime.TryParseExact(input,
                        new[] { "dd/MM/yyyy", "d/M/yyyy", "dd-MM-yyyy", "dd/MM/yy", "MM/yyyy", "M/yyyy" },
                        CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime ngay))
                    {
                        detail.NgayCapNhat = ngay;
                    }
                    break;

                case "TRẠNG THÁI":
                    detail.TrangThai = input;
                    detail.GiaMoi = null;
                    break;

                case "ĐÃ NHẬP MISA":
                    detail.DaNhapMISA = input.Trim().ToUpper() == "OK" ? "OK" : string.Empty;
                    break;

                case "GHI CHÚ":
                    detail.GhiChu = input;
                    break;
            }
        }


        private void PasteToMultipleRows(string clipboardText)
        {
            string[] rows = clipboardText
                .Split(new[] { "\r\n", "\n" }, StringSplitOptions.None)
                .Where(r => !string.IsNullOrWhiteSpace(r))
                .ToArray();

            // tìm dòng bắt đầu paste
            int lastRowWithData = details.TakeWhile(d =>
                !string.IsNullOrWhiteSpace(d.Item) ||
                !string.IsNullOrWhiteSpace(d.QuyCach) ||
                d.GiaMoi.HasValue ||
                !string.IsNullOrWhiteSpace(d.TrangThai) ||
                !string.IsNullOrWhiteSpace(d.DaNhapMISA) ||
                !string.IsNullOrWhiteSpace(d.GhiChu)
            ).Count();

            int startRow = dgDetails.SelectedIndex >= 0 ? dgDetails.SelectedIndex : lastRowWithData;

            for (int i = 0; i < rows.Length && (startRow + i) < details.Count; i++)
            {
                string[] cols = rows[i].Split('\t');

                QuoteDetail detail = details[startRow + i];

                // reset dữ liệu dòng trước khi paste (tránh bị dính)
                detail.Item = string.Empty;
                detail.QuyCach = string.Empty;
                detail.GiaMoi = null;
                detail.NgayCapNhat = null;
                detail.TrangThai = string.Empty;
                detail.DaNhapMISA = string.Empty;
                detail.GhiChu = string.Empty;

                // Nếu chỉ có 1 cột => chỉ paste ITEM
                if (cols.Length == 1)
                {
                    detail.Item = cols[0].Trim();
                    continue;
                }

                // cols[0] = ITEM
                detail.Item = cols[0].Trim();

                // cols[1] = QUY CÁCH
                if (cols.Length > 1)
                    detail.QuyCach = cols[1].Trim();

                // cols[2] = GIÁ MỚI hoặc text trạng thái
                if (cols.Length > 2)
                {
                    string giaStr = cols[2].Replace(",", "").Trim();

                    if (decimal.TryParse(giaStr, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal gia) && gia >= 0)
                    {
                        detail.GiaMoi = gia;
                        detail.TrangThai = string.Empty;
                    }
                    else
                    {
                        detail.GiaMoi = null;
                        detail.TrangThai = giaStr;
                    }
                }

                // cols[3] = NGÀY CẬP NHẬT
                if (cols.Length > 3)
                {
                    string ngayStr = cols[3].Trim();

                    if (DateTime.TryParseExact(ngayStr,
                        new[] { "dd/MM/yyyy", "d/M/yyyy", "dd-MM-yyyy", "dd/MM/yy" },
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None,
                        out DateTime ngay))
                    {
                        detail.NgayCapNhat = ngay;
                    }
                }

                // cols[4] = TRẠNG THÁI (nếu có)
                if (cols.Length > 4)
                {
                    detail.TrangThai = cols[4].Trim();
                }

                // cols[5] = ĐÃ NHẬP MISA (OK)
                if (cols.Length > 5)
                {
                    detail.DaNhapMISA = cols[5].Trim().ToUpper() == "OK" ? "OK" : string.Empty;
                }

                // cols[6] = GHI CHÚ
                if (cols.Length > 6)
                {
                    detail.GhiChu = cols[6].Trim();
                }
            }
        }
    }
}