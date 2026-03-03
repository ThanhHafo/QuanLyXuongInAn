using QuanLyXuongInAn.Models;
using System.Windows;
using System.Windows.Controls;

namespace QuanLyXuongInAn.Views.Dialogs
{
    public partial class EditMaterialDialog : Window
    {
        public Material Material { get; private set; }

        public EditMaterialDialog(Material material)
        {
            InitializeComponent();
            Material = material;
            txtTenSanPham.Text = material.TenSanPham;
            // Find and select the matching unit in ComboBox
            int selectedIndex = -1;
            for (int i = 0; i < cbDonVi.Items.Count; i++)
            {
                if ((cbDonVi.Items[i] as ComboBoxItem)?.Content.ToString() == material.DonVi)
                {
                    selectedIndex = i;
                    break;
                }
            }
            cbDonVi.SelectedIndex = selectedIndex >= 0 ? selectedIndex : 0;
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtTenSanPham.Text))
            {
                MessageBox.Show("Vui lòng nhập tên sản phẩm", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            Material.TenSanPham = txtTenSanPham.Text;
            Material.DonVi = (cbDonVi.SelectedItem as ComboBoxItem)?.Content.ToString();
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