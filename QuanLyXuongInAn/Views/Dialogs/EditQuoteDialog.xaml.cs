using QuanLyXuongInAn.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Configuration;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace QuanLyXuongInAn.Views.Dialogs
{
    public partial class EditQuoteDialog : Window
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["DB"].ConnectionString;
        private readonly List<Customer> customers;
        private readonly ObservableCollection<QuoteDetail> _details;
        private readonly int _quoteId;

        public EditQuoteDialog(int quoteId, List<Customer> customers)
        {
            InitializeComponent();
            this.customers = customers;
            cbKhachHang.ItemsSource = customers;
            _quoteId = quoteId;
            _details = new ObservableCollection<QuoteDetail>();
            dgQuoteDetails.ItemsSource = _details;
            dgQuoteDetails.PreviewKeyDown += DgQuoteDetails_PreviewKeyDown;
            LoadQuoteData();
        }

        private void LoadQuoteData()
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                // Load header
                var cmdHeader = new SqlCommand("SELECT IdKhachHang, NgayTao, GhiChu FROM BaoGia WHERE Id = @Id", conn);
                cmdHeader.Parameters.AddWithValue("@Id", _quoteId);
                using (var reader = cmdHeader.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        cbKhachHang.SelectedValue = reader.GetInt32(0);
                        dpNgayTao.SelectedDate = reader.GetDateTime(1);
                        txtGhiChu.Text = reader.IsDBNull(2) ? "" : reader.GetString(2);
                    }
                }

                // Load details
                var cmdDetails = new SqlCommand(@"
                    SELECT Item, MaVatTu, QuyCach, GiaMoi, NgayCapNhat, TrangThai, DaNhapMISA, GhiChu 
                    FROM ChiTietBaoGia 
                    WHERE IdBaoGia = @Id 
                    ORDER BY Id", conn); // hoặc ORDER BY STT nếu có cột STT
                cmdDetails.Parameters.AddWithValue("@Id", _quoteId);
                using (var reader = cmdDetails.ExecuteReader())
                {
                    int stt = 1;
                    while (reader.Read())
                    {
                        _details.Add(new QuoteDetail
                        {
                            STT = stt++,
                            Item = reader.IsDBNull(0) ? "" : reader.GetString(0),
                            MaVatTu = reader.IsDBNull(1) ? "" : reader.GetString(1),
                            QuyCach = reader.IsDBNull(2) ? "" : reader.GetString(2),
                            GiaMoi = reader.IsDBNull(3) ? (decimal?)null : reader.GetDecimal(3),
                            NgayCapNhat = reader.IsDBNull(4) ? null : (DateTime?)reader.GetDateTime(4),
                            TrangThai = reader.IsDBNull(5) ? "" : reader.GetString(5),
                            DaNhapMISA = reader.IsDBNull(6) ? "" : reader.GetString(6),
                            GhiChu = reader.IsDBNull(7) ? "" : reader.GetString(7)
                        });
                    }
                }

                // Thêm một số dòng trống để dễ paste
                for (int i = 0; i < 100; i++)
                {
                    _details.Add(new QuoteDetail { STT = _details.Count + 1 });
                }
            }
            UpdateTotalItems();
        }

        private void UpdateTotalItems()
        {
            int count = _details.Count(d => !string.IsNullOrWhiteSpace(d.Item));
            txtTotalItems.Text = count.ToString("N0");
        }

        private void BtnClear_Click(object sender, RoutedEventArgs e)
        {
            _details.Clear();
            for (int i = 1; i <= 200; i++)
            {
                _details.Add(new QuoteDetail { STT = i });
            }
            UpdateTotalItems();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateInput()) return;

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                var transaction = conn.BeginTransaction();
                try
                {
                    // Update header
                    var cmdHeader = new SqlCommand(@"
                        UPDATE BaoGia 
                        SET IdKhachHang = @IdKhachHang,
                            NgayTao = @NgayTao,
                            GhiChu = @GhiChu
                        WHERE Id = @Id", conn, transaction);

                    cmdHeader.Parameters.AddWithValue("@Id", _quoteId);
                    cmdHeader.Parameters.AddWithValue("@IdKhachHang", cbKhachHang.SelectedValue);
                    cmdHeader.Parameters.AddWithValue("@NgayTao", dpNgayTao.SelectedDate);
                    cmdHeader.Parameters.AddWithValue("@GhiChu", txtGhiChu.Text ?? (object)DBNull.Value);
                    cmdHeader.ExecuteNonQuery();


                    // Delete old details
                    var cmdDelete = new SqlCommand("DELETE FROM ChiTietBaoGia WHERE IdBaoGia = @Id", conn, transaction);
                    cmdDelete.Parameters.AddWithValue("@Id", _quoteId);
                    cmdDelete.ExecuteNonQuery();

                    // Insert new details
                    int stt = 1;
                    foreach (var d in _details.Where(x => !string.IsNullOrWhiteSpace(x.Item)))
                    {
                        var cmdInsert = new SqlCommand(@"
                            INSERT INTO ChiTietBaoGia 
                            (IdBaoGia, Item, MaVatTu, QuyCach, GiaMoi, NgayCapNhat, TrangThai, DaNhapMISA, GhiChu)
                            VALUES 
                            (@IdBaoGia, @Item, @MaVatTu, @QuyCach, @GiaMoi, @NgayCapNhat, @TrangThai, @DaNhapMISA, @GhiChu)", conn, transaction);

                        cmdInsert.Parameters.AddWithValue("@IdBaoGia", _quoteId);
                        cmdInsert.Parameters.AddWithValue("@Item", d.Item ?? (object)DBNull.Value);
                        cmdInsert.Parameters.AddWithValue("@MaVatTu", d.MaVatTu ?? (object)DBNull.Value);
                        cmdInsert.Parameters.AddWithValue("@QuyCach", d.QuyCach ?? (object)DBNull.Value);
                        cmdInsert.Parameters.AddWithValue("@GiaMoi", d.GiaMoi ?? (object)DBNull.Value);
                        cmdInsert.Parameters.AddWithValue("@NgayCapNhat", d.NgayCapNhat ?? (object)DBNull.Value);
                        cmdInsert.Parameters.AddWithValue("@TrangThai", d.TrangThai ?? (object)DBNull.Value);
                        cmdInsert.Parameters.AddWithValue("@DaNhapMISA", d.DaNhapMISA ?? (object)DBNull.Value);
                        cmdInsert.Parameters.AddWithValue("@GhiChu", d.GhiChu ?? (object)DBNull.Value);
                        cmdInsert.ExecuteNonQuery();
                        stt++;
                    }

                    transaction.Commit();
                    MessageBox.Show("Cập nhật bảng báo giá thành công!", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                    DialogResult = true;
                    Close();
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    MessageBox.Show($"Lỗi khi cập nhật: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private bool ValidateInput()
        {
            if (cbKhachHang.SelectedValue == null)
            {
                MessageBox.Show("Vui lòng chọn khách hàng.");
                return false;
            }
            if (dpNgayTao.SelectedDate == null)
            {
                MessageBox.Show("Vui lòng chọn ngày tạo.");
                return false;
            }
            if (!_details.Any(d => !string.IsNullOrWhiteSpace(d.Item)))
            {
                MessageBox.Show("Bảng báo giá phải có ít nhất một item hợp lệ.");
                return false;
            }
            return true;
        }

        private void DgQuoteDetails_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.V && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            {
                e.Handled = true;
                PasteFromClipboard();
            }
            else if (e.Key == Key.Delete)
            {
                e.Handled = true;
                var selected = dgQuoteDetails.SelectedItems.Cast<QuoteDetail>().ToList();
                foreach (var item in selected)
                    _details.Remove(item);
                RenumberSTT();
                UpdateTotalItems();
            }
        }

        private void PasteFromClipboard()
        {
            string text = Clipboard.GetText();
            if (string.IsNullOrEmpty(text)) return;

            string[] rows = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            int startRow = dgQuoteDetails.SelectedIndex >= 0 ? dgQuoteDetails.SelectedIndex : _details.Count(d => !string.IsNullOrWhiteSpace(d.Item));

            for (int i = 0; i < rows.Length && (startRow + i) < _details.Count; i++)
            {
                string[] cols = rows[i].Split('\t');
                if (cols.Length < 8) continue;

                var detail = _details[startRow + i];
                detail.Item = cols[0].Trim();
                detail.MaVatTu = cols[1].Trim();
                detail.QuyCach = cols[2].Trim();

                string giaStr = cols[3].Replace(",", "").Replace(".", "").Trim();
                if (decimal.TryParse(giaStr, out decimal gia))
                    detail.GiaMoi = gia;

                if (DateTime.TryParseExact(cols[4].Trim(), "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime ngay))
                    detail.NgayCapNhat = ngay;

                detail.TrangThai = cols[5].Trim();
                detail.DaNhapMISA = cols[6].Trim();
                detail.GhiChu = cols[7].Trim();
            }

            RenumberSTT();
            UpdateTotalItems();
        }

        private void DeleteRow_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is QuoteDetail detail)
            {
                _details.Remove(detail);
                RenumberSTT();
                UpdateTotalItems();
            }
        }

        private void RenumberSTT()
        {
            for (int i = 0; i < _details.Count; i++)
                _details[i].STT = i + 1;
        }
    }
}