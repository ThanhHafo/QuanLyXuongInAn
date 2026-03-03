using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuanLyXuongInAn.Models
{
    public class TimekeepingRecord
    {
        public int Id { get; set; }
        public int IdNhanVien { get; set; }
        public DateTime Ngay { get; set; }
        public bool DiLam { get; set; }
        public bool DiTre { get; set; }
        public bool VeSom { get; set; }
        public decimal SoGioDiTre { get; set; }
        public decimal SoGioVeSom { get; set; }
        public string GhiChu { get; set; }
        public Employee NhanVien { get; set; }
        public List<AttendanceDay> Attendance { get; set; }
    }
}
