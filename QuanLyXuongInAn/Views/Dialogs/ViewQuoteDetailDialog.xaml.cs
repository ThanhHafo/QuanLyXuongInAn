using QuanLyXuongInAn.Models;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Linq;
using System.Windows;

namespace QuanLyXuongInAn.Views.Dialogs
{
    public partial class ViewQuoteDetailDialog : Window
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["DB"].ConnectionString;
        private readonly int quoteId;

        public ViewQuoteDetailDialog(int quoteId)
        {
            InitializeComponent();
            this.quoteId = quoteId;
            LoadQuoteData();
        }

        private void LoadQuoteData()
        {
            List<QuoteDetail> details = new List<QuoteDetail>();

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                // Load header (BaoGia + KhachHang)
                SqlCommand headerCmd = new SqlCommand(@"
                    SELECT bg.NgayTao, bg.GhiChu, kh.Ten
                    FROM BaoGia bg
                    LEFT JOIN KhachHang kh ON bg.IdKhachHang = kh.Id
                    WHERE bg.Id = @Id", conn);
                headerCmd.Parameters.AddWithValue("@Id", quoteId);

                SqlDataReader headerReader = headerCmd.ExecuteReader();
                if (headerReader.Read())
                {
                    tbKhachHang.Text = headerReader.IsDBNull(2) ? "Không rõ" : headerReader.GetString(2);
                    tbNgayTao.Text = headerReader.GetDateTime(0).ToString("dd/MM/yyyy");
                    tbGhiChu.Text = headerReader.IsDBNull(1) ? "Không có ghi chú" : headerReader.GetString(1);
                }
                headerReader.Close();

                // Load chi tiết
                SqlCommand detailCmd = new SqlCommand(@"
                    SELECT Item, MaVatTu, QuyCach, GiaMoi, NgayCapNhat, TrangThai, DaNhapMISA, GhiChu
                    FROM ChiTietBaoGia
                    WHERE IdBaoGia = @IdBaoGia
                    ORDER BY Id", conn); // ORDER BY Id để giữ thứ tự nhập
                detailCmd.Parameters.AddWithValue("@IdBaoGia", quoteId);

                SqlDataReader detailReader = detailCmd.ExecuteReader();
                int stt = 1;
                while (detailReader.Read())
                {
                    details.Add(new QuoteDetail
                    {
                        STT = stt++,
                        Item = detailReader.IsDBNull(0) ? string.Empty : detailReader.GetString(0),
                        MaVatTu = detailReader.IsDBNull(1) ? string.Empty : detailReader.GetString(1),
                        QuyCach = detailReader.IsDBNull(2) ? string.Empty : detailReader.GetString(2),
                        GiaMoi = detailReader.IsDBNull(3) ? (decimal?)null : detailReader.GetDecimal(3),
                        NgayCapNhat = detailReader.IsDBNull(4) ? (DateTime?)null : detailReader.GetDateTime(4),
                        TrangThai = detailReader.IsDBNull(5) ? string.Empty : detailReader.GetString(5),
                        DaNhapMISA = detailReader.IsDBNull(6) ? string.Empty : detailReader.GetString(6),
                        GhiChu = detailReader.IsDBNull(7) ? string.Empty : detailReader.GetString(7)
                    });
                }
            }

            // Bind DataGrid
            dgQuoteDetails.ItemsSource = details;

            // Footer
            txtTotalItems.Text = details.Count.ToString();
            tbSoItem.Text = details.Count.ToString();
        }
    }
}