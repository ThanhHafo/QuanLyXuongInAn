using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuanLyXuongInAn.Models
{
    public class Employee
    {
        public int Id { get; set; }
        public string Ten { get; set; }
        public string SoDienThoai { get; set; }
        public int NamSinh { get; set; }
        public int? HoatDong { get; set; }
    }
}
