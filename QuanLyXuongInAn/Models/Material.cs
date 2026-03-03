using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuanLyXuongInAn.Models
{
    public class Material
    {
        public int Id { get; set; }
        public string TenSanPham { get; set; }
        public string DonVi { get; set; }
        public string TenHienThi
        {
            get
            {
                return string.IsNullOrWhiteSpace(DonVi)
                    ? TenSanPham
                    : $"{TenSanPham} ({DonVi})";
            }
        }
        public int HoatDong { get; set; }
    }
}
