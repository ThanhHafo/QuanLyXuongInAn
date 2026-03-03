using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Windows;
using QuanLyXuongInAn.Models;

namespace QuanLyXuongInAn.Views.Dialogs
{
    public partial class EmployeeSummaryDialog : Window, INotifyPropertyChanged
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["DB"].ConnectionString;
        private readonly int idNhanVien;
        private readonly DateTime startDate;
        private readonly DateTime endDate;
        private string _title;
        private int _workDaysCount;
        private int _lateDaysCount;
        private int _earlyLeaveDaysCount;
        private int _overtimeDaysCount;
        private string _workDays;
        private string _lateDays;
        private string _earlyLeaveDays;
        private string _overtimeDays;
        private decimal _baseSalary;
        private decimal _overtimeSalary;
        private decimal _latePenalty;
        private decimal _earlyLeavePenalty;
        private decimal _totalSalary;
        private List<string> _salaryPeriods;

        public event PropertyChangedEventHandler PropertyChanged;

        public string Titles
        {
            get => _title;
            set { _title = value; OnPropertyChanged(nameof(Titles)); }
        }
        public int WorkDaysCount
        {
            get => _workDaysCount;
            set { _workDaysCount = value; OnPropertyChanged(nameof(WorkDaysCount)); }
        }
        public int LateDaysCount
        {
            get => _lateDaysCount;
            set { _lateDaysCount = value; OnPropertyChanged(nameof(LateDaysCount)); }
        }
        public int EarlyLeaveDaysCount
        {
            get => _earlyLeaveDaysCount;
            set { _earlyLeaveDaysCount = value; OnPropertyChanged(nameof(EarlyLeaveDaysCount)); }
        }
        public int OvertimeDaysCount
        {
            get => _overtimeDaysCount;
            set { _overtimeDaysCount = value; OnPropertyChanged(nameof(OvertimeDaysCount)); }
        }
        public string WorkDays
        {
            get => _workDays;
            set { _workDays = value; OnPropertyChanged(nameof(WorkDays)); }
        }
        public string LateDays
        {
            get => _lateDays;
            set { _lateDays = value; OnPropertyChanged(nameof(LateDays)); }
        }
        public string EarlyLeaveDays
        {
            get => _earlyLeaveDays;
            set { _earlyLeaveDays = value; OnPropertyChanged(nameof(EarlyLeaveDays)); }
        }
        public string OvertimeDays
        {
            get => _overtimeDays;
            set { _overtimeDays = value; OnPropertyChanged(nameof(OvertimeDays)); }
        }
        public decimal BaseSalary
        {
            get => _baseSalary;
            set { _baseSalary = value; OnPropertyChanged(nameof(BaseSalary)); }
        }
        public decimal OvertimeSalary
        {
            get => _overtimeSalary;
            set { _overtimeSalary = value; OnPropertyChanged(nameof(OvertimeSalary)); }
        }
        public decimal LatePenalty
        {
            get => _latePenalty;
            set { _latePenalty = value; OnPropertyChanged(nameof(LatePenalty)); }
        }
        public decimal EarlyLeavePenalty
        {
            get => _earlyLeavePenalty;
            set { _earlyLeavePenalty = value; OnPropertyChanged(nameof(EarlyLeavePenalty)); }
        }
        public decimal TotalSalary
        {
            get => _totalSalary;
            set { _totalSalary = value; OnPropertyChanged(nameof(TotalSalary)); }
        }
        public List<string> SalaryPeriods
        {
            get => _salaryPeriods;
            set { _salaryPeriods = value; OnPropertyChanged(nameof(SalaryPeriods)); }
        }

        public EmployeeSummaryDialog(int idNhanVien, string employeeName, DateTime startDate, DateTime endDate)
        {
            InitializeComponent();
            DataContext = this;
            this.idNhanVien = idNhanVien;
            this.startDate = startDate;
            this.endDate = endDate;
            Titles = $"Tổng hợp chấm công - {employeeName} từ {startDate:dd/MM/yyyy} đến {endDate:dd/MM/yyyy}";
            LoadSummary();
        }

