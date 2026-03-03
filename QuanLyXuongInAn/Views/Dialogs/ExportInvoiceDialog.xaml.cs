using OfficeOpenXml;
using OfficeOpenXml.Style;
using QuanLyXuongInAn.Models;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows;
using Excel = Microsoft.Office.Interop.Excel;
using System.Diagnostics;

namespace QuanLyXuongInAn.Views.Dialogs
{
    public partial class ExportInvoiceDialog : Window
    {
        public int OrderId { get; private set; }
        private readonly Order _order;
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["DB"].ConnectionString;
        private readonly string rootPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "PTL", "XuatExcel");

        public ExportInvoiceDialog(int orderId)
        {
            InitializeComponent();
            OrderId = orderId;
            _order = LoadOrderOnly(OrderId);
            if (HasGiaoThieu(OrderId))
            {
                spInvoiceType.Visibility = Visibility.Visible;
                if (!HasCompletedGiaoThieu(OrderId))
                {
                    rbPartialCompleted.IsEnabled = false;
                }
            }
        }

        private bool HasGiaoThieu(int orderId)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand(
                    "SELECT COUNT(*) FROM GiaoThieu WHERE IdDonHang = @Id",
                    conn);
                cmd.Parameters.AddWithValue("@Id", orderId);
                int count = (int)cmd.ExecuteScalar();
                return count > 0;
            }
        }

        private bool HasCompletedGiaoThieu(int orderId)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand(
                    "SELECT COUNT(*) FROM GiaoThieu WHERE IdDonHang = @Id AND DaHoanThanh = 1",
                    conn);
                cmd.Parameters.AddWithValue("@Id", orderId);
                int count = (int)cmd.ExecuteScalar();
                return count > 0;
            }
        }

        private void BtnExportExcel_Click(object sender, RoutedEventArgs e)
        {
            string mode;
            string prefix;
            if (spInvoiceType.Visibility == Visibility.Collapsed)
            {
                mode = "full";
                prefix = "XuatKho";
            }
            else
            {
                if (rbShortExcluded.IsChecked == true)
                {
                    mode = "short_excluded";
                    prefix = "XuatKho_GiaoThieu";
                }
                else if (rbPartialCompleted.IsChecked == true)
                {
                    mode = "short_completed";
                    prefix = "XuatKho_BoSung";
                }
                else
                {
                    mode = "full";
                    prefix = "XuatKho";
                }
            }

            // Yêu cầu nhập số thùng
            var inputDialog = new InputBoxDialog("Nhập Số Thùng", "Nhập số thùng (kiện hàng):", "0");
            if (inputDialog.ShowDialog() != true)
            {
                return; // Hủy nếu không nhập
            }

            if (!int.TryParse(inputDialog.InputValue, out int soThung) || soThung < 0)
            {
                MessageBox.Show("Số thùng phải là số nguyên không âm!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            ExportExcelInternal(mode, prefix, soThung);
        }

        private void ExportExcelInternal(string mode, string prefix, int soThung)
        {
            try
            {
                var (order, details) = LoadInvoiceData(OrderId, mode);
                if (order.Id == 0)
                {
                    MessageBox.Show("Không tìm thấy đơn hàng với ID đã cho.", "Lỗi",
                                    MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (!details.Any())
                {
                    MessageBox.Show("Không có sản phẩm để xuất.", "Thông báo",
                                    MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                using (var package = new ExcelPackage())
                {
                    var ws = package.Workbook.Worksheets.Add("Xuất kho");
                    ws.PrinterSettings.Scale = 65;
                    ws.PrinterSettings.Orientation = eOrientation.Portrait;
                    ws.PrinterSettings.PaperSize = ePaperSize.A4;
                    ws.Cells.Style.Font.Name = "Times New Roman";
                    int row = 1;

                    // --- HEADER (RichText) ---
                    ws.Cells[row, 1, row, 8].Merge = true;
                    var cell = ws.Cells[row, 1];
                    cell.RichText.Clear();

                    var rt = cell.RichText;
                    var title = rt.Add("CÔNG TY TNHH IN ẤN PHƯỚC THỊNH\r\n");
                    title.Bold = true;
                    title.Size = 16;
                    title.FontName = "Times New Roman";

                    var address = rt.Add("Số 19/1A, Hoà Long, Phường Lái Thiêu, Thành phố Hồ Chí Minh\r\n");
                    address.Bold = false;
                    address.Size = 16;
                    address.FontName = "Times New Roman";

                    var phone = rt.Add("Tel: 0792274368 MR SANG");
                    phone.Bold = false;
                    phone.Italic = true;
                    phone.Size = 16;
                    phone.FontName = "Times New Roman";

                    cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    cell.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                    cell.Style.WrapText = true;
                    ws.Row(row).Height = 80;

                    // --- CHÈN LOGO ---
                    var image = Properties.Resources.logo;
                    var picture = ws.Drawings.AddPicture("Logo", image);
                    picture.SetPosition(0, 0, 0, 0);
                    picture.SetSize(100, 80);
                    row++;

                    ws.Cells[row, 1, row, 8].Merge = true;
                    ws.Cells[row, 1].Value = "PHIẾU XUẤT KHO KIÊM BIÊN BẢN GIAO HÀNG";
                    ws.Cells[row, 1].Style.Font.Bold = true;
                    ws.Cells[row, 1].Style.Font.Size = 14;
                    ws.Cells[row, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    row++;

                    ws.Cells[row, 1, row, 8].Merge = true;
                    ws.Cells[row, 1].Value = $"Ngày {DateTime.Now:dd} Tháng {DateTime.Now:MM} Năm {DateTime.Now:yyyy}";
                    ws.Cells[row, 1].Style.Font.Size = 13;
                    ws.Cells[row, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    row++;

                    ws.Cells[row, 1, row, 8].Merge = true;
                    ws.Cells[row, 1].Value = $"Người nhận hàng: {order.KhachHang?.Ten ?? "N/A"}";
                    ws.Cells[row, 1].Style.Font.Bold = true;
                    ws.Cells[row, 1].Style.Font.Size = 13;
                    ws.Cells[row, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    row++;

                    row++; // dòng trống
                    ws.Column(1).Width = 5;   // STT
                    ws.Column(2).Width = 20;  // MÃ ĐƠN HÀNG
                    ws.Column(3).Width = 30;  // TÊN SẢN PHẨM
                    ws.Column(4).Width = 20;  // SKU
                    ws.Column(5).Width = 12;  // SỐ LƯỢNG
                    ws.Column(6).Width = 15;  // ĐƠN VỊ TÍNH
                    ws.Column(7).Width = 12;
                    ws.Column(8).Width = 20;  // GHI CHÚ

                    string[] headers = { "STT", "MÃ ĐƠN HÀNG", "TÊN SẢN PHẨM", "SKU", "SỐ LƯỢNG", "ĐƠN VỊ TÍNH", "BÙ HÀNG", "GHI CHÚ" };
                    for (int i = 0; i < headers.Length; i++)
                    {
                        ws.Cells[row, i + 1].Value = headers[i];
                        ws.Cells[row, i + 1].Style.Font.Bold = true;
                        ws.Cells[row, i + 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                        ws.Cells[row, i + 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
                        ws.Cells[row, i + 1].Style.Fill.BackgroundColor.SetColor(Color.LightGray);
                        ws.Cells[row, i + 1].Style.Border.BorderAround(ExcelBorderStyle.Thin);
                    }
                    row++;

                    int stt = 1;
                    int sumSKU = 0;
                    int sumSoLuong = 0;
                    foreach (var detail in details)
                    {
                        ws.Cells[row, 1].Value = stt++;
                        ws.Cells[row, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                        ws.Cells[row, 2].Value = detail.MaDonHang ?? "";
                        ws.Cells[row, 2].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                        ws.Cells[row, 3].Value = detail.TenSanPham ?? "";
                        ws.Cells[row, 3].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                        ws.Cells[row, 4].Value = detail.SKU;
                        if (int.TryParse(detail.SKU, out int skuValue))
                        {
                            sumSKU += skuValue;
                        }
                        ws.Cells[row, 4].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                        ws.Cells[row, 5].Value = detail.SoLuong ?? 0;
                        ws.Cells[row, 5].Style.Numberformat.Format = "#,##0";
                        ws.Cells[row, 5].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                        ws.Cells[row, 6].Value = detail.DonViTinh ?? "Cái";
                        ws.Cells[row, 6].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                        ws.Cells[row, 7].Value = "";

                        ws.Cells[row, 8].Value = detail.GhiChu ?? "";

                        sumSoLuong += detail.SoLuong ?? 0;

                        ws.Cells[row, 1, row, 8].Style.Border.Top.Style = ExcelBorderStyle.Thin;
                        ws.Cells[row, 1, row, 8].Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
                        ws.Cells[row, 1, row, 8].Style.Border.Left.Style = ExcelBorderStyle.Thin;
                        ws.Cells[row, 1, row, 8].Style.Border.Right.Style = ExcelBorderStyle.Thin;

                        row++;
                    }

                    ws.Cells[row, 1].Value = "";
                    ws.Cells[row, 1, row, 8].Style.Border.Top.Style = ExcelBorderStyle.Thin;
                    ws.Cells[row, 1, row, 8].Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
                    ws.Cells[row, 1, row, 8].Style.Border.Left.Style = ExcelBorderStyle.Thin;
                    ws.Cells[row, 1, row, 8].Style.Border.Right.Style = ExcelBorderStyle.Thin;

                    row++;

                    ws.Cells[row, 1, row, 3].Merge = true;
                    ws.Cells[row, 1].Value = "TỔNG CỘNG:";
                    ws.Cells[row, 1].Style.Font.Bold = true;
                    ws.Cells[row, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    ws.Cells[row, 4].Value = sumSKU;
                    ws.Cells[row, 4].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    ws.Cells[row, 5].Value = sumSoLuong;
                    ws.Cells[row, 5].Style.Numberformat.Format = "#,##0";
                    ws.Cells[row, 5].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    ws.Cells[row, 6].Value = "Cái";
                    ws.Cells[row, 6].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    ws.Cells[row, 1, row, 8].Style.Border.Top.Style = ExcelBorderStyle.Thin;
                    ws.Cells[row, 1, row, 8].Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
                    ws.Cells[row, 1, row, 8].Style.Border.Left.Style = ExcelBorderStyle.Thin;
                    ws.Cells[row, 1, row, 8].Style.Border.Right.Style = ExcelBorderStyle.Thin;

                    row++;

                    ws.Cells[row, 1, row, 3].Merge = true;
                    ws.Cells[row, 1].Value = "TỔNG SỐ THÙNG ( KIỆN HÀNG )";
                    ws.Cells[row, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    ws.Cells[row, 4, row, 5].Merge = true;
                    ws.Cells[row, 4].Value = soThung;  // Đặt số thùng vào đây
                    ws.Cells[row, 4].Style.Numberformat.Format = "#,##0";
                    ws.Cells[row, 4].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    ws.Cells[row, 6].Value = "THÙNG";
                    ws.Cells[row, 6].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    ws.Cells[row, 1, row, 8].Style.Border.BorderAround(ExcelBorderStyle.Thin);
                    ws.Cells[row, 1, row, 8].Style.Border.Top.Style = ExcelBorderStyle.Thin;
                    ws.Cells[row, 1, row, 8].Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
                    ws.Cells[row, 1, row, 8].Style.Border.Right.Style = ExcelBorderStyle.Thin;

                    row += 2;

                    ws.Cells[row, 1, row, 3].Merge = true;
                    ws.Cells[row, 1].Value = "Đơn vị gia công";
                    ws.Cells[row, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                    ws.Cells[row, 4, row, 5].Merge = true;
                    ws.Cells[row, 4].Value = "Người vận chuyển";
                    ws.Cells[row, 4].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                    ws.Cells[row, 6, row, 8].Merge = true;
                    ws.Cells[row, 6].Value = "Người nhận hàng";
                    ws.Cells[row, 6].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    row++;

                    ws.Cells[row, 1, row, 3].Merge = true;
                    ws.Cells[row, 1].Value = "(Ký, họ tên)";
                    ws.Cells[row, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                    ws.Cells[row, 4, row, 5].Merge = true;
                    ws.Cells[row, 4].Value = "(Ký, họ tên)";
                    ws.Cells[row, 4].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                    ws.Cells[row, 6, row, 8].Merge = true;
                    ws.Cells[row, 6].Value = "(Ký, họ tên)";
                    ws.Cells[row, 6].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                    row++;
                    ws.Cells[row, 1, row, 3].Merge = true;
                    ws.Cells[row, 1].Value = "Phước Thịnh";
                    ws.Cells[row, 1].Style.Font.Bold = true;
                    ws.Cells[row, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    // Create the directory if it doesn't exist
                    Directory.CreateDirectory(rootPath);

                    // Sanitize customer name to remove invalid filename characters
                    string customerName = order.KhachHang?.Ten ?? "KhachHang";
                    string safeCustomerName = string.Concat(customerName.Where(c => !Path.GetInvalidFileNameChars().Contains(c)));
                    if (string.IsNullOrEmpty(safeCustomerName))
                    {
                        safeCustomerName = "KhachHang";
                    }

                    // Create file name in the format {prefix}_TenKhachHang_ngay-thang-nam_iddonhang
                    string fileName = $"{prefix}_{safeCustomerName}_{DateTime.Now:dd-MM-yyyy}_{OrderId}.xlsx";
                    string filePath = Path.Combine(rootPath, fileName);
                    File.WriteAllBytes(filePath, package.GetAsByteArray());

                    // Open the saved Excel file
                    Process.Start(new ProcessStartInfo(filePath) { UseShellExecute = true });

                    string message;
                    if (prefix == "GiaoThieu_HoanThanh")
                    {
                        message = $"Xuất Excel giao thiếu hoàn thành thành công: {filePath}";
                    }
                    else if (prefix == "XuatKho_LoaiTruGiaoThieu")
                    {
                        message = $"Xuất Excel loại trừ giao thiếu thành công: {filePath}";
                    }
                    else
                    {
                        message = $"Xuất Excel thành công: {filePath}";
                    }
                    MessageBox.Show(message, "Thông báo",
                                    MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi xuất Excel: {ex.Message}", "Lỗi",
                                MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnPrintInvoice_Click(object sender, RoutedEventArgs e)
        {
            string mode;
            string prefix;
            if (spInvoiceType.Visibility == Visibility.Collapsed)
            {
                mode = "full";
                prefix = "XuatKho";
            }
            else
            {
                if (rbShortExcluded.IsChecked == true)
                {
                    mode = "short_excluded";
                    prefix = "XuatKho_GiaoThieu";
                }
                else if (rbPartialCompleted.IsChecked == true)
                {
                    mode = "short_completed";
                    prefix = "XuatKHo_BoSung";
                }
                else
                {
                    mode = "full";
                    prefix = "XuatKho";
                }
            }

            // Yêu cầu nhập số thùng
            var inputDialog = new InputBoxDialog("Nhập Số Thùng", "Nhập số thùng (kiện hàng):", "0");
            if (inputDialog.ShowDialog() != true)
            {
                return; // Hủy nếu không nhập
            }

            if (!int.TryParse(inputDialog.InputValue, out int soThung) || soThung < 0)
            {
                MessageBox.Show("Số thùng phải là số nguyên không âm!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            PrintInvoiceInternal(mode, prefix, soThung);
        }

        private void PrintInvoiceInternal(string mode, string prefix, int soThung)
        {
            try
            {
                var (order, details) = LoadInvoiceData(OrderId, mode);
                if (order.Id == 0)
                {
                    MessageBox.Show("Không tìm thấy đơn hàng.", "Lỗi",
                                    MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (!details.Any())
                {
                    MessageBox.Show("Không có sản phẩm để in.", "Thông báo",
                                    MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                string tempFile = Path.Combine(Path.GetTempPath(),
                                $"{prefix}_{OrderId}_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");

                using (var package = new ExcelPackage())
                {
                    var ws = package.Workbook.Worksheets.Add("Xuất kho");
                    ws.Cells.Style.Font.Name = "Times New Roman";
                    int row = 1;

                    ws.Cells[row, 1, row, 8].Merge = true;
                    var cell = ws.Cells[row, 1];
                    cell.RichText.Clear();

                    var rt = cell.RichText;
                    var title = rt.Add("CÔNG TY TNHH IN ẤN PHƯỚC THỊNH\r\n");
                    title.Bold = true;
                    title.Size = 16;
                    title.FontName = "Times New Roman";

                    var address = rt.Add("Số 19/1A, Hoà Long, Phường Lái Thiêu, Thành phố Hồ Chí Minh\r\n");
                    address.Bold = false;
                    address.Size = 16;
                    address.FontName = "Times New Roman";

                    var phone = rt.Add("Tel: 0792274368 MR SANG");
                    phone.Bold = false;
                    phone.Italic = true;
                    phone.Size = 16;
                    phone.FontName = "Times New Roman";

                    cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    cell.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                    cell.Style.WrapText = true;
                    ws.Row(row).Height = 80;

                    var image = Properties.Resources.logo;
                    var picture = ws.Drawings.AddPicture("Logo", image);
                    picture.SetPosition(0, 0, 0, 0);
                    picture.SetSize(100, 80);
                    row++;

                    ws.Cells[row, 1, row, 8].Merge = true;
                    ws.Cells[row, 1].Value = "PHIẾU XUẤT KHO KIÊM BIÊN BẢN GIAO HÀNG";
                    ws.Cells[row, 1].Style.Font.Bold = true;
                    ws.Cells[row, 1].Style.Font.Size = 14;
                    ws.Cells[row, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    row++;

                    ws.Cells[row, 1, row, 8].Merge = true;
                    ws.Cells[row, 1].Value = $"Ngày {DateTime.Now:dd} Tháng {DateTime.Now:MM} Năm {DateTime.Now:yyyy}";
                    ws.Cells[row, 1].Style.Font.Size = 13;
                    ws.Cells[row, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    row++;

                    ws.Cells[row, 1, row, 8].Merge = true;
                    ws.Cells[row, 1].Value = $"Người nhận hàng: {order.KhachHang?.Ten ?? "N/A"}";
                    ws.Cells[row, 1].Style.Font.Bold = true;
                    ws.Cells[row, 1].Style.Font.Size = 13;
                    ws.Cells[row, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    row++;

                    row++;
                    ws.Column(1).Width = 5;
                    ws.Column(2).Width = 20;
                    ws.Column(3).Width = 30;
                    ws.Column(4).Width = 20;
                    ws.Column(5).Width = 12;
                    ws.Column(6).Width = 15;
                    ws.Column(7).Width = 12;
                    ws.Column(8).Width = 20;

                    string[] headers = { "STT", "MÃ ĐƠN HÀNG", "TÊN SẢN PHẨM", "SKU", "SỐ LƯỢNG", "ĐƠN VỊ TÍNH", "BÙ HÀNG", "GHI CHÚ" };
                    for (int i = 0; i < headers.Length; i++)
                    {
                        ws.Cells[row, i + 1].Value = headers[i];
                        ws.Cells[row, i + 1].Style.Font.Bold = true;
                        ws.Cells[row, i + 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                        ws.Cells[row, i + 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
                        ws.Cells[row, i + 1].Style.Fill.BackgroundColor.SetColor(Color.LightGray);
                        ws.Cells[row, i + 1].Style.Border.BorderAround(ExcelBorderStyle.Thin);
                    }
                    row++;

                    int stt = 1;
                    int sumSKU = 0;
                    int sumSoLuong = 0;
                    foreach (var detail in details)
                    {
                        ws.Cells[row, 1].Value = stt++;
                        ws.Cells[row, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                        ws.Cells[row, 2].Value = detail.MaDonHang ?? "";
                        ws.Cells[row, 2].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                        ws.Cells[row, 3].Value = detail.TenSanPham ?? "";
                        ws.Cells[row, 3].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                        ws.Cells[row, 4].Value = detail.SKU;
                        if (int.TryParse(detail.SKU, out int skuValue))
                        {
                            sumSKU += skuValue;
                        }
                        ws.Cells[row, 4].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                        ws.Cells[row, 5].Value = detail.SoLuong ?? 0;
                        ws.Cells[row, 5].Style.Numberformat.Format = "#,##0";
                        ws.Cells[row, 5].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                        ws.Cells[row, 6].Value = detail.DonViTinh ?? "Cái";
                        ws.Cells[row, 6].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                        ws.Cells[row, 7].Value = "";

                        ws.Cells[row, 8].Value = detail.GhiChu ?? "";

                        sumSoLuong += detail.SoLuong ?? 0;

                        ws.Cells[row, 1, row, 8].Style.Border.Top.Style = ExcelBorderStyle.Thin;
                        ws.Cells[row, 1, row, 8].Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
                        ws.Cells[row, 1, row, 8].Style.Border.Left.Style = ExcelBorderStyle.Thin;
                        ws.Cells[row, 1, row, 8].Style.Border.Right.Style = ExcelBorderStyle.Thin;

                        row++;
                    }
                    ws.Cells[row, 1].Value = "";
                    ws.Cells[row, 1, row, 8].Style.Border.Top.Style = ExcelBorderStyle.Thin;
                    ws.Cells[row, 1, row, 8].Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
                    ws.Cells[row, 1, row, 8].Style.Border.Left.Style = ExcelBorderStyle.Thin;
                    ws.Cells[row, 1, row, 8].Style.Border.Right.Style = ExcelBorderStyle.Thin;

                    row++;

                    ws.Cells[row, 1, row, 3].Merge = true;
                    ws.Cells[row, 1].Value = "TỔNG CỘNG:";
                    ws.Cells[row, 1].Style.Font.Bold = true;
                    ws.Cells[row, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    ws.Cells[row, 4].Value = sumSKU;
                    ws.Cells[row, 4].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    ws.Cells[row, 5].Value = sumSoLuong;
                    ws.Cells[row, 5].Style.Numberformat.Format = "#,##0";
                    ws.Cells[row, 5].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    ws.Cells[row, 6].Value = "Cái";
                    ws.Cells[row, 6].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    ws.Cells[row, 1, row, 8].Style.Border.Top.Style = ExcelBorderStyle.Thin;
                    ws.Cells[row, 1, row, 8].Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
                    ws.Cells[row, 1, row, 8].Style.Border.Left.Style = ExcelBorderStyle.Thin;
                    ws.Cells[row, 1, row, 8].Style.Border.Right.Style = ExcelBorderStyle.Thin;

                    row++;

                    ws.Cells[row, 1, row, 3].Merge = true;
                    ws.Cells[row, 1].Value = "TỔNG SỐ THÙNG ( KIỆN HÀNG )";
                    ws.Cells[row, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    ws.Cells[row, 4, row, 5].Merge = true;
                    ws.Cells[row, 4].Value = soThung;  // Đặt số thùng vào đây
                    ws.Cells[row, 4].Style.Numberformat.Format = "#,##0";
                    ws.Cells[row, 4].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    ws.Cells[row, 6].Value = "THÙNG";
                    ws.Cells[row, 6].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    ws.Cells[row, 1, row, 8].Style.Border.BorderAround(ExcelBorderStyle.Thin);
                    ws.Cells[row, 1, row, 8].Style.Border.Top.Style = ExcelBorderStyle.Thin;
                    ws.Cells[row, 1, row, 8].Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
                    ws.Cells[row, 1, row, 8].Style.Border.Right.Style = ExcelBorderStyle.Thin;

                    row += 2;

                    ws.Cells[row, 1, row, 3].Merge = true;
                    ws.Cells[row, 1].Value = "Đơn vị gia công";
                    ws.Cells[row, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                    ws.Cells[row, 4, row, 5].Merge = true;
                    ws.Cells[row, 4].Value = "Người vận chuyển";
                    ws.Cells[row, 4].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                    ws.Cells[row, 6, row, 8].Merge = true;
                    ws.Cells[row, 6].Value = "Người nhận hàng";
                    ws.Cells[row, 6].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    row++;

                    ws.Cells[row, 1, row, 3].Merge = true;
                    ws.Cells[row, 1].Value = "(Ký, họ tên)";
                    ws.Cells[row, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                    ws.Cells[row, 4, row, 5].Merge = true;
                    ws.Cells[row, 4].Value = "(Ký, họ tên)";
                    ws.Cells[row, 4].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                    ws.Cells[row, 6, row, 8].Merge = true;
                    ws.Cells[row, 6].Value = "(Ký, họ tên)";
                    ws.Cells[row, 6].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    row++;
                    ws.Cells[row, 1, row, 3].Merge = true;
                    ws.Cells[row, 1].Value = "Phước Thịnh";
                    ws.Cells[row, 1].Style.Font.Bold = true;
                    ws.Cells[row, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    File.WriteAllBytes(tempFile, package.GetAsByteArray());
                }

                var excelApp = new Excel.Application();
                excelApp.Visible = false;

                Excel.Workbook workbook = excelApp.Workbooks.Open(tempFile);
                Excel.Worksheet worksheet = workbook.Sheets[1] as Excel.Worksheet;
                if (worksheet == null)
                {
                    MessageBox.Show("Sheet đầu tiên không phải là Worksheet.", "Lỗi",
                                    MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                worksheet.PageSetup.PaperSize = Excel.XlPaperSize.xlPaperA4;
                worksheet.PageSetup.Zoom = false;
                worksheet.PageSetup.FitToPagesWide = 1;
                worksheet.PageSetup.FitToPagesTall = false;

                workbook.PrintOut();

                workbook.Close(false);
                excelApp.Quit();

                System.Runtime.InteropServices.Marshal.ReleaseComObject(worksheet);
                System.Runtime.InteropServices.Marshal.ReleaseComObject(workbook);
                System.Runtime.InteropServices.Marshal.ReleaseComObject(excelApp);

                string message;
                if (prefix == "XuatKhoBoSung")
                {
                    message = $"Đã in hóa đơn giao thiếu hoàn thành {order.Id}";
                }
                else if (prefix == "XuatKhoTam")
                {
                    message = $"Đã in hóa đơn loại trừ giao thiếu {order.Id}";
                }
                else
                {
                    message = $"Đã in hóa đơn xuất kho {order.Id}";
                }
                MessageBox.Show(message, "Thông báo",
                                MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi in: {ex.Message}", "Lỗi",
                                MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private Order LoadOrderOnly(int orderId)
        {
            var order = new Order();

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                // Lấy thông tin đơn hàng
                SqlCommand cmdOrder = new SqlCommand(
                    "SELECT dh.Id, dh.IdKhachHang, dh.TongSoLuong, dh.ThanhTien, dh.Thue, dh.ThanhTienSauThue, dh.TinhTrang, " +
                    "dh.NgayDatHang, dh.NgayGiaoHang, dh.NgayHoanThanh, dh.GhiChu, " +
                    "kh.Ten AS KhachHangTen, kh.DiaChi, kh.SoDienThoai " +
                    "FROM DonHang dh " +
                    "LEFT JOIN KhachHang kh ON dh.IdKhachHang = kh.Id " +
                    "WHERE dh.Id = @Id",
                    conn);
                cmdOrder.Parameters.AddWithValue("@Id", orderId);
                using (SqlDataReader reader = cmdOrder.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        order.Id = reader.GetInt32(0);
                        order.IdKhachHang = reader.GetInt32(1);
                        order.TongSoLuong = reader.IsDBNull(2) ? 0 : reader.GetInt32(2);
                        order.ThanhTien = reader.IsDBNull(3) ? 0m : reader.GetDecimal(3);
                        order.Thue = reader.IsDBNull(4) ? 0m : Convert.ToDecimal(reader.GetInt32(4));
                        order.ThanhTienSauThue = reader.IsDBNull(5) ? 0m : reader.GetDecimal(5);
                        order.TinhTrang = reader.IsDBNull(6) ? "Đang xử lý" : reader.GetString(6);
                        order.NgayDatHang = reader.IsDBNull(7) ? DateTime.MinValue : reader.GetDateTime(7);
                        order.NgayGiaoHang = reader.IsDBNull(8) ? DateTime.MinValue : reader.GetDateTime(8);
                        order.NgayHoanThanh = reader.IsDBNull(9) ? (DateTime?)null : reader.GetDateTime(9);
                        order.GhiChu = reader.IsDBNull(10) ? null : reader.GetString(10);
                        order.KhachHang = new Customer
                        {
                            Ten = reader.IsDBNull(11) ? "N/A" : reader.GetString(11),
                            DiaChi = reader.IsDBNull(12) ? null : reader.GetString(12),
                            SoDienThoai = reader.IsDBNull(13) ? null : reader.GetString(13)
                        };
                    }
                }
            }

            return order;
        }

        private (Order order, List<OrderDetail> details) LoadInvoiceData(int orderId, string mode = "full")
        {
            var order = LoadOrderOnly(orderId);
            var details = new List<OrderDetail>();

            if (order.Id == 0) return (order, details);

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                if (mode == "full")
                {
                    // Lấy chi tiết đơn hàng
                    SqlCommand cmdDetails = new SqlCommand(
                        "SELECT Id, IdDonHang, MaDonHang, TenSanPham, SKU, SoLuong, DonViTinh, DonGia, ThanhTien, KichThuoc, GhiChu " +
                        "FROM ChiTietDonHang WHERE IdDonHang = @Id",
                        conn);
                    cmdDetails.Parameters.AddWithValue("@Id", orderId);
                    using (SqlDataReader reader = cmdDetails.ExecuteReader())
                    {
                        int stt = 1;
                        while (reader.Read())
                        {
                            details.Add(new OrderDetail
                            {
                                STT = stt++,
                                IdDonHang = reader.GetInt32(1),
                                MaDonHang = reader.IsDBNull(2) ? null : reader.GetString(2),
                                TenSanPham = reader.IsDBNull(3) ? null : reader.GetString(3),
                                SKU = reader.IsDBNull(4) ? null : reader.GetInt32(4).ToString(),
                                SoLuong = reader.IsDBNull(5) ? 0 : reader.GetInt32(5),
                                DonViTinh = reader.IsDBNull(6) ? null : reader.GetString(6),
                                DonGia = reader.IsDBNull(7) ? (decimal?)null : reader.GetDecimal(7),
                                ThanhTien = reader.IsDBNull(8) ? 0m : reader.GetDecimal(8),
                                KichThuoc = reader.IsDBNull(9) ? null : reader.GetString(9),
                                GhiChu = reader.IsDBNull(10) ? null : reader.GetString(10)
                            });
                        }
                    }
                }
                else if (mode == "short_excluded")
                {
                    SqlCommand cmd = new SqlCommand(
                        @"SELECT c.Id, c.IdDonHang, c.MaDonHang, c.TenSanPham, c.SKU, 
                                 (c.SoLuong - ISNULL(pending.ShortQty, 0)) AS SoLuong, 
                                 c.DonViTinh, c.DonGia, c.ThanhTien, c.KichThuoc, c.GhiChu 
                          FROM ChiTietDonHang c
                          LEFT JOIN (
                              SELECT IdChiTietDonHang, SUM(SoLuongGiaoThieu) AS ShortQty
                              FROM GiaoThieu 
                              GROUP BY IdChiTietDonHang
                          ) pending ON c.Id = pending.IdChiTietDonHang
                          WHERE c.IdDonHang = @Id AND (c.SoLuong - ISNULL(pending.ShortQty, 0)) > 0",
                        conn);
                    cmd.Parameters.AddWithValue("@Id", orderId);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        int stt = 1;
                        while (reader.Read())
                        {
                            details.Add(new OrderDetail
                            {
                                STT = stt++,
                                IdDonHang = reader.GetInt32(1),
                                MaDonHang = reader.IsDBNull(2) ? null : reader.GetString(2),
                                TenSanPham = reader.IsDBNull(3) ? null : reader.GetString(3),
                                SKU = reader.IsDBNull(4) ? null : reader.GetInt32(4).ToString(),
                                SoLuong = reader.IsDBNull(5) ? 0 : reader.GetInt32(5),
                                DonViTinh = reader.IsDBNull(6) ? null : reader.GetString(6),
                                DonGia = reader.IsDBNull(7) ? (decimal?)null : reader.GetDecimal(7),
                                ThanhTien = reader.IsDBNull(8) ? 0m : reader.GetDecimal(8),
                                KichThuoc = reader.IsDBNull(9) ? null : reader.GetString(9),
                                GhiChu = reader.IsDBNull(10) ? null : reader.GetString(10)
                            });
                        }
                    }
                }
                else if (mode == "short_completed")
                {
                    SqlCommand cmd = new SqlCommand(
                        @"SELECT ctdh.MaDonHang, ctdh.TenSanPham, ctdh.SKU, gt.SoLuongGiaoThieu AS SoLuong, ctdh.DonViTinh, gt.GhiChu 
                          FROM GiaoThieu gt 
                          INNER JOIN ChiTietDonHang ctdh ON gt.IdChiTietDonHang = ctdh.Id 
                          WHERE gt.IdDonHang = @Id AND gt.DaHoanThanh = 1",
                        conn);
                    cmd.Parameters.AddWithValue("@Id", orderId);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        int stt = 1;
                        while (reader.Read())
                        {
                            details.Add(new OrderDetail
                            {
                                STT = stt++,
                                IdDonHang = orderId,
                                MaDonHang = reader.IsDBNull(0) ? null : reader.GetString(0),
                                TenSanPham = reader.IsDBNull(1) ? null : reader.GetString(1),
                                SKU = reader.IsDBNull(2) ? null : reader.GetInt32(2).ToString(),
                                SoLuong = reader.IsDBNull(3) ? 0 : reader.GetInt32(3),
                                DonViTinh = reader.IsDBNull(4) ? null : reader.GetString(4),
                                GhiChu = reader.IsDBNull(5) ? null : reader.GetString(5)
                            });
                        }
                    }
                }
            }

            return (order, details);
        }
        private void BtnExportExcelBuHang_Click(object sender, RoutedEventArgs e)
        {
            ProcessBuHang(isExportExcel: true);
        }

        private void BtnPrintInvoiceBuHang_Click(object sender, RoutedEventArgs e)
        {
            ProcessBuHang(isExportExcel: false);
        }

        private void ProcessBuHang(bool isExportExcel)
        {
            // 1. Nhập số thùng
            var inputDialog = new InputBoxDialog("Nhập Số Thùng", "Nhập số thùng (kiện hàng):", "0");
            if (inputDialog.ShowDialog() != true) return;

            if (!int.TryParse(inputDialog.InputValue, out int soThung) || soThung < 0)
            {
                MessageBox.Show("Số thùng phải là số nguyên không âm!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // 2. Load dữ liệu full
            var (order, details) = LoadInvoiceData(OrderId, "full");
            if (order.Id == 0 || !details.Any())
            {
                MessageBox.Show("Không có sản phẩm để xuất.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            // 3. Mở dialog chọn bù hàng
            var selectDialog = new SelectBuHangDialog(details);
            if (selectDialog.ShowDialog() != true) return;

            var isBuHangList = selectDialog.SelectedBuHang;

            // 4. Xuất/in với đánh dấu bù hàng
            string prefix = "XuatKho_BuHang";
            GenerateAndExportOrPrint(order, details, isBuHangList, soThung, prefix, isExportExcel);
        }
        private void GenerateAndExportOrPrint(Order order, List<OrderDetail> details, List<bool> isBuHangList, int soThung, string prefix, bool isExportExcel)
        {
            try
            {
                using (var package = new ExcelPackage())
                {
                    var ws = package.Workbook.Worksheets.Add("Xuất kho");
                    ws.PrinterSettings.Scale = 65;
                    ws.PrinterSettings.Orientation = eOrientation.Portrait;
                    ws.PrinterSettings.PaperSize = ePaperSize.A4;
                    ws.Cells.Style.Font.Name = "Times New Roman";

                    int row = 1;

                    // --- HEADER (RichText) - giống hệt code cũ ---
                    ws.Cells[row, 1, row, 8].Merge = true;
                    var cell = ws.Cells[row, 1];
                    cell.RichText.Clear();
                    var rt = cell.RichText;
                    var title = rt.Add("CÔNG TY TNHH IN ẤN PHƯỚC THỊNH\r\n");
                    title.Bold = true;
                    title.Size = 16;
                    title.FontName = "Times New Roman";
                    var address = rt.Add("Số 19/1A, Hoà Long, Phường Lái Thiêu, Thành phố Hồ Chí Minh\r\n");
                    address.Bold = false;
                    address.Size = 16;
                    address.FontName = "Times New Roman";
                    var phone = rt.Add("Tel: 0792274368 MR SANG");
                    phone.Bold = false;
                    phone.Italic = true;
                    phone.Size = 16;
                    phone.FontName = "Times New Roman";
                    cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    cell.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                    cell.Style.WrapText = true;
                    ws.Row(row).Height = 80;

                    // --- CHÈN LOGO ---
                    var image = Properties.Resources.logo;
                    var picture = ws.Drawings.AddPicture("Logo", image);
                    picture.SetPosition(0, 0, 0, 0);
                    picture.SetSize(100, 80);
                    row++;

                    ws.Cells[row, 1, row, 8].Merge = true;
                    ws.Cells[row, 1].Value = "PHIẾU XUẤT KHO KIÊM BIÊN BẢN GIAO HÀNG";
                    ws.Cells[row, 1].Style.Font.Bold = true;
                    ws.Cells[row, 1].Style.Font.Size = 14;
                    ws.Cells[row, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    row++;

                    ws.Cells[row, 1, row, 8].Merge = true;
                    ws.Cells[row, 1].Value = $"Ngày {DateTime.Now:dd} Tháng {DateTime.Now:MM} Năm {DateTime.Now:yyyy}";
                    ws.Cells[row, 1].Style.Font.Size = 13;
                    ws.Cells[row, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    row++;

                    ws.Cells[row, 1, row, 8].Merge = true;
                    ws.Cells[row, 1].Value = $"Người nhận hàng: {order.KhachHang?.Ten ?? "N/A"}";
                    ws.Cells[row, 1].Style.Font.Bold = true;
                    ws.Cells[row, 1].Style.Font.Size = 13;
                    ws.Cells[row, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    row++;

                    row++; // dòng trống

                    // --- ĐỘ RỘNG CỘT (8 cột) ---
                    ws.Column(1).Width = 5;   // STT
                    ws.Column(2).Width = 20;  // MÃ ĐƠN HÀNG
                    ws.Column(3).Width = 30;  // TÊN SẢN PHẨM
                    ws.Column(4).Width = 20;  // SKU
                    ws.Column(5).Width = 12;  // SỐ LƯỢNG
                    ws.Column(6).Width = 15;  // ĐƠN VỊ TÍNH
                    ws.Column(7).Width = 12;  // BÙ HÀNG
                    ws.Column(8).Width = 20;  // GHI CHÚ

                    // --- HEADER BẢNG (giống hệt style cũ) ---
                    string[] headers = { "STT", "MÃ ĐƠN HÀNG", "TÊN SẢN PHẨM", "SKU", "SỐ LƯỢNG", "ĐƠN VỊ TÍNH", "BÙ HÀNG", "GHI CHÚ" };
                    for (int i = 0; i < headers.Length; i++)
                    {
                        ws.Cells[row, i + 1].Value = headers[i];
                        ws.Cells[row, i + 1].Style.Font.Bold = true;
                        ws.Cells[row, i + 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                        ws.Cells[row, i + 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
                        ws.Cells[row, i + 1].Style.Fill.BackgroundColor.SetColor(Color.LightGray);
                        ws.Cells[row, i + 1].Style.Border.BorderAround(ExcelBorderStyle.Thin);
                    }
                    row++;

                    // --- DỮ LIỆU CHI TIẾT (giống hệt style cũ) ---
                    int stt = 1;
                    int sumSKU = 0;
                    int sumSoLuong = 0;

                    foreach (var detail in details)
                    {
                        int index = details.IndexOf(detail); // lấy index để lấy isBuHang tương ứng
                        bool isBu = isBuHangList[index];

                        ws.Cells[row, 1].Value = stt++;
                        ws.Cells[row, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                        ws.Cells[row, 2].Value = detail.MaDonHang ?? "";
                        ws.Cells[row, 2].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                        ws.Cells[row, 3].Value = detail.TenSanPham ?? "";
                        ws.Cells[row, 3].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                        ws.Cells[row, 4].Value = detail.SKU;
                        if (int.TryParse(detail.SKU, out int skuValue)) sumSKU += skuValue;
                        ws.Cells[row, 4].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                        ws.Cells[row, 5].Value = detail.SoLuong ?? 0;
                        ws.Cells[row, 5].Style.Numberformat.Format = "#,##0";
                        ws.Cells[row, 5].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                        sumSoLuong += detail.SoLuong ?? 0;

                        ws.Cells[row, 6].Value = detail.DonViTinh ?? "Cái";
                        ws.Cells[row, 6].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                        ws.Cells[row, 7].Value = isBu ? "Có" : "Không";
                        ws.Cells[row, 7].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                        ws.Cells[row, 8].Value = detail.GhiChu ?? "";

                        // Border giống hệt code cũ (Top, Bottom, Left, Right cho toàn bộ dòng)
                        ws.Cells[row, 1, row, 8].Style.Border.Top.Style = ExcelBorderStyle.Thin;
                        ws.Cells[row, 1, row, 8].Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
                        ws.Cells[row, 1, row, 8].Style.Border.Left.Style = ExcelBorderStyle.Thin;
                        ws.Cells[row, 1, row, 8].Style.Border.Right.Style = ExcelBorderStyle.Thin;

                        row++;
                    }

                    // Dòng trống dưới bảng (giống cũ)
                    ws.Cells[row, 1].Value = "";
                    ws.Cells[row, 1, row, 8].Style.Border.Top.Style = ExcelBorderStyle.Thin;
                    ws.Cells[row, 1, row, 8].Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
                    ws.Cells[row, 1, row, 8].Style.Border.Left.Style = ExcelBorderStyle.Thin;
                    ws.Cells[row, 1, row, 8].Style.Border.Right.Style = ExcelBorderStyle.Thin;
                    row++;

                    // --- TỔNG CỘNG (giống cũ, mở rộng border sang 8 cột) ---
                    ws.Cells[row, 1, row, 3].Merge = true;
                    ws.Cells[row, 1].Value = "TỔNG CỘNG:";
                    ws.Cells[row, 1].Style.Font.Bold = true;
                    ws.Cells[row, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                    ws.Cells[row, 4].Value = sumSKU;
                    ws.Cells[row, 4].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                    ws.Cells[row, 5].Value = sumSoLuong;
                    ws.Cells[row, 5].Style.Numberformat.Format = "#,##0";
                    ws.Cells[row, 5].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                    ws.Cells[row, 6].Value = "Cái";
                    ws.Cells[row, 6].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                    ws.Cells[row, 1, row, 8].Style.Border.Top.Style = ExcelBorderStyle.Thin;
                    ws.Cells[row, 1, row, 8].Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
                    ws.Cells[row, 1, row, 8].Style.Border.Left.Style = ExcelBorderStyle.Thin;
                    ws.Cells[row, 1, row, 8].Style.Border.Right.Style = ExcelBorderStyle.Thin;
                    row++;

                    // --- TỔNG SỐ THÙNG (giống cũ) ---
                    ws.Cells[row, 1, row, 3].Merge = true;
                    ws.Cells[row, 1].Value = "TỔNG SỐ THÙNG ( KIỆN HÀNG )";
                    ws.Cells[row, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                    ws.Cells[row, 4, row, 5].Merge = true;
                    ws.Cells[row, 4].Value = soThung;
                    ws.Cells[row, 4].Style.Numberformat.Format = "#,##0";
                    ws.Cells[row, 4].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                    ws.Cells[row, 6].Value = "THÙNG";
                    ws.Cells[row, 6].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                    ws.Cells[row, 1, row, 8].Style.Border.BorderAround(ExcelBorderStyle.Thin);
                    ws.Cells[row, 1, row, 8].Style.Border.Top.Style = ExcelBorderStyle.Thin;
                    ws.Cells[row, 1, row, 8].Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
                    ws.Cells[row, 1, row, 8].Style.Border.Right.Style = ExcelBorderStyle.Thin;
                    row += 2;

                    // --- CHỮ KÝ (giống cũ, điều chỉnh merge cho 8 cột) ---
                    ws.Cells[row, 1, row, 3].Merge = true;
                    ws.Cells[row, 1].Value = "Đơn vị gia công";
                    ws.Cells[row, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                    ws.Cells[row, 4, row, 5].Merge = true;
                    ws.Cells[row, 4].Value = "Người vận chuyển";
                    ws.Cells[row, 4].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                    ws.Cells[row, 6, row, 8].Merge = true;
                    ws.Cells[row, 6].Value = "Người nhận hàng";
                    ws.Cells[row, 6].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    row++;

                    ws.Cells[row, 1, row, 3].Merge = true;
                    ws.Cells[row, 1].Value = "(Ký, họ tên)";
                    ws.Cells[row, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                    ws.Cells[row, 4, row, 5].Merge = true;
                    ws.Cells[row, 4].Value = "(Ký, họ tên)";
                    ws.Cells[row, 4].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                    ws.Cells[row, 6, row, 8].Merge = true;
                    ws.Cells[row, 6].Value = "(Ký, họ tên)";
                    ws.Cells[row, 6].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    row++;

                    ws.Cells[row, 1, row, 3].Merge = true;
                    ws.Cells[row, 1].Value = "Phước Thịnh";
                    ws.Cells[row, 1].Style.Font.Bold = true;
                    ws.Cells[row, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                    byte[] fileBytes = package.GetAsByteArray();

                    if (isExportExcel)
                    {
                        Directory.CreateDirectory(rootPath);
                        string safeCustomerName = string.Concat((order.KhachHang?.Ten ?? "KhachHang")
                            .Where(c => !Path.GetInvalidFileNameChars().Contains(c)));
                        if (string.IsNullOrEmpty(safeCustomerName)) safeCustomerName = "KhachHang";

                        string fileName = $"{prefix}_{safeCustomerName}_{DateTime.Now:dd-MM-yyyy}_{OrderId}.xlsx";
                        string filePath = Path.Combine(rootPath, fileName);
                        File.WriteAllBytes(filePath, fileBytes);

                        Process.Start(new ProcessStartInfo(filePath) { UseShellExecute = true });
                        MessageBox.Show($"Xuất Excel có bù hàng thành công: {filePath}", "Thông báo",
                                        MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        string tempFile = Path.Combine(Path.GetTempPath(),
                            $"{prefix}_{OrderId}_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");
                        File.WriteAllBytes(tempFile, fileBytes);

                        var excelApp = new Excel.Application();
                        excelApp.Visible = false;
                        Excel.Workbook workbook = excelApp.Workbooks.Open(tempFile);
                        Excel.Worksheet worksheet = workbook.Sheets[1] as Excel.Worksheet;

                        if (worksheet != null)
                        {
                            worksheet.PageSetup.PaperSize = Excel.XlPaperSize.xlPaperA4;
                            worksheet.PageSetup.Zoom = false;
                            worksheet.PageSetup.FitToPagesWide = 1;
                            worksheet.PageSetup.FitToPagesTall = false;

                            workbook.PrintOut();
                        }

                        workbook.Close(false);
                        excelApp.Quit();

                        System.Runtime.InteropServices.Marshal.ReleaseComObject(worksheet);
                        System.Runtime.InteropServices.Marshal.ReleaseComObject(workbook);
                        System.Runtime.InteropServices.Marshal.ReleaseComObject(excelApp);

                        MessageBox.Show($"Đã in hóa đơn có bù hàng cho đơn {order.Id}", "Thông báo",
                                        MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

}