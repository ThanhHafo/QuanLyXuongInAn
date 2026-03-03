using System;
using System.ComponentModel;
using System.Configuration;
using System.Data.SqlClient;
using System.Windows;

namespace QuanLyXuongInAn.Views.Dialogs
{
    public partial class AddSalaryDialog : Window, INotifyPropertyChanged
    {
        private decimal _luongCoBan;
        private DateTime _ngayApDung;
        private string _title;
        private readonly int _idNhanVien;
        public bool IsEditMode { get; private set; }
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["DB"].ConnectionString;

        public decimal LuongCoBan
        {
            get => _luongCoBan;
            set
            {
                _luongCoBan = value;
                OnPropertyChanged(nameof(LuongCoBan));
            }
        }

        public DateTime NgayApDung
        {
            get => _ngayApDung;
            set
            {
                _ngayApDung = value;
                OnPropertyChanged(nameof(NgayApDung));
            }
        }

        public string Titles
        {
            get => _title;
            set
            {
                _title = value;
                OnPropertyChanged(nameof(Titles));
            }
        }

        public AddSalaryDialog(int idNhanVien, string employeeName)
        {
            InitializeComponent();
            DataContext = this;
            _idNhanVien = idNhanVien;

            // Query the most recent salary record for the employee
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand(
                    "SELECT TOP 1 LuongCoBan, NgayApDung FROM LuongNhanVien WHERE IdNhanVien = @IdNhanVien ORDER BY NgayApDung DESC", conn);
                cmd.Parameters.AddWithValue("@IdNhanVien", idNhanVien);
                SqlDataReader reader = cmd.ExecuteReader();

                if (reader.Read())
                {
                    // Existing salary record found
                    IsEditMode = true;
                    LuongCoBan = Convert.ToInt32(reader.GetDecimal(0));
                    NgayApDung = reader.GetDateTime(1);
                    Titles = $"Chỉnh sửa lương cho {employeeName}";
                }
                else
                {
                    // No existing salary record
                    IsEditMode = false;
                    LuongCoBan = 0;
                    NgayApDung = DateTime.Today;
                    Titles = $"Thêm lương cho {employeeName}";
                }
                reader.Close();
            }
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            if (decimal.TryParse(txtLuongCoBan.Text, out decimal luong) && luong > 0)
            {
                if (dpNgayApDung.SelectedDate.HasValue)
                {
                    DateTime selectedDate = dpNgayApDung.SelectedDate.Value;

                    // Hợp lệ → lưu dữ liệu
                    LuongCoBan = luong;
                    NgayApDung = selectedDate;
                    DialogResult = true;
                    Close();
                }
                else
                {
                    MessageBox.Show("Vui lòng chọn ngày áp dụng!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            else
            {
                MessageBox.Show("Lương cơ bản phải là số dương!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}