        private void LoadSummary()
        {
            var attendanceRecords = new List<TimekeepingRecord>();
            var overtimeRecords = new List<OT>();
            var salaryRecords = new List<(int Id, DateTime NgayApDung, decimal LuongCoBan)>();

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    // Load ChamCong
                    var cmd = new SqlCommand(
                        "SELECT Id, IdNhanVien, Ngay, DiLam, DiTre, VeSom, SoGioDiTre, SoGioVeSom, GhiChu " +
                        "FROM ChamCong WHERE IdNhanVien = @IdNhanVien AND Ngay >= @StartDate AND Ngay <= @EndDate", conn);
                    cmd.Parameters.AddWithValue("@IdNhanVien", idNhanVien);
                    cmd.Parameters.AddWithValue("@StartDate", startDate);
                    cmd.Parameters.AddWithValue("@EndDate", endDate);
                    var reader = cmd.ExecuteReader();
                    while (reader.Read())
                    {
                        attendanceRecords.Add(new TimekeepingRecord
                        {
                            Id = reader.GetInt32(0),
                            IdNhanVien = reader.GetInt32(1),
                            Ngay = reader.GetDateTime(2),
                            DiLam = reader.GetBoolean(3),
                            DiTre = reader.GetBoolean(4),
                            VeSom = reader.GetBoolean(5),
                            SoGioDiTre = reader.GetDecimal(6),
                            SoGioVeSom = reader.GetDecimal(7),
                            GhiChu = reader.IsDBNull(8) ? null : reader.GetString(8)
                        });
                    }
                    reader.Close();

                    // Load TangCa
                    var cmdTangCa = new SqlCommand(
                        "SELECT Id, IdNhanVien, Ngay, SoGio, HeSo, GhiChu " +
                        "FROM TangCa WHERE IdNhanVien = @IdNhanVien AND Ngay >= @StartDate AND Ngay <= @EndDate", conn);
                    cmdTangCa.Parameters.AddWithValue("@IdNhanVien", idNhanVien);
                    cmdTangCa.Parameters.AddWithValue("@StartDate", startDate);
                    cmdTangCa.Parameters.AddWithValue("@EndDate", endDate);
                    reader = cmdTangCa.ExecuteReader();
                    while (reader.Read())
                    {
                        overtimeRecords.Add(new OT
                        {
                            Id = reader.GetInt32(0),
                            IdNhanVien = reader.GetInt32(1),
                            Ngay = reader.GetDateTime(2),
                            SoGio = reader.GetDecimal(3),
                            HeSo = reader.GetDecimal(4),
                            GhiChu = reader.IsDBNull(5) ? null : reader.GetString(5)
                        });
                    }
                    reader.Close();

                    // Load LuongNhanVien
                    var cmdLuong = new SqlCommand(
                        "SELECT Id, NgayApDung, LuongCoBan " +
                        "FROM LuongNhanVien WHERE IdNhanVien = @IdNhanVien " +
                        "ORDER BY NgayApDung ASC, Id ASC", conn);
                    cmdLuong.Parameters.AddWithValue("@IdNhanVien", idNhanVien);
                    reader = cmdLuong.ExecuteReader();
                    while (reader.Read())
                    {
                        salaryRecords.Add((
                            reader.GetInt32(0),
                            reader.GetDateTime(1),
                            reader.GetDecimal(2)
                        ));
                    }
                    reader.Close();
                }

