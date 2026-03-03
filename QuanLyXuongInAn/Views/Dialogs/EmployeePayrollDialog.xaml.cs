using QuanLyXuongInAn.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace QuanLyXuongInAn.Views.Dialogs
{
    public class EmployeeSummary
    {
        public string EmployeeName { get; set; }
        public int WorkDaysCount { get; set; }
        public int LateDaysCount { get; set; }
        public int EarlyLeaveDaysCount { get; set; }
        public int OvertimeDaysCount { get; set; }
        public string WorkDays { get; set; }
        public string LateDays { get; set; }
        public string EarlyLeaveDays { get; set; }
        public string OvertimeDays { get; set; }
        public decimal BaseSalary { get; set; }
        public decimal OvertimeSalary { get; set; }
        public decimal LatePenalty { get; set; }
        public decimal EarlyLeavePenalty { get; set; }
        public decimal TotalSalary { get; set; }
        public List<string> SalaryPeriods { get; set; }
        public decimal TotalWorkHours { get; set; }
    }

    public partial class EmployeePayrollDialog : Window, INotifyPropertyChanged
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["DB"].ConnectionString;
        private readonly int month;
        private readonly int year;
        private readonly DateTime startDate;
        private readonly DateTime endDate;
        private string _title;
        private List<EmployeeSummary> _employeeSummaries;
        private int _viewModeIndex;

        public event PropertyChangedEventHandler PropertyChanged;

        public new string Title
        {
            get => _title;
            set { _title = value; OnPropertyChanged(nameof(Title)); }
        }

        public List<EmployeeSummary> EmployeeSummaries
        {
            get => _employeeSummaries;
            set { _employeeSummaries = value; OnPropertyChanged(nameof(EmployeeSummaries)); }
        }

        public int ViewModeIndex
        {
            get => _viewModeIndex;
            set
            {
                _viewModeIndex = value;
                OnPropertyChanged(nameof(ViewModeIndex));
                OnPropertyChanged(nameof(IsSummaryView));
                OnPropertyChanged(nameof(IsDetailedView));
            }
        }

        public bool IsSummaryView => ViewModeIndex == 0;
        public bool IsDetailedView => ViewModeIndex == 1;

        public EmployeePayrollDialog(int month, int year)
        {
            InitializeComponent();
            DataContext = this;
            this.month = month;
            this.year = year;

            int prevMonth = month == 1 ? 12 : month - 1;
            int prevYear = month == 1 ? year - 1 : year;
            startDate = new DateTime(prevYear, prevMonth, 25);
            endDate = new DateTime(year, month, 24);

            Title = $"Tổng hợp lương nhân viên - Tháng {month}/{year}";
            ViewModeIndex = 0; // Default to Summary View
            LoadSummaries();
        }

        private void LoadSummaries()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    // Fetch all active employees
                    var employees = new List<(int Id, string Ten)>();
                    var cmdEmployees = new SqlCommand("SELECT Id, Ten FROM NhanVien WHERE HoatDong = 1", conn);
                    using (var reader = cmdEmployees.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            employees.Add((reader.GetInt32(0), reader.GetString(1)));
                        }
                    }

                    var summaries = new List<EmployeeSummary>();

                    foreach (var employee in employees)
                    {
                        var attendanceRecords = new List<TimekeepingRecord>();
                        var overtimeRecords = new List<OT>();
                        var salaryRecords = new List<(int Id, DateTime NgayApDung, decimal LuongCoBan)>();

                        // Load ChamCong
                        var cmd = new SqlCommand(
                            "SELECT Id, IdNhanVien, Ngay, DiLam, DiTre, VeSom, SoGioDiTre, SoGioVeSom, GhiChu " +
                            "FROM ChamCong WHERE IdNhanVien = @IdNhanVien AND Ngay >= @StartDate AND Ngay <= @EndDate", conn);
                        cmd.Parameters.AddWithValue("@IdNhanVien", employee.Id);
                        cmd.Parameters.AddWithValue("@StartDate", startDate);
                        cmd.Parameters.AddWithValue("@EndDate", endDate);
                        using (var reader = cmd.ExecuteReader())
                        {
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
                        }

                        // Load TangCa
                        var cmdTangCa = new SqlCommand(
                            "SELECT Id, IdNhanVien, Ngay, SoGio, HeSo, GhiChu " +
                            "FROM TangCa WHERE IdNhanVien = @IdNhanVien AND Ngay >= @StartDate AND Ngay <= @EndDate", conn);
                        cmdTangCa.Parameters.AddWithValue("@IdNhanVien", employee.Id);
                        cmdTangCa.Parameters.AddWithValue("@StartDate", startDate);
                        cmdTangCa.Parameters.AddWithValue("@EndDate", endDate);
                        using (var reader = cmdTangCa.ExecuteReader())
                        {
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
                        }

                        // Load LuongNhanVien
                        var cmdLuong = new SqlCommand(
                            "SELECT Id, NgayApDung, LuongCoBan " +
                            "FROM LuongNhanVien WHERE IdNhanVien = @IdNhanVien " +
                            "ORDER BY NgayApDung ASC, Id ASC", conn);
                        cmdLuong.Parameters.AddWithValue("@IdNhanVien", employee.Id);
                        using (var reader = cmdLuong.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                salaryRecords.Add((
                                    reader.GetInt32(0),
                                    reader.GetDateTime(1),
                                    reader.GetDecimal(2)
                                ));
                            }
                        }

                        // Skip employees with no attendance or salary records
                        if (!attendanceRecords.Any() || !salaryRecords.Any())
                        {
                            continue;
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
                            MessageBox.Show($"Nhân viên {employee.Ten} có đi làm từ {firstWorkDate:dd/MM/yyyy} nhưng dữ liệu lương chỉ có từ {firstSalary.NgayApDung:dd/MM/yyyy}. Vui lòng bổ sung dữ liệu lương!",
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
                            DateTime periodStart = salaryByDay.First().Ngay;
                            DateTime periodEnd = salaryByDay.First().Ngay;
                            decimal currentSalary = salaryByDay.First().LuongCoBan;

                            foreach (var day in salaryByDay.Skip(1))
                            {
                                if (day.LuongCoBan == currentSalary && day.Ngay == periodEnd.AddDays(1))
                                {
                                    periodEnd = day.Ngay;
                                }
                                else
                                {
                                    salaryPeriods.Add(
                                        $"Từ {periodStart:dd/MM/yyyy} đến {periodEnd:dd/MM/yyyy}: {currentSalary * 1000:N0} VNĐ/giờ");
                                    periodStart = day.Ngay;
                                    periodEnd = day.Ngay;
                                    currentSalary = day.LuongCoBan;
                                }
                            }
                            salaryPeriods.Add(
                                $"Từ {periodStart:dd/MM/yyyy} đến {periodEnd:dd/MM/yyyy}: {(currentSalary * 1000):N0} VNĐ/giờ");
                        }

                        // Calculate salary components and total work hours
                        decimal baseSalary = 0, overtimeSalary = 0, latePenalty = 0, earlyLeavePenalty = 0, totalWorkHours = 0;

                        foreach (var record in attendanceRecords)
                        {
                            var luong = salaryRecords
                                .Where(s => s.NgayApDung <= record.Ngay)
                                .OrderByDescending(s => s.NgayApDung)
                                .FirstOrDefault();

                            if (luong.LuongCoBan == 0) continue;

                            // Always add full 8 hours base salary for each attendance record (work day)
                            baseSalary += 8 * (luong.LuongCoBan * 1000);
                            totalWorkHours += 8 - record.SoGioDiTre - record.SoGioVeSom;

                            latePenalty += record.SoGioDiTre * (luong.LuongCoBan * 1000);
                            earlyLeavePenalty += record.SoGioVeSom * (luong.LuongCoBan * 1000);

                            var otDay = overtimeRecords.Where(o => o.Ngay.Date == record.Ngay.Date);
                            foreach (var ot in otDay)
                            {
                                overtimeSalary += ot.SoGio * ot.HeSo * (luong.LuongCoBan * 1000);
                                totalWorkHours += ot.SoGio;
                            }
                        }

                        // Calculate counts
                        int workDaysCount = attendanceRecords.Count(r => r.SoGioDiTre == 0 && r.SoGioVeSom == 0);
                        int lateDaysCount = attendanceRecords.Count(r => r.SoGioDiTre > 0);
                        int earlyLeaveDaysCount = attendanceRecords.Count(r => r.SoGioVeSom > 0);
                        int overtimeDaysCount = overtimeRecords.Count(r => r.SoGio > 0);

                        // Format strings
                        var workDays = attendanceRecords
                            .Where(r => r.SoGioDiTre == 0 && r.SoGioVeSom == 0)
                            .Select(r => string.IsNullOrEmpty(r.GhiChu)
                                ? $"{r.Ngay:dd/MM}"
                                : $"{r.Ngay:dd/MM} ({r.GhiChu})")
                            .DefaultIfEmpty("Không có")
                            .Aggregate((a, b) => a + ", " + b);

                        var lateDays = attendanceRecords
                            .Where(r => r.SoGioDiTre > 0)
                            .Select(r => string.IsNullOrEmpty(r.GhiChu)
                                ? $"{r.Ngay:dd/MM} ({(r.SoGioDiTre * 60):F0} phút)"
                                : $"{r.Ngay:dd/MM} ({(r.SoGioDiTre * 60):F0} phút, {r.GhiChu})")
                            .DefaultIfEmpty("Không có")
                            .Aggregate((a, b) => a + ", " + b);

                        var earlyLeaveDays = attendanceRecords
                            .Where(r => r.SoGioVeSom > 0)
                            .Select(r => string.IsNullOrEmpty(r.GhiChu)
                                ? $"{r.Ngay:dd/MM} ({(r.SoGioVeSom * 60):F0} phút)"
                                : $"{r.Ngay:dd/MM} ({(r.SoGioVeSom * 60):F0} phút, {r.GhiChu})")
                            .DefaultIfEmpty("Không có")
                            .Aggregate((a, b) => a + ", " + b);

                        var overtimeDays = overtimeRecords
                            .Where(r => r.SoGio > 0)
                            .Select(r => string.IsNullOrEmpty(r.GhiChu)
                                ? $"{r.Ngay:dd/MM} ({r.SoGio} giờ - HS:{r.HeSo:0.##})"
                                : $"{r.Ngay:dd/MM} ({r.SoGio} giờ - HS:{r.HeSo:0.##}, ghi chú: {r.GhiChu})")
                            .DefaultIfEmpty("Không có")
                            .Aggregate((a, b) => a + ", " + b);

                        decimal roundedBaseSalary = Math.Round(baseSalary, 0, MidpointRounding.AwayFromZero);
                        decimal roundedOvertimeSalary = Math.Round(overtimeSalary, 0, MidpointRounding.AwayFromZero);
                        decimal roundedLatePenalty = Math.Round(latePenalty, 0, MidpointRounding.AwayFromZero);
                        decimal roundedEarlyLeavePenalty = Math.Round(earlyLeavePenalty, 0, MidpointRounding.AwayFromZero);

                        // Create summary for this employee
                        var summary = new EmployeeSummary
                        {
                            EmployeeName = employee.Ten,
                            WorkDaysCount = workDaysCount,
                            LateDaysCount = lateDaysCount,
                            EarlyLeaveDaysCount = earlyLeaveDaysCount,
                            OvertimeDaysCount = overtimeDaysCount,
                            WorkDays = workDays,
                            LateDays = lateDays,
                            EarlyLeaveDays = earlyLeaveDays,
                            OvertimeDays = overtimeDays,
                            BaseSalary = roundedBaseSalary,
                            OvertimeSalary = roundedOvertimeSalary,
                            LatePenalty = roundedLatePenalty,
                            EarlyLeavePenalty = roundedEarlyLeavePenalty,
                            TotalSalary = roundedBaseSalary + roundedOvertimeSalary - roundedLatePenalty - roundedEarlyLeavePenalty,
                            SalaryPeriods = salaryPeriods,
                            TotalWorkHours = totalWorkHours
                        };

                        summaries.Add(summary);
                    }

                    EmployeeSummaries = summaries;

                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi tải dữ liệu: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
            }
        }

        private void CbViewMode_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Update visibility based on selected view mode
            OnPropertyChanged(nameof(IsSummaryView));
            OnPropertyChanged(nameof(IsDetailedView));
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