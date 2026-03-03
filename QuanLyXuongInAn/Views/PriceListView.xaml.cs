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
using System.Windows.Media;   // Đảm bảo có dòng này để dùng VisualTreeHelper

namespace QuanLyXuongInAn.Views
{
    public partial class PriceList : UserControl
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["DB"].ConnectionString;
        private List<Quote> quotes = new List<Quote>();
        private List<Customer> allCustomers = new List<Customer>();

        public PriceList()
        {
            InitializeComponent();
            LoadCustomers();
            LoadQuotes();
        }

        private void LoadCustomers()
        {
            allCustomers.Clear();
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand("SELECT Id, Ten FROM KhachHang", conn);
                SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    allCustomers.Add(new Customer
                    {
                        Id = reader.GetInt32(0),
                        Ten = reader.GetString(1)
                    });
                }
            }
        }

        private void LoadQuotes()
        {
            quotes.Clear();
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand(@"
                    SELECT bg.Id, bg.IdKhachHang, bg.NgayTao, bg.GhiChu, kh.Ten,
                           (SELECT COUNT(*) FROM ChiTietBaoGia ct WHERE ct.IdBaoGia = bg.Id) AS SoItem
                    FROM BaoGia bg
                    LEFT JOIN KhachHang kh ON bg.IdKhachHang = kh.Id
                    ORDER BY bg.NgayTao DESC", conn);

                SqlDataReader reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    quotes.Add(new Quote
                    {
                        Id = reader.GetInt32(0),
                        IdKhachHang = reader.GetInt32(1),
                        NgayTao = reader.GetDateTime(2),
                        GhiChu = reader.IsDBNull(3) ? string.Empty : reader.GetString(3),
                        KhachHang = allCustomers.FirstOrDefault(c => c.Id == reader.GetInt32(1)) ?? new Customer { Ten = "Không rõ" },
                        SoItem = reader.GetInt32(5)
                    });
                }
            }
            ApplyFilters();
            UpdateTotal();
        }

        private void ApplyFilters()
        {
            var filtered = quotes.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(txtSearch?.Text))
            {
                string keyword = txtSearch.Text.ToLower();
                filtered = filtered.Where(q =>
                    q.Id.ToString().Contains(keyword) ||
                    (q.KhachHang?.Ten?.ToLower().Contains(keyword) ?? false));
            }

            dgBaoGia.ItemsSource = filtered.ToList();
        }

        private void UpdateTotal()
        {
            txtTotalQuotes.Text = dgBaoGia.Items.Count.ToString();
        }

        private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e) => ApplyFilters();

        private void DgBaoGia_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            dgBaoGia.ContextMenu.IsEnabled = dgBaoGia.SelectedItem != null;
        }

        private void DgBaoGia_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            // Sử dụng helper đã có sẵn từ OrdersView.cs (hoặc file riêng)
            var row = UIElementHelper.FindVisualParent<DataGridRow>((DependencyObject)e.OriginalSource);
            if (row != null)
            {
                row.IsSelected = true;
                e.Handled = true;
            }
        }

        // ====================== Các nút / menu ======================

        private void BtnThemBaoGia_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new AddQuoteDialog(allCustomers);
            if (dialog.ShowDialog() == true)
            {
                LoadQuotes();
                string tenKH = allCustomers.FirstOrDefault(c => c.Id == dialog.CreatedQuote.IdKhachHang)?.Ten ?? "khách hàng không rõ";
                LogToHistory($"Đã thêm bảng báo giá mới (ID={dialog.CreatedQuote.Id}) cho công ty {tenKH}");
            }
        }

        private void MenuViewDetail_Click(object sender, RoutedEventArgs e)
        {
            if (dgBaoGia.SelectedItem is Quote selectedQuote)
            {
                var dialog = new ViewQuoteDetailDialog(selectedQuote.Id);
                dialog.ShowDialog(); // hoặc dialog.ShowDialog() == true nếu cần refresh
                                     // Nếu muốn refresh sau khi xem (trong trường hợp có edit ở dialog khác), gọi LoadQuotes();
            }
        }

        private void MenuEdit_Click(object sender, RoutedEventArgs e)
        {
            if (dgBaoGia.SelectedItem is Quote selectedQuote)
            {
                var dialog = new EditQuoteDialog(selectedQuote.Id, allCustomers);
                if (dialog.ShowDialog() == true)
                {
                    LoadQuotes();
                    string tenKH = allCustomers.FirstOrDefault(c => c.Id == selectedQuote.IdKhachHang)?.Ten ?? "khách hàng không rõ";
                    LogToHistory($"Đã sửa bảng báo giá ID {selectedQuote.Id} cho công ty {tenKH}");
                }
            }
        }

        private void MenuDelete_Click(object sender, RoutedEventArgs e)
        {
            if (dgBaoGia.SelectedItem is Quote selectedQuote)
            {
                var result = MessageBox.Show($"Bạn có chắc chắn muốn xóa bảng báo giá ID {selectedQuote.Id} của {selectedQuote.KhachHang.Ten}?\nTất cả chi tiết sẽ bị xóa.",
                                            "Xác nhận xóa", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (result == MessageBoxResult.Yes)
                {
                    using (SqlConnection conn = new SqlConnection(connectionString))
                    {
                        conn.Open();
                        SqlCommand cmd = new SqlCommand("DELETE FROM BaoGia WHERE Id = @Id", conn);
                        cmd.Parameters.AddWithValue("@Id", selectedQuote.Id);
                        cmd.ExecuteNonQuery();
                    }
                    LoadQuotes();
                    LogToHistory($"Đã xóa bảng báo giá ID {selectedQuote.Id}");
                }
            }
        }

        private void LogToHistory(string noiDung)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand("INSERT INTO LichSu (NoiDung) VALUES (@NoiDung)", conn);
                cmd.Parameters.AddWithValue("@NoiDung", noiDung);
                cmd.ExecuteNonQuery();
            }
        }
    }
}