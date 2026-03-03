using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QuanLyXuongInAn.Models
{
    public class QuoteDetail
    {
        public int STT { get; set; }
        public string Item { get; set; } = string.Empty;
        public string MaVatTu { get; set; } = string.Empty;
        public string QuyCach { get; set; } = string.Empty;
        public decimal? GiaMoi { get; set; }
        public DateTime? NgayCapNhat { get; set; }
        public string TrangThai { get; set; } = string.Empty;         // ví dụ: "SML CHUA UPDATE"
        public string DaNhapMISA { get; set; } = string.Empty;        // ví dụ: "OK"
        public string GhiChu { get; set; } = string.Empty;
    }
}
