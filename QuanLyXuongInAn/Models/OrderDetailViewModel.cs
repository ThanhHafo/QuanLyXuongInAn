using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuanLyXuongInAn.Models
{
    public class OrderDetailViewModel : OrderDetail
    {
        public int Id { get; set; }  // ✅ Thêm Id (từ ChiTietDonHang.Id)
        public bool IsThieu { get; set; } = false;  // Checkbox chọn thiếu (không lưu DB)
        public int SoLuongThieu { get; set; } = 0;  // Số lượng thiếu (lưu vào SoLuongGiaoThieu)
        public string GhiChuThieu { get; set; } = "";  // Ghi chú riêng cho phần thiếu
        public DateTime NgayGiaoThieu { get; set; } = DateTime.Now;  // ✅ Thêm: Ngày giao thiếu
        public int SoLuongGoc { get; set; } = 0;  // ✅ Thêm: Số lượng gốc (hiển thị riêng)
        public decimal ThanhTienThieu => SoLuongThieu * (DonGia ?? 0m);  // ✅ Thêm: Thành tiền thiếu (tính toán)
    }
}
