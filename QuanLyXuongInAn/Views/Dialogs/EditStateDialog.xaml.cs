using QuanLyXuongInAn.Models;
using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace QuanLyXuongInAn.Views.Dialogs
{
    public partial class EditStateDialog : Window
    {
        private string connectionString = ConfigurationManager.ConnectionStrings["DB"].ConnectionString;
        private int _orderId;

        public EditStateDialog(int orderId)
        {
            InitializeComponent();
            _orderId = orderId;
            LoadCurrentState();
            cbTinhTrang.SelectedIndex = 0; // Default to "Đang xử lý"
        }

        private void LoadCurrentState()
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand(
                    "SELECT TinhTrang FROM DonHang WHERE Id = @Id", conn);
                cmd.Parameters.AddWithValue("@Id", _orderId);
                string currentState = cmd.ExecuteScalar() as string ?? "Đang xử lý";
                tbCurrentState.Text = currentState;
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            string newState = (cbTinhTrang.SelectedItem as ComboBoxItem)?.Content.ToString();
            DateTime? completionDate = null;

            if (newState == "Đã hoàn thành")
            {
                completionDate = DateTime.Now; // Set NgayHoanThanh when completed
            }

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                using (SqlTransaction tran = conn.BeginTransaction())
                {
                    try
                    {
                        string currentState = tbCurrentState.Text; // Lấy trạng thái hiện tại

                        // Nếu chuyển từ "Giao thiếu" sang "Đã hoàn thành", đánh dấu DaHoanThanh = 1 (không xóa)
                        if (currentState == "Giao thiếu" && newState == "Đã hoàn thành")
                        {
                            SqlCommand updateCmd = new SqlCommand(
                                "UPDATE GiaoThieu SET DaHoanThanh = 1 WHERE IdDonHang = @IdDonHang", conn, tran);
                            updateCmd.Parameters.AddWithValue("@IdDonHang", _orderId);
                            int rowsAffected = updateCmd.ExecuteNonQuery();
                            if (rowsAffected > 0)
                            {
                                // Log riêng cho việc đánh dấu hoàn thành giao thiếu
                                SqlCommand logPartialCmd = new SqlCommand(
                                    @"INSERT INTO LichSu (NoiDung) 
                                      VALUES (@NoiDung)", conn, tran);
                                logPartialCmd.Parameters.AddWithValue("@NoiDung",
                                    $"Đã đánh dấu hoàn thành {rowsAffected} sản phẩm giao thiếu cho đơn hàng ID={_orderId}");
                                logPartialCmd.ExecuteNonQuery();
                            }
                        }

                        // Nếu chọn "Giao thiếu", mở dialog chọn chi tiết thiếu
                        if (newState == "Giao thiếu")
                        {
                            var partialDialog = new PartialDeliveryDialog(_orderId);
                            if (partialDialog.ShowDialog() != true)
                            {
                                return; // Hủy nếu không chọn chi tiết
                            }
                            // Nếu OK, insert chi tiết thiếu (partialDialog sẽ tự insert trong dialog)
                        }

                        // 1. Cập nhật trạng thái đơn hàng
                        SqlCommand cmd = new SqlCommand(
                            @"UPDATE DonHang 
                      SET TinhTrang = @TinhTrang, NgayHoanThanh = @NgayHoanThanh 
                      WHERE Id = @Id", conn, tran);
                        cmd.Parameters.AddWithValue("@Id", _orderId);
                        cmd.Parameters.AddWithValue("@TinhTrang", newState);
                        cmd.Parameters.AddWithValue("@NgayHoanThanh", (object)completionDate ?? DBNull.Value);
                        cmd.ExecuteNonQuery();

                        // 2. Lấy tên khách hàng để log
                        SqlCommand getCustomerCmd = new SqlCommand(
                            @"SELECT kh.Ten 
                      FROM DonHang dh 
                      LEFT JOIN KhachHang kh ON dh.IdKhachHang = kh.Id 
                      WHERE dh.Id = @Id", conn, tran);
                        getCustomerCmd.Parameters.AddWithValue("@Id", _orderId);
                        string khachHangTen = getCustomerCmd.ExecuteScalar() as string ?? "khách hàng không rõ";

                        // 3. Thêm vào bảng lịch sử
                        SqlCommand logCmd = new SqlCommand(
                            @"INSERT INTO LichSu (NoiDung) 
                      VALUES (@NoiDung)", conn, tran);
                        logCmd.Parameters.AddWithValue("@NoiDung",
                            $"Đơn hàng (ID={_orderId}) của công ty {khachHangTen} đã được cập nhật trạng thái thành '{newState}'");
                        logCmd.ExecuteNonQuery();

                        tran.Commit();

                        MessageBox.Show("Cập nhật trạng thái đơn hàng thành công!", "Thông báo",
                                        MessageBoxButton.OK, MessageBoxImage.Information);
                        DialogResult = true;
                        Close();
                    }
                    catch (Exception ex)
                    {
                        tran.Rollback();
                        MessageBox.Show("Lỗi khi cập nhật trạng thái: " + ex.Message,
                                        "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
        }
    }
}