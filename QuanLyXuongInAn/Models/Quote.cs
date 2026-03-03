using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuanLyXuongInAn.Models
{
    public class Quote
    {
        public int Id { get; set; }
        public int IdKhachHang { get; set; }
        public DateTime NgayTao { get; set; }
        public string GhiChu { get; set; } = string.Empty;
        public Customer KhachHang { get; set; }   // Customer đã có sẵn trong project của bạn
        public int SoItem { get; set; }           // Số mặt hàng trong bảng báo giá
    }
}
