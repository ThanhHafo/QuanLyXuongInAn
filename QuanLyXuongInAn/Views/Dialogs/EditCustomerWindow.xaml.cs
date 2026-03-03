using System.Windows;
using QuanLyXuongInAn.Models;

namespace QuanLyXuongInAn.Views
{
    public partial class EditCustomerWindow : Window
    {
        private Customer customer;

        public EditCustomerWindow(Customer customer)
        {
            InitializeComponent();
            this.customer = customer;

            // Gán dữ liệu ban đầu
            txtTen.Text = customer.Ten;
            txtDiaChi.Text = customer.DiaChi;
            txtSDT.Text = customer.SoDienThoai;
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            // Cập nhật giá trị vào object
            customer.Ten = txtTen.Text;
            customer.DiaChi = txtDiaChi.Text;
            customer.SoDienThoai = txtSDT.Text;

            DialogResult = true; // Để báo cho cửa sổ gọi biết là "OK"
            Close();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
