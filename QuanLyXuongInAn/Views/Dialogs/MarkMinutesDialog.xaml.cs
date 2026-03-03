using System.Windows;

namespace QuanLyXuongInAn.Views.Dialogs
{
    public partial class MarkMinutesDialog : Window
    {
        public int Minutes { get; private set; }
        public string Message { get; }

        public MarkMinutesDialog(string message, int currentMinutes = 0)
        {
            InitializeComponent();
            DataContext = this;
            Message = message;
            txtMinutes.Text = currentMinutes > 0 ? currentMinutes.ToString() : "";
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            if (int.TryParse(txtMinutes.Text, out int mins) && mins > 0)
            {
                Minutes = mins;
                DialogResult = true;
                Close();
            }
            else
            {
                MessageBox.Show("Vui lòng nhập số phút hợp lệ!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}