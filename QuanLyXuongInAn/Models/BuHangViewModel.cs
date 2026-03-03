using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuanLyXuongInAn.Models
{
    public class BuHangViewModel
    {
        public int STT { get; set; }
        public string MaDonHang { get; set; }
        public string TenSanPham { get; set; }
        public string SKU { get; set; }
        public int? SoLuong { get; set; }
        public string DonViTinh { get; set; }
        public string GhiChu { get; set; }
        public bool IsBuHang { get; set; }
    }
}
