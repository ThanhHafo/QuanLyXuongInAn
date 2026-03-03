using System.ComponentModel;

namespace QuanLyXuongInAn.Models
{
    public class OrderDetail 
    {
        public int STT { get; set; }
        public int IdDonHang { get; set; }
        public string MaDonHang { get; set; }
        public string TenSanPham { get; set; }
        public string SKU { get; set; }
        public int? SoLuong { get; set; }
        public string DonViTinh { get; set; }
        public decimal? DonGia { get; set; }
        private decimal? _thanhTien;
        public decimal? ThanhTien
        {
            get => _thanhTien ?? (SoLuong ?? 0) * (DonGia ?? 0);
            set => _thanhTien = value;
        }

        public string KichThuoc { get; set; }
        public string GhiChu { get; set; }
        public string TenKhachHang { get; set; }

        public string MaVatTu { get; set; } = string.Empty;

    }
}