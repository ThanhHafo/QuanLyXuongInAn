using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;
using QuanLyXuongInAn.Models;

namespace QuanLyXuongInAn.Views.Dialogs
{
    public partial class SalaryHistoryDialog : Window
    {
        private string connectionString = ConfigurationManager.ConnectionStrings["DB"].ConnectionString;
        private int _idNhanVien;
        private string _tenNhanVien;
        private List<SalaryRecord> _salaryRecords = new List<SalaryRecord>();

        public SalaryHistoryDialog(int idNhanVien, string tenNhanVien)
        {
            InitializeComponent();
            _idNhanVien = idNhanVien;
            _tenNhanVien = tenNhanVien;
            txtEmployeeInfo.Text = $"Lịch sử lương - {_tenNhanVien}";
            LoadSalaryHistory();
        }

        private void LoadSalaryHistory()
        {
            _salaryRecords.Clear();
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand(
                    "SELECT Id, LuongCoBan, NgayApDung FROM LuongNhanVien WHERE IdNhanVien = @IdNhanVien ORDER BY NgayApDung DESC", conn);
                cmd.Parameters.AddWithValue("@IdNhanVien", _idNhanVien);
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        _salaryRecords.Add(new SalaryRecord
                        {
                            Id = reader.GetInt32(0),
                            LuongCoBan = reader.GetDecimal(1),
                            NgayApDung = reader.GetDateTime(2)
                        });
                    }
                }
            }
            dgSalaryHistory.ItemsSource = _salaryRecords;
        }

        private void MenuDeleteSalary_Click(object sender, RoutedEventArgs e)
        {
            if (dgSalaryHistory.SelectedItem is SalaryRecord selected)
            {
                var result = MessageBox.Show(
                    $"Bạn có chắc muốn xóa mức lương {selected.LuongCoBan:N0} VND/giờ áp dụng từ ngày {selected.NgayApDung:dd/MM/yyyy} không?\n\nLưu ý: Việc xóa này sẽ ảnh hưởng đến tính toán lương lịch sử!",
                    "Xác nhận xóa",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    DeleteSalaryRecord(selected.Id);
                }
            }
        }

        private void DeleteSalaryRecord(int id)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    SqlCommand cmd = new SqlCommand("DELETE FROM LuongNhanVien WHERE Id = @Id", conn);
                    cmd.Parameters.AddWithValue("@Id", id);
                    cmd.ExecuteNonQuery();

                    // Log to history directly
                    SqlCommand logCmd = new SqlCommand(
                        "INSERT INTO LichSu (NoiDung, NgayGhi) VALUES (@NoiDung, GETDATE())", conn);
                    logCmd.Parameters.AddWithValue("@NoiDung", $"Xóa mức lương Id={id} cho nhân viên {_tenNhanVien} (IdNhanVien={_idNhanVien})");
                    logCmd.ExecuteNonQuery();
                }
                MessageBox.Show("Đã xóa mức lương thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                LoadSalaryHistory();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi xóa: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }

    // Model for salary record
    public class SalaryRecord
    {
        public int Id { get; set; }
        public decimal LuongCoBan { get; set; }
        public DateTime NgayApDung { get; set; }
    }
}