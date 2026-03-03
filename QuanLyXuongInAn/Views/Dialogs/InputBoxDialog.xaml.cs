using System;
using System.Windows;

namespace QuanLyXuongInAn.Views.Dialogs
{
    public partial class InputBoxDialog : Window
    {
        public string InputValue { get; private set; } = "";

        public InputBoxDialog(string title = "Nhập thông tin", string prompt = "Nhập giá trị:", string defaultValue = "")
        {
            InitializeComponent();
            Title = title;
            txtInput.Text = defaultValue;
            // Có thể thêm TextBlock cho prompt nếu cần
        }

        private void BtnOk_Click(object sender, EventArgs e)
        {
            InputValue = txtInput.Text.Trim();
            if (string.IsNullOrEmpty(InputValue))
            {
                MessageBox.Show("Vui lòng nhập giá trị!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            DialogResult = true;
            Close();
        }

        private void BtnCancel_Click(object sender, EventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}