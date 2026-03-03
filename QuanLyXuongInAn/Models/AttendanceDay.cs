using System;
using System.Text;

namespace QuanLyXuongInAn.Models
{
    public enum AttendanceStatus
    {
        None,
        DiLam,
        DiTre,
        VeSom
    }

    public class AttendanceDay
    {
        private AttendanceStatus _status;
        public int Id { get; set; }
        public DateTime Ngay { get; set; }
        public AttendanceStatus Status
        {
            get => _status;
            set
            {
                _status = value;
                if (value != AttendanceStatus.DiTre) SoGioDiTre = 0;
                if (value != AttendanceStatus.VeSom) SoGioVeSom = 0;
            }
        }
        public decimal SoGioDiTre { get; set; }
        public decimal SoGioVeSom { get; set; }
        public string GhiChu { get; set; }
        public int OvertimeId { get; set; }
        public decimal SoGioTangCa { get; set; }
        public decimal HeSoTangCa { get; set; } = 1.5m;
        public string OvertimeGhiChu { get; set; }

        public string Details
        {
            get
            {
                var sb = new StringBuilder();
                if (Status == AttendanceStatus.DiLam)
                    sb.AppendLine("Đi làm");
                if (Status == AttendanceStatus.DiTre && SoGioDiTre > 0)
                {
                    decimal minutes = Math.Round(SoGioDiTre * 60);
                    sb.AppendLine($"Đi trễ: {minutes} phút");
                    System.Diagnostics.Debug.WriteLine($"Details DiTre: SoGioDiTre={SoGioDiTre}, Minutes={minutes}");
                }
                if (Status == AttendanceStatus.VeSom && SoGioVeSom > 0)
                {
                    decimal minutes = Math.Round(SoGioVeSom * 60);
                    sb.AppendLine($"Về sớm: {minutes} phút");
                    System.Diagnostics.Debug.WriteLine($"Details VeSom: SoGioVeSom={SoGioVeSom}, Minutes={minutes}");
                }
                if (SoGioTangCa > 0)
                    sb.AppendLine($"Tăng ca: {SoGioTangCa} giờ x {HeSoTangCa}\n{OvertimeGhiChu ?? ""}");
                if (!string.IsNullOrEmpty(GhiChu))
                    sb.AppendLine($"Ghi chú: {GhiChu}");
                return sb.ToString().Trim();
            }
        }
    }
}