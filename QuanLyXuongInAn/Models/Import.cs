using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuanLyXuongInAn.Models
{
    public class Import
    {
        public int Id { get; set; }
        public int VatLieuId { get; set; }
        public decimal SoLuong { get; set; }
        public decimal TongTien { get; set; }
        public string GhiChu { get; set; }
        public DateTime NgayNhap { get; set; }
        public Material VatLieu { get; set; }

        public int Stt { get; set; }
        public string TenVatLieu { get; set; }
    }
}
