using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace QuanLyXuongInAn.Views.Dialogs
{
    public partial class NewFolderDialog : Window
    {
        public string FolderName { get; private set; }
        public string DialogTitle { get; private set; }
        public string InstructionText { get; private set; }

        public NewFolderDialog(string initialName = "", string dialogTitle = "Tạo thư mục mới", string instructionText = "Nhập tên thư mục:")
        {
            InitializeComponent();
            DialogTitle = dialogTitle;
            InstructionText = instructionText;
            txtFolderName.Text = initialName; // Đặt tên ban đầu (nếu có)
            txtFolderName.Focus();
            txtFolderName.SelectAll(); // Chọn toàn bộ văn bản để dễ chỉnh sửa
            DataContext = this; // Set DataContext for XAML bindings
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            FolderName = txtFolderName.Text.Trim();
            DialogResult = true;
            Close();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void TxtFolderName_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                BtnOk_Click(sender, e);
            }
            else if (e.Key == Key.Escape)
            {
                BtnCancel_Click(sender, e);
            }
        }
    }
}