                // Check if there are no attendance records
                if (!attendanceRecords.Any())
                {
                    MessageBox.Show($"Không có dữ liệu chấm công của nhân viên này từ {startDate:dd/MM/yyyy} đến {endDate:dd/MM/yyyy}!",
                                    "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                // Check if there are no salary records
                if (!salaryRecords.Any())
                {
                    MessageBox.Show("Chưa có dữ liệu lương cho nhân viên này!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Sort salary records by application date, taking the latest ID for duplicate dates
                salaryRecords = salaryRecords
                    .GroupBy(s => s.NgayApDung)
                    .Select(g => g.OrderByDescending(x => x.Id).First())
                    .OrderBy(s => s.NgayApDung)
                    .ToList();

                // Check if the employee has work records before the first salary application date
                DateTime firstWorkDate = attendanceRecords.Min(r => r.Ngay);
                var firstSalary = salaryRecords.FirstOrDefault();
                if (firstSalary.LuongCoBan > 0 && firstWorkDate < firstSalary.NgayApDung)
                {
                    MessageBox.Show($"Nhân viên có đi làm từ {firstWorkDate:dd/MM/yyyy} nhưng dữ liệu lương chỉ có từ {firstSalary.NgayApDung:dd/MM/yyyy}. Vui lòng bổ sung dữ liệu lương!",
                                    "Thiếu dữ liệu lương", MessageBoxButton.OK, MessageBoxImage.Warning);
                }

                // Calculate salary periods
                var salaryPeriods = new List<string>();
                var salaryByDay = new List<(DateTime Ngay, decimal LuongCoBan)>();

                for (var d = startDate; d <= endDate; d = d.AddDays(1))
                {
                    var luong = salaryRecords
                        .Where(s => s.NgayApDung <= d)
                        .OrderByDescending(s => s.NgayApDung)
                        .FirstOrDefault();

                    if (luong.LuongCoBan > 0)
                    {
                        salaryByDay.Add((d, luong.LuongCoBan));
                    }
                }

                if (salaryByDay.Any())
                {
                    DateTime start = salaryByDay.First().Ngay;
                    DateTime end = salaryByDay.First().Ngay;
                    decimal currentSalary = salaryByDay.First().LuongCoBan;

                    foreach (var day in salaryByDay.Skip(1))
                    {
                        if (day.LuongCoBan == currentSalary && day.Ngay == end.AddDays(1))
                        {
                            end = day.Ngay;
                        }
                        else
                        {
                            salaryPeriods.Add(
                                $"Từ {start:dd/MM/yyyy} đến {end:dd/MM/yyyy}: {currentSalary * 1000:N0} VNĐ/giờ");
                            start = day.Ngay;
                            end = day.Ngay;
                            currentSalary = day.LuongCoBan;
                        }
                    }
                    salaryPeriods.Add(
                        $"Từ {start:dd/MM/yyyy} đến {end:dd/MM/yyyy}: {(currentSalary * 1000):N0} VNĐ/giờ");
                }

                SalaryPeriods = salaryPeriods;

                // Calculate salary components
                decimal baseSalary = 0, overtimeSalary = 0, latePenalty = 0, earlyLeavePenalty = 0;

                foreach (var record in attendanceRecords)
                {
                    var luong = salaryRecords
                        .Where(s => s.NgayApDung <= record.Ngay)
                        .OrderByDescending(s => s.NgayApDung)
                        .FirstOrDefault();

                    if (luong.LuongCoBan == 0) continue;

                    // Always add full 8 hours base salary for each attendance record (work day)
                    baseSalary += 8 * (luong.LuongCoBan * 1000);

                    latePenalty += record.SoGioDiTre * (luong.LuongCoBan * 1000);
                    earlyLeavePenalty += record.SoGioVeSom * (luong.LuongCoBan * 1000);

                    var otDay = overtimeRecords.Where(o => o.Ngay.Date == record.Ngay.Date);
                    foreach (var ot in otDay)
                    {
                        overtimeSalary += ot.SoGio * ot.HeSo * (luong.LuongCoBan * 1000);
                    }
                }

                // Assign summary values with notes
                WorkDaysCount = attendanceRecords.Count(r => r.SoGioDiTre == 0 && r.SoGioVeSom == 0);
                LateDaysCount = attendanceRecords.Count(r => r.SoGioDiTre > 0);
                EarlyLeaveDaysCount = attendanceRecords.Count(r => r.SoGioVeSom > 0);
                OvertimeDaysCount = overtimeRecords.Count(r => r.SoGio > 0);

                // Format WorkDays with GhiChu for standard work days only
                WorkDays = attendanceRecords
                    .Where(r => r.SoGioDiTre == 0 && r.SoGioVeSom == 0)
                    .Select(r => string.IsNullOrEmpty(r.GhiChu)
                        ? $"{r.Ngay:dd/MM}"
                        : $"{r.Ngay:dd/MM} ({r.GhiChu})")
                    .DefaultIfEmpty("Không có")
                    .Aggregate((a, b) => a + ", " + b);

                // Format LateDays with GhiChu and minutes
                LateDays = attendanceRecords
                    .Where(r => r.SoGioDiTre > 0)
                    .Select(r => string.IsNullOrEmpty(r.GhiChu)
                        ? $"{r.Ngay:dd/MM} ({(r.SoGioDiTre * 60):F0} phút)"
                        : $"{r.Ngay:dd/MM} ({(r.SoGioDiTre * 60):F0} phút, {r.GhiChu})")
                    .DefaultIfEmpty("Không có")
                    .Aggregate((a, b) => a + ", " + b);

                // Format EarlyLeaveDays with GhiChu and minutes
                EarlyLeaveDays = attendanceRecords
                    .Where(r => r.SoGioVeSom > 0)
                    .Select(r => string.IsNullOrEmpty(r.GhiChu)
                        ? $"{r.Ngay:dd/MM} ({(r.SoGioVeSom * 60):F0} phút)"
                        : $"{r.Ngay:dd/MM} ({(r.SoGioVeSom * 60):F0} phút, {r.GhiChu})")
                    .DefaultIfEmpty("Không có")
                    .Aggregate((a, b) => a + ", " + b);

                // Format OvertimeDays with SoGio and HeSo
                OvertimeDays = overtimeRecords
                    .Where(r => r.SoGio > 0)
                    .Select(r => string.IsNullOrEmpty(r.GhiChu)
                        ? $"{r.Ngay:dd/MM} ({r.SoGio} giờ - HS:{r.HeSo:0.##})"
                        : $"{r.Ngay:dd/MM} ({r.SoGio} giờ - HS:{r.HeSo:0.##}, ghi chú: {r.GhiChu})")
                    .DefaultIfEmpty("Không có")
                    .Aggregate((a, b) => a + ", " + b);

                BaseSalary = Math.Round(baseSalary, 0, MidpointRounding.AwayFromZero);
                OvertimeSalary = Math.Round(overtimeSalary, 0, MidpointRounding.AwayFromZero);
                LatePenalty = Math.Round(latePenalty, 0, MidpointRounding.AwayFromZero);
                EarlyLeavePenalty = Math.Round(earlyLeavePenalty, 0, MidpointRounding.AwayFromZero);

                TotalSalary = BaseSalary + OvertimeSalary - LatePenalty - EarlyLeavePenalty;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải dữ liệu: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
            }
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}