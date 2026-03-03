using System;
using System.ComponentModel;
using QuanLyXuongInAn.Models;

namespace QuanLyXuongInAn.Models
{
    public class Order 
    {
        public int Id { get; set; }
        public int IdKhachHang { get; set; }
        public int TongSoLuong { get; set; }
        public decimal ThanhTien { get; set; }
        public decimal Thue { get; set; }
        public decimal ThanhTienSauThue { get; set; }
        public string TinhTrang { get; set; }
        public DateTime NgayDatHang { get; set; }
        public DateTime NgayGiaoHang { get; set; }
        public DateTime? NgayHoanThanh { get; set; }
        public string GhiChu { get; set; }

        public Customer KhachHang { get; set; }
    }
}