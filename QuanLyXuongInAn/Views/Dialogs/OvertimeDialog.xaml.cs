using System;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace QuanLyXuongInAn.Views.Dialogs
{
    public partial class OvertimeDialog : Window, INotifyPropertyChanged
    {
        private decimal _soGio;
        private decimal _heSo;
        private string _ghiChu;

        public decimal SoGio
        {
            get => _soGio;
            set
            {
                _soGio = value;
                OnPropertyChanged(nameof(SoGio));
            }
        }

        public decimal HeSo
        {
            get => _heSo;
            set
            {
                _heSo = value;
                OnPropertyChanged(nameof(HeSo));
            }
        }

        public string GhiChu
        {
            get => _ghiChu;
            set
            {
                _ghiChu = value;
                OnPropertyChanged(nameof(GhiChu));
            }
        }

        public OvertimeDialog(decimal defaultSoGio, decimal defaultHeSo, string defaultGhiChu)
        {
            // Đặt Culture thành vi-VN (hoặc Culture phù hợp)
            System.Threading.Thread.CurrentThread.CurrentCulture = new CultureInfo("vi-VN");
            System.Threading.Thread.CurrentThread.CurrentUICulture = new CultureInfo("vi-VN");

            InitializeComponent();
            DataContext = this;
            SoGio = defaultSoGio;
            HeSo = defaultHeSo;
            GhiChu = defaultGhiChu;

            // Định dạng giá trị mặc định
            txtSoGio.Text = defaultSoGio.ToString("N2", CultureInfo.CurrentCulture);
            txtHeSo.Text = defaultHeSo.ToString("N2", CultureInfo.CurrentCulture);
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            // Log để debug
            Console.WriteLine($"txtSoGio.Text={txtSoGio.Text}, txtHeSo.Text={txtHeSo.Text}");

            if (decimal.TryParse(txtSoGio.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal soGio) &&
                decimal.TryParse(txtHeSo.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal heSo))
            {
                if (soGio >= 0 && soGio <= 999.99m && heSo >= 1 && heSo <= 9.99m)
                {
                    SoGio = soGio;
                    HeSo = heSo;
                    GhiChu = txtGhiChu.Text;
                    DialogResult = true;
                    Close();
                }
                else
                {
                    MessageBox.Show("Dữ liệu không hợp lệ! Số giờ phải từ 0-999.99, hệ số từ 1-9.99.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            else
            {
                MessageBox.Show("Dữ liệu không hợp lệ! Vui lòng kiểm tra số giờ và hệ số.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void TextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            // Cho phép số, dấu chấm, dấu phẩy và dấu trừ
            if (!IsTextAllowed(e.Text))
            {
                e.Handled = true;
            }
        }

        private bool IsTextAllowed(string text)
        {
            return text.All(c => char.IsDigit(c) || c == '.' || c == ',' || c == '-');
        }

        private void TextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            var textBox = sender as TextBox;
            if (textBox != null)
            {
                // Thay dấu phẩy thành dấu chấm (hoặc ngược lại tùy Culture)
                string text = textBox.Text.Replace(",", ".");
                textBox.Text = text;
                textBox.CaretIndex = text.Length;
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}