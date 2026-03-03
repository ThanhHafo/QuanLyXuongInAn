using QuanLyXuongInAn.Models;
using System.Windows;

namespace QuanLyXuongInAn.Views
{
    public partial class EditEmployeeWindow : Window
    {
        private Employee _employee;

        public EditEmployeeWindow(Employee employee)
        {
            InitializeComponent();
            _employee = employee;
            txtTen.Text = employee.Ten;
            txtSDT.Text = employee.SoDienThoai;
            txtNamSinh.Text = employee.NamSinh.ToString();
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtTen.Text))
            {
                MessageBox.Show("Tên nhân viên không được để trống.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (!int.TryParse(txtNamSinh.Text, out int namSinh) || namSinh < 1900 || namSinh > System.DateTime.Now.Year)
            {
                MessageBox.Show("Năm sinh không hợp lệ. Vui lòng nhập một số từ 1900 đến năm hiện tại.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            _employee.Ten = txtTen.Text;
            _employee.SoDienThoai = txtSDT.Text;
            _employee.NamSinh = namSinh;
            DialogResult = true;
            Close();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}