using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuanLyXuongInAn.Models
{
    public class OT
    {
        public int Id { get; set; }
        public int IdNhanVien { get; set; }
        public DateTime Ngay { get; set; }
        public decimal SoGio { get; set; }
        public decimal HeSo { get; set; }
        public string GhiChu { get; set; }

        public decimal OvertimeSalary { get; set; }
        public decimal OvertimeCoefficient { get; set; }
    }
}
