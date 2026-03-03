using QuanLyXuongInAn.Models;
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
    /// <summary>
    /// Interaction logic for SelectBuHangDialog.xaml
    /// </summary>
    public partial class SelectBuHangDialog : Window
    {
        public List<bool> SelectedBuHang { get; private set; }

        public SelectBuHangDialog(List<OrderDetail> details)
        {
            InitializeComponent();

            var viewModels = details.Select(d => new BuHangViewModel
            {
                STT = d.STT,
                MaDonHang = d.MaDonHang,
                TenSanPham = d.TenSanPham,
                SKU = d.SKU,
                SoLuong = d.SoLuong,
                DonViTinh = d.DonViTinh ?? "Cái",
                GhiChu = d.GhiChu,
                IsBuHang = false
            }).ToList();

            dgDetails.ItemsSource = viewModels;
        }

        private void BtnOK_Click(object sender, RoutedEventArgs e)
        {
            var viewModels = (List<BuHangViewModel>)dgDetails.ItemsSource;
            SelectedBuHang = viewModels.Select(vm => vm.IsBuHang).ToList();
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
