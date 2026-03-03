using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuanLyXuongInAn.Models
{
    public class ImportSummary
    {
        public int Stt { get; set; }
        public int SoLuongCount { get; set; } // Tổng số đơn trong ngày
        public decimal TongTienSum { get; set; } // Tổng tiền trong ngày
        public DateTime NgayNhap { get; set; }
    }

}