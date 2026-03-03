using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using QuanLyXuongInAn.Models;
using QuanLyXuongInAn.Views.Dialogs;
using SkiaSharp;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Configuration;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace QuanLyXuongInAn.Views
{
    public partial class DashboardView : UserControl
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["DB"].ConnectionString;
        private int _selectedMonthIndex;
        private object _selectedYear = DateTime.Now.Year;
        private int _selectedFinanceChartYear = DateTime.Now.Year;
        private int _selectedProfitChartYear = DateTime.Now.Year;
        private readonly ObservableCollection<ISeries> _lineSeries;
        private readonly ObservableCollection<ISeries> _profitLineSeries;
        private readonly ObservableCollection<ISeries> _pieSeries;
        private readonly ObservableCollection<ISeries> _customerOrderPieSeries;
        private readonly ObservableCollection<ISeries> _customerRevenuePieSeries;
        private readonly ObservableCollection<Axis> _xAxes;
        private readonly ObservableCollection<Axis> _yAxes;

        private readonly Dictionary<string, SKColor> _statusColors = new Dictionary<string, SKColor>
        {
            { "Đã hoàn thành", new SKColor(46, 204, 113) },
            { "Đang xử lý", SKColors.Yellow },
            { "Đã hủy", SKColors.Red }
        };

        private readonly SKColor[] _customerColors = new[]
        {
            new SKColor(52, 152, 219),   // Blue
            new SKColor(255, 193, 7),    // Yellow
            new SKColor(46, 204, 113),   // Green
            new SKColor(155, 89, 182),   // Purple
            new SKColor(241, 196, 15),   // Light Yellow
            new SKColor(231, 76, 60),    // Red
            new SKColor(26, 188, 156)    // Turquoise
        };

        public int SelectedMonthIndex
        {
            get => _selectedMonthIndex;
            set
            {
                _selectedMonthIndex = value;
                if (value > 0 && _selectedYear?.ToString() == "Tất cả")
                {
                    _selectedYear = DateTime.Now.Year;
                    cbYear.SelectedItem = DateTime.Now.Year;
                }
                LoadDashboardData();
                if (value > 0)
                {
                    _selectedFinanceChartYear = (int)_selectedYear;
                    cbChartYear.SelectedItem = _selectedYear;
                    _selectedProfitChartYear = (int)_selectedYear;
                    cbProfitChartYear.SelectedItem = _selectedYear;
                    LoadLineChartData();
                    LoadProfitChartData();
                }
            }
        }

        public object SelectedYear
        {
            get => _selectedYear;
            set
            {
                _selectedYear = value;
                LoadDashboardData();
                if (_selectedMonthIndex > 0 && value is int y)
                {
                    _selectedFinanceChartYear = y;
                    cbChartYear.SelectedItem = y;
                    _selectedProfitChartYear = y;
                    cbProfitChartYear.SelectedItem = y;
                    LoadLineChartData();
                    LoadProfitChartData();
                }
            }
        }

        public int SelectedFinanceChartYear
        {
            get => _selectedFinanceChartYear;
            set
            {
                _selectedFinanceChartYear = value;
                if (_selectedMonthIndex == 0)
                {
                    LoadLineChartData();
                }
            }
        }

        public int SelectedProfitChartYear
        {
            get => _selectedProfitChartYear;
            set
            {
                _selectedProfitChartYear = value;
                if (_selectedMonthIndex == 0)
                {
                    LoadProfitChartData();
                }
            }
        }

        public ObservableCollection<ISeries> LineSeries => _lineSeries;
        public ObservableCollection<ISeries> ProfitLineSeries => _profitLineSeries;
        public ObservableCollection<ISeries> PieSeries => _pieSeries;
        public ObservableCollection<ISeries> CustomerOrderPieSeries => _customerOrderPieSeries;
        public ObservableCollection<ISeries> CustomerRevenuePieSeries => _customerRevenuePieSeries;
        public ObservableCollection<Axis> XAxes => _xAxes;
        public ObservableCollection<Axis> YAxes => _yAxes;

        public DashboardView()
        {
            Thread.CurrentThread.CurrentCulture = new CultureInfo("vi-VN");
            Thread.CurrentThread.CurrentUICulture = new CultureInfo("vi-VN");

            InitializeComponent();
            DataContext = this;

            _lineSeries = new ObservableCollection<ISeries>();
            _profitLineSeries = new ObservableCollection<ISeries>();
            _pieSeries = new ObservableCollection<ISeries>();
            _customerOrderPieSeries = new ObservableCollection<ISeries>();
            _customerRevenuePieSeries = new ObservableCollection<ISeries>();

            _xAxes = new ObservableCollection<Axis>
            {
                new Axis
                {
                    Labels = new[] { "Th1", "Th2", "Th3", "Th4", "Th5", "Th6", "Th7", "Th8", "Th9", "Th10", "Th11", "Th12" },
                    IsVisible = true,
                    SeparatorsPaint = new SolidColorPaint(SKColors.LightGray) { StrokeThickness = 1 },
                    TextSize = 12,
                    LabelsPaint = new SolidColorPaint(SKColors.Gray)
                }
            };

            _yAxes = new ObservableCollection<Axis>
            {
                new Axis
                {
                    Labeler = value => value >= 1000000 ? $"{value / 1000000:N2}M VNĐ" : $"{value / 1000:N2}K VNĐ",
                    MinLimit = 0,
                    ForceStepToMin = true,
                    IsVisible = true,
                    SeparatorsPaint = new SolidColorPaint(new SKColor(240, 240, 240)) { StrokeThickness = 1 },
                    TextSize = 12,
                    LabelsPaint = new SolidColorPaint(SKColors.Gray),
                    ShowSeparatorLines = true
                }
            };

            // Tính toán tháng hiện tại dựa trên ngày hiện tại
            DateTime now = DateTime.Now;
            _selectedMonthIndex = now.Day >= 25 ? now.Month + 1 : now.Month;
            if (_selectedMonthIndex > 12)
            {
                _selectedMonthIndex = 1;
                _selectedYear = now.Year + 1;
            }
            else
            {
                _selectedYear = now.Year;
            }

            LoadYears();
            cbMonth.SelectedItem = _selectedMonthIndex;
            cbYear.SelectedItem = _selectedYear;
            LoadDashboardData();
            LoadLineChartData();
            LoadProfitChartData();
        }

        private void LoadYears()
        {
            var years = new List<object> { "Tất cả" }.Concat(Enumerable.Range(DateTime.Now.Year - 5, 6).Cast<object>()).ToList();
            cbYear.ItemsSource = years;
            cbChartYear.ItemsSource = Enumerable.Range(DateTime.Now.Year - 5, 6).ToList();
            cbChartYear.SelectedItem = _selectedFinanceChartYear;
            cbProfitChartYear.ItemsSource = Enumerable.Range(DateTime.Now.Year - 5, 6).ToList();
            cbProfitChartYear.SelectedItem = _selectedProfitChartYear;
        }

        private string FormatCurrency(decimal value)
        {
            return value.ToString("#,##0") + " VNĐ";
        }

        private void LoadDashboardData()
        {
            DateTime? startDate = null;
            DateTime? endDate = null;
            bool hasDateFilter = false;

            if (SelectedMonthIndex > 0)
            {
                int month = SelectedMonthIndex;
                int year = SelectedYear is int y ? y : DateTime.Now.Year;
                endDate = new DateTime(year, month, 24);
                if (month == 1)
                {
                    startDate = new DateTime(year - 1, 12, 25);
                }
                else
                {
                    startDate = new DateTime(year, month - 1, 25);
                }
                hasDateFilter = true;
            }
            else if (SelectedYear is int year)
            {
                startDate = new DateTime(year, 1, 1);
                endDate = new DateTime(year, 12, 31);
                hasDateFilter = true;
            }

            // Set header note
            if (SelectedMonthIndex > 0)
            {
                int month = SelectedMonthIndex;
                int year = SelectedYear is int y ? y : DateTime.Now.Year;
                int prevMonth = month == 1 ? 12 : month - 1;
                int prevYear = month == 1 ? year - 1 : year;
                txtHeaderNote.Text = $"tháng {month} (25/{prevMonth}/{prevYear} đến 24/{month}/{year})";
            }
            else
            {
                txtHeaderNote.Text = "";
            }

            try
            {
                using (var conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    // Customers
                    txtTotalCustomers.Text = (new SqlCommand("SELECT COUNT(*) FROM KhachHang WHERE HoatDong = 1", conn).ExecuteScalar() ?? 0).ToString();

                    // Employees
                    txtTotalEmployees.Text = (new SqlCommand("SELECT COUNT(*) FROM NhanVien WHERE HoatDong = 1", conn).ExecuteScalar() ?? 0).ToString();

                    // Orders
                    string orderWhere = hasDateFilter ? "WHERE NgayDatHang >= @start AND NgayDatHang <= @end" : "";
                    var cmdOrders = new SqlCommand($"SELECT COUNT(*) FROM DonHang {orderWhere}", conn);
                    if (hasDateFilter)
                    {
                        cmdOrders.Parameters.AddWithValue("@start", startDate.Value);
                        cmdOrders.Parameters.AddWithValue("@end", endDate.Value);
                    }
                    txtTotalOrders.Text = cmdOrders.ExecuteScalar()?.ToString() ?? "0";

                    // Revenue before tax
                    string revBaseWhere = "WHERE TinhTrang = N'Đã hoàn thành' AND NgayHoanThanh IS NOT NULL";
                    string revDateWhere = hasDateFilter ? " AND NgayHoanThanh >= @start AND NgayHoanThanh <= @end" : "";
                    var cmdRevBeforeTax = new SqlCommand($@"
                        SELECT SUM(ThanhTienSauThue)
                        FROM DonHang 
                        {revBaseWhere}{revDateWhere}", conn);
                    if (hasDateFilter)
                    {
                        cmdRevBeforeTax.Parameters.AddWithValue("@start", startDate.Value);
                        cmdRevBeforeTax.Parameters.AddWithValue("@end", endDate.Value);
                    }
                    var revenueBeforeTax = cmdRevBeforeTax.ExecuteScalar();
                    txtRevenueBeforeTax.Text = revenueBeforeTax != DBNull.Value ? FormatCurrency((decimal)revenueBeforeTax) : "0 VNĐ";

                    // Revenue after tax
                    var cmdRevAfterTax = new SqlCommand($@"
                        SELECT SUM(ThanhTien)
                        FROM DonHang 
                        {revBaseWhere}{revDateWhere}", conn);
                    if (hasDateFilter)
                    {
                        cmdRevAfterTax.Parameters.AddWithValue("@start", startDate.Value);
                        cmdRevAfterTax.Parameters.AddWithValue("@end", endDate.Value);
                    }
                    var revenueAfterTax = cmdRevAfterTax.ExecuteScalar();
                    txtRevenueAfterTax.Text = revenueAfterTax != DBNull.Value ? FormatCurrency((decimal)revenueAfterTax) : "0 VNĐ";

                    // Total tax
                    var cmdTax = new SqlCommand($@"
                        SELECT SUM(ThanhTienSauThue - ThanhTien)
                        FROM DonHang
                        {revBaseWhere}{revDateWhere}", conn);
                    if (hasDateFilter)
                    {
                        cmdTax.Parameters.AddWithValue("@start", startDate.Value);
                        cmdTax.Parameters.AddWithValue("@end", endDate.Value);
                    }
                    var totalTax = cmdTax.ExecuteScalar();
                    txtTotalTax.Text = totalTax != DBNull.Value ? FormatCurrency((decimal)totalTax) : "0 VNĐ";

                    // Payroll
                    decimal totalPayroll = 0;
                    var employees = new List<(int Id, string Ten)>();
                    var cmdEmployees = new SqlCommand("SELECT Id, Ten FROM NhanVien WHERE HoatDong = 1", conn);
                    using (var reader = cmdEmployees.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            employees.Add((reader.GetInt32(0), reader.GetString(1)));
                        }
                    }

                    foreach (var employee in employees)
                    {
                        var attendanceRecords = new List<TimekeepingRecord>();
                        var overtimeRecords = new List<OT>();
                        var salaryRecords = new List<(int Id, DateTime NgayApDung, decimal LuongCoBan)>();

                        // Load ChamCong
                        string payrollDateWhere = hasDateFilter ? " AND Ngay >= @start AND Ngay <= @end" : "";
                        var cmdChamCong = new SqlCommand(
                            "SELECT Id, IdNhanVien, Ngay, DiLam, DiTre, VeSom, SoGioDiTre, SoGioVeSom, GhiChu " +
                            $"FROM ChamCong WHERE IdNhanVien = @IdNhanVien{payrollDateWhere}", conn);
                        cmdChamCong.Parameters.AddWithValue("@IdNhanVien", employee.Id);
                        if (hasDateFilter)
                        {
                            cmdChamCong.Parameters.AddWithValue("@start", startDate.Value);
                            cmdChamCong.Parameters.AddWithValue("@end", endDate.Value);
                        }
                        using (var reader = cmdChamCong.ExecuteReader())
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
                            $"FROM TangCa WHERE IdNhanVien = @IdNhanVien{payrollDateWhere}", conn);
                        cmdTangCa.Parameters.AddWithValue("@IdNhanVien", employee.Id);
                        if (hasDateFilter)
                        {
                            cmdTangCa.Parameters.AddWithValue("@start", startDate.Value);
                            cmdTangCa.Parameters.AddWithValue("@end", endDate.Value);
                        }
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

                        // Calculate salary components
                        decimal baseSalary = 0, overtimeSalary = 0, latePenalty = 0, earlyLeavePenalty = 0;

                        foreach (var record in attendanceRecords)
                        {
                            var luong = salaryRecords
                                .Where(s => s.NgayApDung <= record.Ngay)
                                .OrderByDescending(s => s.NgayApDung)
                                .FirstOrDefault();

                            if (luong.LuongCoBan == 0) continue;

                            // ✅ SỬA: Luôn tính base salary 8h cho mỗi ngày có record (nghĩa là đi làm, dù trễ/sớm), trừ penalty sau
                            baseSalary += 8 * (luong.LuongCoBan * 1000);

                            // Penalty chỉ tính nếu có DiTre/VeSom
                            if (record.DiTre)
                            {
                                latePenalty += record.SoGioDiTre * (luong.LuongCoBan * 1000);
                            }
                            if (record.VeSom)
                            {
                                earlyLeavePenalty += record.SoGioVeSom * (luong.LuongCoBan * 1000);
                            }

                            var otDay = overtimeRecords.Where(o => o.Ngay.Date == record.Ngay.Date);
                            foreach (var ot in otDay)
                            {
                                overtimeSalary += ot.SoGio * ot.HeSo * (luong.LuongCoBan * 1000);
                            }
                        }

                        totalPayroll += baseSalary + overtimeSalary - latePenalty - earlyLeavePenalty;
                    }

                    txtPayroll.Text = totalPayroll != 0 ? FormatCurrency(totalPayroll) : "0 VNĐ";

                    // Purchase cost
                    string purchaseWhere = hasDateFilter ? "WHERE NgayNhap >= @start AND NgayNhap <= @end" : "";
                    var cmdPurchase = new SqlCommand($"SELECT SUM(TongTien) FROM NhapHang {purchaseWhere}", conn);
                    if (hasDateFilter)
                    {
                        cmdPurchase.Parameters.AddWithValue("@start", startDate.Value);
                        cmdPurchase.Parameters.AddWithValue("@end", endDate.Value);
                    }
                    var purchaseCost = cmdPurchase.ExecuteScalar();
                    decimal totalPurchaseCost = purchaseCost != DBNull.Value ? (decimal)purchaseCost : 0;
                    txtPurchaseCost.Text = totalPurchaseCost != 0 ? FormatCurrency(totalPurchaseCost) : "0 VNĐ";

                    // Total cost (Payroll + Purchase cost)
                    decimal totalCost = totalPayroll + totalPurchaseCost;
                    txtTotalCost.Text = totalCost != 0 ? FormatCurrency(totalCost) : "0 VNĐ";

                    // Recent orders
                    string recentWhere = hasDateFilter ? "WHERE dh.NgayDatHang >= @start AND dh.NgayDatHang <= @end" : "";
                    var cmdRecent = new SqlCommand($@"
                        SELECT TOP 5 dh.Id, dh.IdKhachHang, dh.TongSoLuong, dh.ThanhTien, dh.Thue, dh.ThanhTienSauThue,
                               dh.TinhTrang, dh.NgayDatHang, kh.Ten
                        FROM DonHang dh
                        LEFT JOIN KhachHang kh ON dh.IdKhachHang=kh.Id
                        {recentWhere}
                        ORDER BY dh.Id DESC", conn);
                    if (hasDateFilter)
                    {
                        cmdRecent.Parameters.AddWithValue("@start", startDate.Value);
                        cmdRecent.Parameters.AddWithValue("@end", endDate.Value);
                    }
                    var orders = new List<Order>();
                    using (var r = cmdRecent.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            orders.Add(new Order
                            {
                                Id = r.GetInt32(0),
                                IdKhachHang = r.GetInt32(1),
                                TongSoLuong = r.GetInt32(2),
                                ThanhTien = r.GetDecimal(3),
                                Thue = r.GetInt32(4),
                                ThanhTienSauThue = r.GetDecimal(5),
                                TinhTrang = r.GetString(6),
                                NgayDatHang = r.GetDateTime(7),
                                KhachHang = new Customer { Ten = r.IsDBNull(8) ? null : r.GetString(8) }
                            });
                        }
                    }
                    dgRecentOrders.ItemsSource = orders;

                    LoadPieChartData(hasDateFilter, startDate, endDate);
                    LoadCustomerCharts(hasDateFilter, startDate, endDate);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi: {ex.Message}");
            }
        }

        private void LoadLineChartData()
        {
            LineSeries.Clear();
            try
            {
                using (var conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    int chartYear = _selectedFinanceChartYear;
                    bool useCustomPeriods = _selectedMonthIndex > 0;

                    double[] revAfterTax = new double[12];
                    double[] pur = new double[12];

                    for (int m = 1; m <= 12; m++)
                    {
                        DateTime pStart, pEnd;
                        int pYear = chartYear;
                        if (useCustomPeriods)
                        {
                            pEnd = new DateTime(chartYear, m, 24);
                            if (m == 1)
                            {
                                pStart = new DateTime(chartYear - 1, 12, 25);
                            }
                            else
                            {
                                pStart = new DateTime(chartYear, m - 1, 25);
                            }
                        }
                        else
                        {
                            pStart = new DateTime(chartYear, m, 1);
                            pEnd = pStart.AddMonths(1).AddDays(-1);
                        }

                        // Revenue after tax for period
                        var cmdRev = new SqlCommand(@"
                            SELECT SUM(ThanhTien)
                            FROM DonHang
                            WHERE TinhTrang = N'Đã hoàn thành'
                              AND NgayHoanThanh IS NOT NULL
                              AND NgayHoanThanh >= @start AND NgayHoanThanh <= @end", conn);
                        cmdRev.Parameters.AddWithValue("@start", pStart);
                        cmdRev.Parameters.AddWithValue("@end", pEnd);
                        var revVal = cmdRev.ExecuteScalar();
                        revAfterTax[m - 1] = revVal != DBNull.Value ? Convert.ToDouble((decimal)revVal) : 0;

                        // Purchase for period
                        var cmdPur = new SqlCommand(@"
                            SELECT SUM(TongTien)
                            FROM NhapHang
                            WHERE NgayNhap >= @start AND NgayNhap <= @end", conn);
                        cmdPur.Parameters.AddWithValue("@start", pStart);
                        cmdPur.Parameters.AddWithValue("@end", pEnd);
                        var purVal = cmdPur.ExecuteScalar();
                        pur[m - 1] = purVal != DBNull.Value ? Convert.ToDouble((decimal)purVal) : 0;
                    }

                    // Payroll for all periods
                    double[] pay = new double[12];
                    var employees = new List<(int Id, string Ten)>();
                    var cmdEmployees = new SqlCommand("SELECT Id, Ten FROM NhanVien WHERE HoatDong = 1", conn);
                    using (var reader = cmdEmployees.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            employees.Add((reader.GetInt32(0), reader.GetString(1)));
                        }
                    }

                    foreach (var employee in employees)
                    {
                        var salaryRecords = new List<(int Id, DateTime NgayApDung, decimal LuongCoBan)>();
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

                        if (!salaryRecords.Any())
                        {
                            continue;
                        }

                        salaryRecords = salaryRecords
                            .GroupBy(s => s.NgayApDung)
                            .Select(g => g.OrderByDescending(x => x.Id).First())
                            .OrderBy(s => s.NgayApDung)
                            .ToList();

                        for (int m = 1; m <= 12; m++)
                        {
                            DateTime pStart, pEnd;
                            int pYear = chartYear;
                            if (useCustomPeriods)
                            {
                                pEnd = new DateTime(chartYear, m, 24);
                                if (m == 1)
                                {
                                    pStart = new DateTime(chartYear - 1, 12, 25);
                                }
                                else
                                {
                                    pStart = new DateTime(chartYear, m - 1, 25);
                                }
                            }
                            else
                            {
                                pStart = new DateTime(chartYear, m, 1);
                                pEnd = pStart.AddMonths(1).AddDays(-1);
                            }

                            var attendanceRecords = new List<TimekeepingRecord>();
                            var cmdChamCong = new SqlCommand(
                                "SELECT Id, IdNhanVien, Ngay, DiLam, DiTre, VeSom, SoGioDiTre, SoGioVeSom, GhiChu " +
                                "FROM ChamCong WHERE IdNhanVien = @IdNhanVien AND Ngay >= @start AND Ngay <= @end", conn);
                            cmdChamCong.Parameters.AddWithValue("@IdNhanVien", employee.Id);
                            cmdChamCong.Parameters.AddWithValue("@start", pStart);
                            cmdChamCong.Parameters.AddWithValue("@end", pEnd);
                            using (var reader = cmdChamCong.ExecuteReader())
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

                            var overtimeRecords = new List<OT>();
                            var cmdTangCa = new SqlCommand(
                                "SELECT Id, IdNhanVien, Ngay, SoGio, HeSo, GhiChu " +
                                "FROM TangCa WHERE IdNhanVien = @IdNhanVien AND Ngay >= @start AND Ngay <= @end", conn);
                            cmdTangCa.Parameters.AddWithValue("@IdNhanVien", employee.Id);
                            cmdTangCa.Parameters.AddWithValue("@start", pStart);
                            cmdTangCa.Parameters.AddWithValue("@end", pEnd);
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

                            if (!attendanceRecords.Any())
                            {
                                continue;
                            }

                            decimal baseSalary = 0, overtimeSalary = 0, latePenalty = 0, earlyLeavePenalty = 0;

                            foreach (var record in attendanceRecords)
                            {
                                var luong = salaryRecords
                                    .Where(s => s.NgayApDung <= record.Ngay)
                                    .OrderByDescending(s => s.NgayApDung)
                                    .FirstOrDefault();

                                if (luong.LuongCoBan == 0) continue;

                                baseSalary += 8 * (luong.LuongCoBan * 1000);

                                if (record.DiTre)
                                {
                                    latePenalty += record.SoGioDiTre * (luong.LuongCoBan * 1000);
                                }
                                if (record.VeSom)
                                {
                                    earlyLeavePenalty += record.SoGioVeSom * (luong.LuongCoBan * 1000);
                                }

                                var otDay = overtimeRecords.Where(o => o.Ngay.Date == record.Ngay.Date);
                                foreach (var ot in otDay)
                                {
                                    overtimeSalary += ot.SoGio * ot.HeSo * (luong.LuongCoBan * 1000);
                                }
                            }

                            double employeePeriodPay = (double)(baseSalary + overtimeSalary - latePenalty - earlyLeavePenalty);
                            pay[m - 1] += employeePeriodPay;
                        }
                    }

                    LineSeries.Add(new LineSeries<double>
                    {
                        Name = "Thu nhập sau thuế",
                        Values = revAfterTax,
                        Stroke = new SolidColorPaint(new SKColor(1, 60, 156)) { StrokeThickness = 3 },
                        Fill = null,
                        GeometrySize = 8,
                        GeometryFill = new SolidColorPaint(SKColors.White),
                        GeometryStroke = new SolidColorPaint(new SKColor(1, 60, 156)) { StrokeThickness = 3 },
                        LineSmoothness = 0.7,
                        YToolTipLabelFormatter = (chartPoint) => $"{chartPoint.Coordinate.PrimaryValue.ToString("#,##0", new CultureInfo("vi-VN"))} VNĐ"
                    });

                    LineSeries.Add(new LineSeries<double>
                    {
                        Name = "Lương nhân viên",
                        Values = pay,
                        Stroke = new SolidColorPaint(new SKColor(255, 193, 7)) { StrokeThickness = 3 },
                        Fill = null,
                        GeometrySize = 8,
                        GeometryFill = new SolidColorPaint(SKColors.White),
                        GeometryStroke = new SolidColorPaint(new SKColor(255, 193, 7)) { StrokeThickness = 3 },
                        LineSmoothness = 0.7,
                        YToolTipLabelFormatter = (chartPoint) => $"{chartPoint.Coordinate.PrimaryValue.ToString("#,##0", new CultureInfo("vi-VN"))} VNĐ"
                    });

                    LineSeries.Add(new LineSeries<double>
                    {
                        Name = "Chi phí nhập hàng",
                        Values = pur,
                        Stroke = new SolidColorPaint(new SKColor(46, 204, 113)) { StrokeThickness = 3 },
                        Fill = null,
                        GeometrySize = 8,
                        GeometryFill = new SolidColorPaint(SKColors.White),
                        GeometryStroke = new SolidColorPaint(new SKColor(46, 204, 113)) { StrokeThickness = 3 },
                        LineSmoothness = 0.7,
                        YToolTipLabelFormatter = (chartPoint) => $"{chartPoint.Coordinate.PrimaryValue.ToString("#,##0", new CultureInfo("vi-VN"))} VNĐ"
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi Chart: {ex.Message}");
            }
        }

        private void LoadProfitChartData()
        {
            ProfitLineSeries.Clear();
            try
            {
                using (var conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    int chartYear = _selectedProfitChartYear;
                    bool useCustomPeriods = _selectedMonthIndex > 0;

                    double[] rev = new double[12];
                    double[] pur = new double[12];

                    for (int m = 1; m <= 12; m++)
                    {
                        DateTime pStart, pEnd;
                        int pYear = chartYear;
                        if (useCustomPeriods)
                        {
                            pEnd = new DateTime(chartYear, m, 24);
                            if (m == 1)
                            {
                                pStart = new DateTime(chartYear - 1, 12, 25);
                            }
                            else
                            {
                                pStart = new DateTime(chartYear, m - 1, 25);
                            }
                        }
                        else
                        {
                            pStart = new DateTime(chartYear, m, 1);
                            pEnd = pStart.AddMonths(1).AddDays(-1);
                        }

                        // Revenue for period
                        var cmdRev = new SqlCommand(@"
                            SELECT SUM(ThanhTien)
                            FROM DonHang
                            WHERE TinhTrang = N'Đã hoàn thành'
                              AND NgayHoanThanh IS NOT NULL
                              AND NgayHoanThanh >= @start AND NgayHoanThanh <= @end", conn);
                        cmdRev.Parameters.AddWithValue("@start", pStart);
                        cmdRev.Parameters.AddWithValue("@end", pEnd);
                        var revVal = cmdRev.ExecuteScalar();
                        rev[m - 1] = revVal != DBNull.Value ? Convert.ToDouble((decimal)revVal) : 0;

                        // Purchase for period
                        var cmdPur = new SqlCommand(@"
                            SELECT SUM(TongTien)
                            FROM NhapHang
                            WHERE NgayNhap >= @start AND NgayNhap <= @end", conn);
                        cmdPur.Parameters.AddWithValue("@start", pStart);
                        cmdPur.Parameters.AddWithValue("@end", pEnd);
                        var purVal = cmdPur.ExecuteScalar();
                        pur[m - 1] = purVal != DBNull.Value ? Convert.ToDouble((decimal)purVal) : 0;
                    }

                    // Payroll for all periods
                    double[] pay = new double[12];
                    var employees = new List<(int Id, string Ten)>();
                    var cmdEmployees = new SqlCommand("SELECT Id, Ten FROM NhanVien WHERE HoatDong = 1", conn);
                    using (var reader = cmdEmployees.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            employees.Add((reader.GetInt32(0), reader.GetString(1)));
                        }
                    }

                    foreach (var employee in employees)
                    {
                        var salaryRecords = new List<(int Id, DateTime NgayApDung, decimal LuongCoBan)>();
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

                        if (!salaryRecords.Any())
                        {
                            continue;
                        }

                        salaryRecords = salaryRecords
                            .GroupBy(s => s.NgayApDung)
                            .Select(g => g.OrderByDescending(x => x.Id).First())
                            .OrderBy(s => s.NgayApDung)
                            .ToList();

                        for (int m = 1; m <= 12; m++)
                        {
                            DateTime pStart, pEnd;
                            int pYear = chartYear;
                            if (useCustomPeriods)
                            {
                                pEnd = new DateTime(chartYear, m, 24);
                                if (m == 1)
                                {
                                    pStart = new DateTime(chartYear - 1, 12, 25);
                                }
                                else
                                {
                                    pStart = new DateTime(chartYear, m - 1, 25);
                                }
                            }
                            else
                            {
                                pStart = new DateTime(chartYear, m, 1);
                                pEnd = pStart.AddMonths(1).AddDays(-1);
                            }

                            var attendanceRecords = new List<TimekeepingRecord>();
                            var cmdChamCong = new SqlCommand(
                                "SELECT Id, IdNhanVien, Ngay, DiLam, DiTre, VeSom, SoGioDiTre, SoGioVeSom, GhiChu " +
                                "FROM ChamCong WHERE IdNhanVien = @IdNhanVien AND Ngay >= @start AND Ngay <= @end", conn);
                            cmdChamCong.Parameters.AddWithValue("@IdNhanVien", employee.Id);
                            cmdChamCong.Parameters.AddWithValue("@start", pStart);
                            cmdChamCong.Parameters.AddWithValue("@end", pEnd);
                            using (var reader = cmdChamCong.ExecuteReader())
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

                            var overtimeRecords = new List<OT>();
                            var cmdTangCa = new SqlCommand(
                                "SELECT Id, IdNhanVien, Ngay, SoGio, HeSo, GhiChu " +
                                "FROM TangCa WHERE IdNhanVien = @IdNhanVien AND Ngay >= @start AND Ngay <= @end", conn);
                            cmdTangCa.Parameters.AddWithValue("@IdNhanVien", employee.Id);
                            cmdTangCa.Parameters.AddWithValue("@start", pStart);
                            cmdTangCa.Parameters.AddWithValue("@end", pEnd);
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

                            if (!attendanceRecords.Any())
                            {
                                continue;
                            }

                            decimal baseSalary = 0, overtimeSalary = 0, latePenalty = 0, earlyLeavePenalty = 0;

                            foreach (var record in attendanceRecords)
                            {
                                var luong = salaryRecords
                                    .Where(s => s.NgayApDung <= record.Ngay)
                                    .OrderByDescending(s => s.NgayApDung)
                                    .FirstOrDefault();

                                if (luong.LuongCoBan == 0) continue;

                                baseSalary += 8 * (luong.LuongCoBan * 1000);

                                if (record.DiTre)
                                {
                                    latePenalty += record.SoGioDiTre * (luong.LuongCoBan * 1000);
                                }
                                if (record.VeSom)
                                {
                                    earlyLeavePenalty += record.SoGioVeSom * (luong.LuongCoBan * 1000);
                                }

                                var otDay = overtimeRecords.Where(o => o.Ngay.Date == record.Ngay.Date);
                                foreach (var ot in otDay)
                                {
                                    overtimeSalary += ot.SoGio * ot.HeSo * (luong.LuongCoBan * 1000);
                                }
                            }

                            double employeePeriodPay = (double)(baseSalary + overtimeSalary - latePenalty - earlyLeavePenalty);
                            pay[m - 1] += employeePeriodPay;
                        }
                    }

                    // Net Profit by period
                    var profit = new double[12];
                    for (int i = 0; i < 12; i++)
                    {
                        profit[i] = rev[i] - pay[i] - pur[i];
                    }

                    ProfitLineSeries.Add(new LineSeries<double>
                    {
                        Name = "Lợi nhuận ròng",
                        Values = profit,
                        Stroke = new SolidColorPaint(new SKColor(155, 89, 182)) { StrokeThickness = 3 },
                        Fill = null,
                        GeometrySize = 8,
                        GeometryFill = new SolidColorPaint(SKColors.White),
                        GeometryStroke = new SolidColorPaint(new SKColor(155, 89, 182)) { StrokeThickness = 3 },
                        LineSmoothness = 0.7,
                        YToolTipLabelFormatter = (chartPoint) => $"{chartPoint.Coordinate.PrimaryValue.ToString("#,##0", new CultureInfo("vi-VN"))} VNĐ"
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi Profit Chart: {ex.Message}");
            }
        }

        private void LoadPieChartData(bool hasDateFilter, DateTime? startDate, DateTime? endDate)
        {
            PieSeries.Clear();
            try
            {
                using (var conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string dateWhere = hasDateFilter ? " AND NgayGiaoHang >= @start AND NgayGiaoHang <= @end" : "";
                    var cmd = new SqlCommand($"SELECT TinhTrang, COUNT(*) FROM DonHang WHERE 1=1{dateWhere} GROUP BY TinhTrang", conn);
                    if (hasDateFilter)
                    {
                        cmd.Parameters.AddWithValue("@start", startDate.Value);
                        cmd.Parameters.AddWithValue("@end", endDate.Value);
                    }
                    var status = new Dictionary<string, int>();
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                            status[r.GetString(0)] = r.GetInt32(1);
                    }

                    foreach (var kvp in status)
                    {
                        var color = _statusColors.ContainsKey(kvp.Key) ? _statusColors[kvp.Key] : SKColors.Gray;
                        PieSeries.Add(new PieSeries<double>
                        {
                            Name = kvp.Key,
                            Values = new[] { (double)kvp.Value },
                            Fill = new SolidColorPaint(color)
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi Pie: {ex.Message}");
            }
        }

        private void LoadCustomerCharts(bool hasDateFilter, DateTime? startDate, DateTime? endDate)
        {
            CustomerOrderPieSeries.Clear();
            CustomerRevenuePieSeries.Clear();
            try
            {
                using (var conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    // Orders by Customer
                    string orderDateWhere = hasDateFilter ? " AND dh.NgayGiaoHang >= @start AND dh.NgayGiaoHang <= @end" : "";
                    var cmdOrders = new SqlCommand($"SELECT kh.Ten, COUNT(dh.Id) FROM DonHang dh JOIN KhachHang kh ON dh.IdKhachHang = kh.Id WHERE 1=1{orderDateWhere} GROUP BY kh.Ten", conn);
                    if (hasDateFilter)
                    {
                        cmdOrders.Parameters.AddWithValue("@start", startDate.Value);
                        cmdOrders.Parameters.AddWithValue("@end", endDate.Value);
                    }
                    var orderData = new List<(string, int)>();
                    using (var r = cmdOrders.ExecuteReader())
                    {
                        while (r.Read())
                            orderData.Add((r.GetString(0), r.GetInt32(1)));
                    }

                    // Revenue by Customer (before tax)
                    string revBaseWhere = "WHERE dh.TinhTrang=N'Đã hoàn thành' AND dh.NgayHoanThanh IS NOT NULL";
                    string revDateWhere = hasDateFilter ? " AND dh.NgayHoanThanh >= @start AND dh.NgayHoanThanh <= @end" : "";
                    var cmdRev = new SqlCommand($@"
                        SELECT kh.Ten, SUM(dh.ThanhTien)
                        FROM DonHang dh
                        JOIN KhachHang kh ON dh.IdKhachHang = kh.Id
                        {revBaseWhere}{revDateWhere}
                        GROUP BY kh.Ten", conn);
                    if (hasDateFilter)
                    {
                        cmdRev.Parameters.AddWithValue("@start", startDate.Value);
                        cmdRev.Parameters.AddWithValue("@end", endDate.Value);
                    }
                    var revenueData = new List<(string, double)>();
                    using (var r = cmdRev.ExecuteReader())
                    {
                        while (r.Read())
                            revenueData.Add((r.GetString(0), r.IsDBNull(1) ? 0.0 : Convert.ToDouble(r.GetDecimal(1))));
                    }

                    // Assign fixed colors to customers
                    for (int i = 0; i < orderData.Count; i++)
                    {
                        var color = _customerColors[i % _customerColors.Length];
                        CustomerOrderPieSeries.Add(new PieSeries<double>
                        {
                            Name = orderData[i].Item1,
                            Values = new[] { (double)orderData[i].Item2 },
                            Fill = new SolidColorPaint(color)
                        });
                    }

                    for (int i = 0; i < revenueData.Count; i++)
                    {
                        var color = _customerColors[i % _customerColors.Length];
                        CustomerRevenuePieSeries.Add(new PieSeries<double>
                        {
                            Name = revenueData[i].Item1,
                            Values = new[] { revenueData[i].Item2 },
                            Fill = new SolidColorPaint(color),
                            DataLabelsPaint = null,
                            DataLabelsFormatter = null,
                            ToolTipLabelFormatter = point => $"{point.Coordinate.PrimaryValue.ToString("#,##0", new CultureInfo("vi-VN"))} VNĐ"
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi Customer Charts: {ex.Message}");
            }
        }

        private void BtnMonthlyOrderDetails_Click(object sender, RoutedEventArgs e)
        {
            if (SelectedMonthIndex == 0 || !(SelectedYear is int year))
            {
                MessageBox.Show("Vui lòng chọn tháng và năm cụ thể để xem tổng hợp hóa đơn.");
                return;
            }

            var dialog = new MonthlyOrderDetailsDialog(SelectedMonthIndex, year);
            dialog.ShowDialog();
        }

        private void TxtPayroll_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (SelectedMonthIndex == 0 || !(SelectedYear is int year))
            {
                MessageBox.Show("Vui lòng chọn tháng và năm cụ thể để xem tổng hợp lương nhân viên.");
                return;
            }

            var dialog = new EmployeePayrollDialog(SelectedMonthIndex, year);
            dialog.ShowDialog();
        }

        private void TxtPurchaseCost_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (SelectedMonthIndex == 0 || !(SelectedYear is int year))
            {
                MessageBox.Show("Vui lòng chọn tháng và năm cụ thể để xem chi tiết nhập hàng.");
                return;
            }

            var dialog = new PurchaseDetailsDialog(SelectedMonthIndex, year);
            dialog.ShowDialog();
        }
    }
}