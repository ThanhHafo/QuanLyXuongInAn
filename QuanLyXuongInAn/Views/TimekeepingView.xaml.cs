using QuanLyXuongInAn.Models;
using QuanLyXuongInAn.Views.Dialogs;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace QuanLyXuongInAn.Views
{
    public partial class TimekeepingView : UserControl
    {
        private string connectionString = ConfigurationManager.ConnectionStrings["DB"].ConnectionString;
        private List<Employee> employees = new List<Employee>();
        private List<TimekeepingRecord> records = new List<TimekeepingRecord>();
        private DateTime currentStartDate;
        private DateTime currentEndDate;
        private int currentNumDays;

        public TimekeepingView()
        {
            InitializeComponent();
            LoadMonths();
            LoadYears();
            LoadEmployees();
            UpdatePeriodAndLoad();
        }

        private void UpdatePeriodAndLoad()
        {
            if (cbMonth.SelectedItem == null || cbYear.SelectedItem == null) return;

            int month = (int)cbMonth.SelectedItem;
            int year = (int)cbYear.SelectedItem;

            // Tính khoảng thời gian: từ 25 tháng trước đến 24 tháng hiện tại
            currentStartDate = new DateTime(year, month, 25).AddMonths(-1);
            currentEndDate = new DateTime(year, month, 24);
            currentNumDays = (int)(currentEndDate - currentStartDate).TotalDays + 1;

            // Xử lý trường hợp tháng 1: tháng trước là tháng 12 năm trước
            if (month == 1)
            {
                currentStartDate = new DateTime(year - 1, 12, 25);
            }

            txtCurrentMonth.Text = $"{month}/{year} ({currentStartDate:dd/MM} - {currentEndDate:dd/MM})";

            GenerateDayColumns();
            LoadTimekeeping();
        }

        private void LoadMonths()
        {
            cbMonth.ItemsSource = Enumerable.Range(1, 12).ToList();

            // Tính toán tháng dựa trên ngày hiện tại
            DateTime now = DateTime.Now;
            int selectedMonth = now.Day >= 25 ? now.Month + 1 : now.Month;
            if (selectedMonth > 12)
            {
                selectedMonth = 1;
            }
            cbMonth.SelectedItem = selectedMonth;
        }

        private void LoadYears()
        {
            int startYear = 2025; // năm bắt đầu công ty
            int currentYear = DateTime.Now.Year;

            // Nếu ngày hiện tại >= 25 và tháng hiện tại là 12, tăng năm lên 1
            if (DateTime.Now.Day >= 25 && DateTime.Now.Month == 12)
            {
                currentYear++;
            }

            var years = Enumerable.Range(startYear, currentYear - startYear + 1)
                                  .Cast<object>()
                                  .ToList();

            cbYear.ItemsSource = years;
            cbYear.SelectedItem = currentYear;
        }

        private void LoadEmployees()
        {
            employees.Clear();
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                var cmd = new SqlCommand("SELECT Id, Ten, SoDienThoai, NamSinh, HoatDong FROM NhanVien WHERE HoatDong != 0", conn);
                var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    employees.Add(new Employee
                    {
                        Id = reader.GetInt32(0),
                        Ten = reader.GetString(1),
                        SoDienThoai = reader.IsDBNull(2) ? "" : reader.GetString(2),
                        NamSinh = reader.IsDBNull(3) ? 0 : reader.GetInt32(3),
                        HoatDong = reader.GetInt32(4)
                    });
                }
            }
        }

        private void GenerateDayColumns()
        {
            if (dgTimekeeping == null || cbMonth.SelectedItem == null || cbYear.SelectedItem == null) return;

            dgTimekeeping.Columns.Clear();

            // Add ID Column
            dgTimekeeping.Columns.Add(new DataGridTextColumn
            {
                Header = "ID",
                Binding = new Binding("IdNhanVien"),
                IsReadOnly = true,
                Width = 70,
                HeaderStyle = Application.Current.Resources["EmployeeColumnHeaderStyle"] as Style,
                CellStyle = Application.Current.Resources["EmployeeCellStyle"] as Style
            });

            // Add Employee Name Column with Context Menu
            var summaryItem = new MenuItem
            {
                Header = "📊 Thống kê chấm công",
                Style = Application.Current.Resources["ModernMenuItem"] as Style
            };
            summaryItem.Click += MenuViewSummary_Click;

            var contextMenu = new ContextMenu
            {
                Style = Application.Current.Resources["ModernContextMenu"] as Style
            };
            contextMenu.Items.Add(summaryItem);

            var nameColumn = new DataGridTextColumn
            {
                Header = "TÊN NHÂN VIÊN",
                Binding = new Binding("NhanVien.Ten"),
                IsReadOnly = true,
                Width = 200,
                HeaderStyle = Application.Current.Resources["EmployeeColumnHeaderStyle"] as Style,
                CellStyle = new Style(typeof(DataGridCell))
                {
                    BasedOn = Application.Current.Resources["EmployeeCellStyle"] as Style,
                    Setters =
                    {
                        new Setter(ContextMenuProperty, contextMenu)
                    }
                }
            };

            dgTimekeeping.Columns.Add(nameColumn);

            // Tạo cột cho từng ngày trong khoảng
            for (int index = 0; index < currentNumDays; index++)
            {
                DateTime date = currentStartDate.AddDays(index);
                int day = date.Day;
                int month = date.Month;

                // Capture giá trị local để tránh closure issue trong lambda
                int capturedIndex = index;
                int capturedDay = day;
                int capturedMonth = month;

                var col = new DataGridTemplateColumn
                {
                    Header = $"{day}/{month}",
                    Width = 120,
                    HeaderStyle = Application.Current.Resources["DayGroupHeaderStyle"] as Style
                };

                DataTemplate template = new DataTemplate();
                FrameworkElementFactory stack = new FrameworkElementFactory(typeof(StackPanel));
                stack.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);
                stack.SetValue(StackPanel.HorizontalAlignmentProperty, HorizontalAlignment.Center);

                FrameworkElementFactory rbDiLam = new FrameworkElementFactory(typeof(RadioButton));
                rbDiLam.SetValue(RadioButton.ContentProperty, "✓");
                rbDiLam.SetValue(RadioButton.MarginProperty, new Thickness(2, 0, 10, 0));
                rbDiLam.SetBinding(RadioButton.GroupNameProperty, new MultiBinding
                {
                    Converter = new MultiGroupNameConverter(),
                    Bindings =
                    {
                        new Binding("IdNhanVien"),
                        new Binding { Source = index }
                    }
                });
                rbDiLam.SetBinding(RadioButton.IsCheckedProperty,
                    new Binding($"Attendance[{index}].Status")
                    {
                        Mode = BindingMode.TwoWay,
                        UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
                        Converter = new StatusToRadioButtonConverter(),
                        ConverterParameter = AttendanceStatus.DiLam
                    });
                stack.AppendChild(rbDiLam);

                FrameworkElementFactory rbDiTre = new FrameworkElementFactory(typeof(RadioButton));
                rbDiTre.SetValue(RadioButton.ContentProperty, "L");
                rbDiTre.SetValue(RadioButton.MarginProperty, new Thickness(2, 0, 10, 0));
                rbDiTre.SetBinding(RadioButton.GroupNameProperty, new MultiBinding
                {
                    Converter = new MultiGroupNameConverter(),
                    Bindings =
                    {
                        new Binding("IdNhanVien"),
                        new Binding { Source = index }
                    }
                });
                rbDiTre.SetBinding(RadioButton.IsCheckedProperty,
                    new Binding($"Attendance[{index}].Status")
                    {
                        Mode = BindingMode.TwoWay,
                        UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
                        Converter = new StatusToRadioButtonConverter(),
                        ConverterParameter = AttendanceStatus.DiTre
                    });
                rbDiTre.AddHandler(RadioButton.ClickEvent, new RoutedEventHandler((s, e) =>
                {
                    var cell = FindVisualParent<DataGridCell>(s as DependencyObject);
                    var row = FindVisualParent<DataGridRow>(cell);
                    var rec = row?.Item as TimekeepingRecord;
                    if (rec != null && capturedIndex < rec.Attendance.Count)
                    {
                        var att = rec.Attendance[capturedIndex];
                        var dlg = new MarkMinutesDialog($"Nhập số phút đi trễ cho ngày {capturedDay}/{capturedMonth}",
                                                         (int)(att.SoGioDiTre * 60));
                        dlg.Owner = Window.GetWindow(this);
                        if (dlg.ShowDialog() == true)
                        {
                            att.Status = AttendanceStatus.DiTre;
                            att.SoGioDiTre = dlg.Minutes / 60m;
                            dgTimekeeping.Items.Refresh();
                        }
                        else
                        {
                            att.Status = AttendanceStatus.None;
                            att.SoGioDiTre = 0;
                            dgTimekeeping.Items.Refresh();
                        }
                    }
                }));
                stack.AppendChild(rbDiTre);

                FrameworkElementFactory rbVeSom = new FrameworkElementFactory(typeof(RadioButton));
                rbVeSom.SetValue(RadioButton.ContentProperty, "E");
                rbVeSom.SetValue(RadioButton.MarginProperty, new Thickness(2, 0, 10, 0));
                rbVeSom.SetBinding(RadioButton.GroupNameProperty, new MultiBinding
                {
                    Converter = new MultiGroupNameConverter(),
                    Bindings =
                    {
                        new Binding("IdNhanVien"),
                        new Binding { Source = index }
                    }
                });
                rbVeSom.SetBinding(RadioButton.IsCheckedProperty,
                    new Binding($"Attendance[{index}].Status")
                    {
                        Mode = BindingMode.TwoWay,
                        UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
                        Converter = new StatusToRadioButtonConverter(),
                        ConverterParameter = AttendanceStatus.VeSom
                    });
                rbVeSom.AddHandler(RadioButton.ClickEvent, new RoutedEventHandler((s, e) =>
                {
                    var cell = FindVisualParent<DataGridCell>(s as DependencyObject);
                    var row = FindVisualParent<DataGridRow>(cell);
                    var rec = row?.Item as TimekeepingRecord;
                    if (rec != null && capturedIndex < rec.Attendance.Count)
                    {
                        var att = rec.Attendance[capturedIndex];
                        var dlg = new MarkMinutesDialog($"Nhập số phút về sớm cho ngày {capturedDay}/{capturedMonth}",
                                                         (int)(att.SoGioVeSom * 60));
                        dlg.Owner = Window.GetWindow(this);
                        if (dlg.ShowDialog() == true)
                        {
                            att.Status = AttendanceStatus.VeSom;
                            att.SoGioVeSom = dlg.Minutes / 60m;
                            dgTimekeeping.Items.Refresh();
                        }
                        else
                        {
                            att.Status = AttendanceStatus.None;
                            att.SoGioVeSom = 0;
                            dgTimekeeping.Items.Refresh();
                        }
                    }
                }));
                stack.AppendChild(rbVeSom);

                stack.SetBinding(FrameworkElement.ToolTipProperty,
                    new Binding($"Attendance[{index}].Details"));

                template.VisualTree = stack;
                col.CellTemplate = template;

                col.CellStyle = new Style(typeof(DataGridCell));
                col.CellStyle.Setters.Add(new Setter(TextBlock.TextAlignmentProperty, TextAlignment.Center));
                col.CellStyle.Setters.Add(new Setter(HorizontalAlignmentProperty, HorizontalAlignment.Stretch));
                col.CellStyle.Setters.Add(new Setter(VerticalAlignmentProperty, VerticalAlignment.Stretch));

                var triggerDiLam = new DataTrigger
                {
                    Binding = new Binding($"Attendance[{index}].Status"),
                    Value = AttendanceStatus.DiLam
                };
                triggerDiLam.Setters.Add(new Setter(BackgroundProperty, Brushes.LightGreen));
                col.CellStyle.Triggers.Add(triggerDiLam);

                var triggerDiTre = new DataTrigger
                {
                    Binding = new Binding($"Attendance[{index}].Status"),
                    Value = AttendanceStatus.DiTre
                };
                triggerDiTre.Setters.Add(new Setter(BackgroundProperty, Brushes.Yellow));
                col.CellStyle.Triggers.Add(triggerDiTre);

                var triggerVeSom = new DataTrigger
                {
                    Binding = new Binding($"Attendance[{index}].Status"),
                    Value = AttendanceStatus.VeSom
                };
                triggerVeSom.Setters.Add(new Setter(BackgroundProperty, Brushes.Orange));
                col.CellStyle.Triggers.Add(triggerVeSom);

                var triggerNone = new DataTrigger
                {
                    Binding = new Binding($"Attendance[{index}].Status"),
                    Value = AttendanceStatus.None
                };
                triggerNone.Setters.Add(new Setter(BackgroundProperty, Brushes.White));
                col.CellStyle.Triggers.Add(triggerNone);

                var cm = new ContextMenu();
                var miClear = new MenuItem { Header = "🗑️ Xóa dữ liệu" };
                miClear.Click += (s, e) =>
                {
                    var mi = s as MenuItem;
                    var cmenu = mi.Parent as ContextMenu;
                    var target = cmenu.PlacementTarget as FrameworkElement;
                    var cell = FindVisualParent<DataGridCell>(target);
                    var row = FindVisualParent<DataGridRow>(cell);
                    var rec = row?.Item as TimekeepingRecord;
                    if (rec != null && rec.Attendance != null && capturedIndex < rec.Attendance.Count)
                    {
                        var att = rec.Attendance[capturedIndex];
                        att.Status = AttendanceStatus.None;
                        att.GhiChu = null;
                        att.SoGioDiTre = 0;
                        att.SoGioVeSom = 0;
                        dgTimekeeping.Items.Refresh();
                    }
                    else
                    {
                        MessageBox.Show("Không thể xóa: Dữ liệu không hợp lệ!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                };
                cm.Items.Add(miClear);

                var miNote = new MenuItem { Header = "📝 Thêm ghi chú" };
                miNote.Click += (s, e) =>
                {
                    var mi = s as MenuItem;
                    var cmenu = mi.Parent as ContextMenu;
                    var target = cmenu.PlacementTarget as FrameworkElement;
                    var cell = FindVisualParent<DataGridCell>(target);
                    var row = FindVisualParent<DataGridRow>(cell);
                    var rec = row?.Item as TimekeepingRecord;
                    if (rec != null && rec.Attendance != null && capturedIndex < rec.Attendance.Count)
                    {
                        var att = rec.Attendance[capturedIndex];
                        var dlg = new NoteTimekeeping("Nhập ghi chú công của ngày " + capturedDay + "/" + capturedMonth, att.GhiChu ?? "");
                        dlg.Owner = Window.GetWindow(this);
                        if (dlg.ShowDialog() == true)
                        {
                            att.GhiChu = dlg.NoteText;
                            dgTimekeeping.Items.Refresh();
                        }
                    }
                    else
                    {
                        MessageBox.Show("Không thể thêm ghi chú: Dữ liệu không hợp lệ!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                };
                cm.Items.Add(miNote);

                var miOvertime = new MenuItem { Header = "⏰ Tăng ca" };
                miOvertime.Click += (s, e) =>
                {
                    var mi = s as MenuItem;
                    var cmenu = mi.Parent as ContextMenu;
                    var target = cmenu.PlacementTarget as FrameworkElement;
                    var cell = FindVisualParent<DataGridCell>(target);
                    var row = FindVisualParent<DataGridRow>(cell);
                    var rec = row?.Item as TimekeepingRecord;
                    if (rec != null && rec.Attendance != null && capturedIndex < rec.Attendance.Count)
                    {
                        var att = rec.Attendance[capturedIndex];
                        var dlg = new OvertimeDialog(att.SoGioTangCa, att.HeSoTangCa, att.OvertimeGhiChu ?? "");
                        dlg.Owner = Window.GetWindow(this);
                        if (dlg.ShowDialog() == true)
                        {
                            att.SoGioTangCa = dlg.SoGio;
                            att.HeSoTangCa = dlg.HeSo;
                            att.OvertimeGhiChu = dlg.GhiChu;
                            dgTimekeeping.Items.Refresh();
                        }
                    }
                    else
                    {
                        MessageBox.Show("Không thể thêm tăng ca: Dữ liệu không hợp lệ!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                };
                cm.Items.Add(miOvertime);

                col.CellStyle.Setters.Add(new Setter(FrameworkElement.ContextMenuProperty, cm));

                dgTimekeeping.Columns.Add(col);
            }
        }

        private static T FindVisualParent<T>(DependencyObject obj) where T : DependencyObject
        {
            while (obj != null)
            {
                if (obj is T) return (T)obj;
                obj = VisualTreeHelper.GetParent(obj);
            }
            return null;
        }

        private void LoadTimekeeping()
        {
            records.Clear();

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();

                var cmd = new SqlCommand(
                    "SELECT Id, IdNhanVien, Ngay, DiLam, DiTre, VeSom, SoGioDiTre, SoGioVeSom, GhiChu " +
                    "FROM ChamCong WHERE Ngay >= @StartDate AND Ngay <= @EndDate", conn);
                cmd.Parameters.AddWithValue("@StartDate", currentStartDate);
                cmd.Parameters.AddWithValue("@EndDate", currentEndDate);
                var reader = cmd.ExecuteReader();

                var dbRecords = new List<TimekeepingRecord>();
                while (reader.Read())
                {
                    dbRecords.Add(new TimekeepingRecord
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

                var cmdTangCa = new SqlCommand(
                    "SELECT Id, IdNhanVien, Ngay, SoGio, HeSo, GhiChu " +
                    "FROM TangCa WHERE Ngay >= @StartDate AND Ngay <= @EndDate", conn);
                cmdTangCa.Parameters.AddWithValue("@StartDate", currentStartDate);
                cmdTangCa.Parameters.AddWithValue("@EndDate", currentEndDate);
                reader = cmdTangCa.ExecuteReader();

                var dbTangCa = new List<OT>();
                while (reader.Read())
                {
                    dbTangCa.Add(new OT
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

                foreach (var emp in employees)
                {
                    var rec = new TimekeepingRecord
                    {
                        IdNhanVien = emp.Id,
                        NhanVien = emp,
                        Attendance = new List<AttendanceDay>()
                    };

                    for (int index = 0; index < currentNumDays; index++)
                    {
                        var date = currentStartDate.AddDays(index);
                        var existing = dbRecords.FirstOrDefault(r => r.IdNhanVien == emp.Id && r.Ngay.Date == date.Date);
                        var status = AttendanceStatus.None;
                        decimal soGioDiTre = 0;
                        decimal soGioVeSom = 0;
                        string ghiChu = null;

                        if (existing != null)
                        {
                            soGioDiTre = existing.SoGioDiTre;
                            soGioVeSom = existing.SoGioVeSom;
                            ghiChu = existing.GhiChu;

                            if (existing.DiLam)
                            {
                                status = AttendanceStatus.DiLam;
                            }
                            else if (existing.DiTre && soGioDiTre > 0)
                            {
                                status = AttendanceStatus.DiTre;
                            }
                            else if (existing.VeSom && soGioVeSom > 0)
                            {
                                status = AttendanceStatus.VeSom;
                            }
                            else
                            {
                                // Nếu số phút = 0 thì reset lại None
                                status = AttendanceStatus.None;
                                soGioDiTre = 0;
                                soGioVeSom = 0;
                            }
                        }

                        var existingTangCa = dbTangCa.FirstOrDefault(r => r.IdNhanVien == emp.Id && r.Ngay.Date == date.Date);

                        rec.Attendance.Add(new AttendanceDay
                        {
                            Id = existing?.Id ?? 0,
                            Ngay = date,
                            Status = status,
                            SoGioDiTre = soGioDiTre,
                            SoGioVeSom = soGioVeSom,
                            GhiChu = ghiChu,
                            OvertimeId = existingTangCa?.Id ?? 0,
                            SoGioTangCa = existingTangCa?.SoGio ?? 0,
                            HeSoTangCa = existingTangCa?.HeSo ?? 1.5m,
                            OvertimeGhiChu = existingTangCa?.GhiChu
                        });
                    }

                    records.Add(rec);
                }
            }

            dgTimekeeping.ItemsSource = null;
            dgTimekeeping.ItemsSource = records;
            txtTotalEmployees.Text = records.Count.ToString();
        }


        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            int month = (int)cbMonth.SelectedItem;
            int year = (int)cbYear.SelectedItem;

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        foreach (var rec in records)
                        {
                            foreach (var att in rec.Attendance)
                            {
                                // Kiểm tra giới hạn giá trị (giữ nguyên)
                                if (att.SoGioDiTre > 999.99m || att.SoGioVeSom > 999.99m || att.SoGioTangCa > 999.99m || att.HeSoTangCa > 9.99m)
                                {
                                    throw new Exception($"Giá trị không hợp lệ cho nhân viên {rec.NhanVien.Ten} ngày {att.Ngay:dd/MM/yyyy}: " +
                                        $"SoGioDiTre={att.SoGioDiTre}, SoGioVeSom={att.SoGioVeSom}, SoGioTangCa={att.SoGioTangCa}, HeSoTangCa={att.HeSoTangCa}");
                                }

                                // PHẦN CHẤM CÔNG (ChamCong) - SỬA LOGIC XÓA
                                var cmdCheck = new SqlCommand(
                                    "SELECT COUNT(*) FROM ChamCong WHERE IdNhanVien = @IdNhanVien AND Ngay = @Ngay", conn, transaction);
                                cmdCheck.Parameters.AddWithValue("@IdNhanVien", rec.IdNhanVien);
                                cmdCheck.Parameters.AddWithValue("@Ngay", att.Ngay);
                                int recordExists = (int)cmdCheck.ExecuteScalar();

                                if (att.Status == AttendanceStatus.None)
                                {
                                    // ✅ SỬA: Nếu Status = None, luôn DELETE nếu tồn tại (xóa hoàn toàn record)
                                    if (recordExists > 0)
                                    {
                                        var deleteCmd = new SqlCommand(
                                            "DELETE FROM ChamCong WHERE IdNhanVien = @IdNhanVien AND Ngay = @Ngay", conn, transaction);
                                        deleteCmd.Parameters.AddWithValue("@IdNhanVien", rec.IdNhanVien);
                                        deleteCmd.Parameters.AddWithValue("@Ngay", att.Ngay);
                                        deleteCmd.ExecuteNonQuery();
                                    }
                                    // Nếu không tồn tại, không làm gì (không INSERT)
                                }
                                else
                                {
                                    // Chỉ UPDATE nếu tồn tại, hoặc INSERT nếu không
                                    if (recordExists > 0)
                                    {
                                        var updateCmd = new SqlCommand(
                                            "UPDATE ChamCong SET DiLam = @DiLam, DiTre = @DiTre, VeSom = @VeSom, " +
                                            "SoGioDiTre = @SoGioDiTre, SoGioVeSom = @SoGioVeSom, GhiChu = @GhiChu " +
                                            "WHERE IdNhanVien = @IdNhanVien AND Ngay = @Ngay", conn, transaction);
                                        updateCmd.Parameters.AddWithValue("@IdNhanVien", rec.IdNhanVien);
                                        updateCmd.Parameters.AddWithValue("@Ngay", att.Ngay);
                                        updateCmd.Parameters.AddWithValue("@DiLam", att.Status == AttendanceStatus.DiLam);
                                        updateCmd.Parameters.AddWithValue("@DiTre", att.Status == AttendanceStatus.DiTre);
                                        updateCmd.Parameters.AddWithValue("@VeSom", att.Status == AttendanceStatus.VeSom);
                                        updateCmd.Parameters.AddWithValue("@SoGioDiTre", att.SoGioDiTre);
                                        updateCmd.Parameters.AddWithValue("@SoGioVeSom", att.SoGioVeSom);
                                        updateCmd.Parameters.AddWithValue("@GhiChu", (object)att.GhiChu ?? DBNull.Value);
                                        updateCmd.ExecuteNonQuery();
                                    }
                                    else
                                    {
                                        var insertCmd = new SqlCommand(
                                            "INSERT INTO ChamCong (IdNhanVien, Ngay, DiLam, DiTre, VeSom, SoGioDiTre, SoGioVeSom, GhiChu) " +
                                            "OUTPUT INSERTED.Id " +
                                            "VALUES (@IdNhanVien, @Ngay, @DiLam, @DiTre, @VeSom, @SoGioDiTre, @SoGioVeSom, @GhiChu)", conn, transaction);
                                        insertCmd.Parameters.AddWithValue("@IdNhanVien", rec.IdNhanVien);
                                        insertCmd.Parameters.AddWithValue("@Ngay", att.Ngay);
                                        insertCmd.Parameters.AddWithValue("@DiLam", att.Status == AttendanceStatus.DiLam);
                                        insertCmd.Parameters.AddWithValue("@DiTre", att.Status == AttendanceStatus.DiTre);
                                        insertCmd.Parameters.AddWithValue("@VeSom", att.Status == AttendanceStatus.VeSom);
                                        insertCmd.Parameters.AddWithValue("@SoGioDiTre", att.SoGioDiTre);
                                        insertCmd.Parameters.AddWithValue("@SoGioVeSom", att.SoGioVeSom);
                                        insertCmd.Parameters.AddWithValue("@GhiChu", (object)att.GhiChu ?? DBNull.Value);
                                        att.Id = (int)insertCmd.ExecuteScalar();
                                    }
                                }

                                // PHẦN TĂNG CA (TangCa) - GIỮ NGUYÊN (đã xử lý DELETE đúng nếu SoGioTangCa == 0)
                                var cmdCheckTangCa = new SqlCommand(
                                    "SELECT COUNT(*) FROM TangCa WHERE IdNhanVien = @IdNhanVien AND Ngay = @Ngay", conn, transaction);
                                cmdCheckTangCa.Parameters.AddWithValue("@IdNhanVien", rec.IdNhanVien);
                                cmdCheckTangCa.Parameters.AddWithValue("@Ngay", att.Ngay);
                                int tangCaExists = (int)cmdCheckTangCa.ExecuteScalar();

                                if (att.SoGioTangCa > 0)
                                {
                                    if (tangCaExists > 0)
                                    {
                                        var updateTangCa = new SqlCommand(
                                            "UPDATE TangCa SET SoGio = @SoGio, HeSo = @HeSo, GhiChu = @GhiChu " +
                                            "WHERE IdNhanVien = @IdNhanVien AND Ngay = @Ngay", conn, transaction);
                                        updateTangCa.Parameters.AddWithValue("@IdNhanVien", rec.IdNhanVien);
                                        updateTangCa.Parameters.AddWithValue("@Ngay", att.Ngay);
                                        updateTangCa.Parameters.AddWithValue("@SoGio", att.SoGioTangCa);
                                        updateTangCa.Parameters.AddWithValue("@HeSo", att.HeSoTangCa);
                                        updateTangCa.Parameters.AddWithValue("@GhiChu", (object)att.OvertimeGhiChu ?? DBNull.Value);
                                        updateTangCa.ExecuteNonQuery();
                                    }
                                    else
                                    {
                                        var insertTangCa = new SqlCommand(
                                            "INSERT INTO TangCa (IdNhanVien, Ngay, SoGio, HeSo, GhiChu) " +
                                            "OUTPUT INSERTED.Id " +
                                            "VALUES (@IdNhanVien, @Ngay, @SoGio, @HeSo, @GhiChu)", conn, transaction);
                                        insertTangCa.Parameters.AddWithValue("@IdNhanVien", rec.IdNhanVien);
                                        insertTangCa.Parameters.AddWithValue("@Ngay", att.Ngay);
                                        insertTangCa.Parameters.AddWithValue("@SoGio", att.SoGioTangCa);
                                        insertTangCa.Parameters.AddWithValue("@HeSo", att.HeSoTangCa);
                                        insertTangCa.Parameters.AddWithValue("@GhiChu", (object)att.OvertimeGhiChu ?? DBNull.Value);
                                        att.OvertimeId = (int)insertTangCa.ExecuteScalar();
                                    }
                                }
                                else if (tangCaExists > 0)
                                {
                                    var deleteTangCa = new SqlCommand(
                                        "DELETE FROM TangCa WHERE IdNhanVien = @IdNhanVien AND Ngay = @Ngay", conn, transaction);
                                    deleteTangCa.Parameters.AddWithValue("@IdNhanVien", rec.IdNhanVien);
                                    deleteTangCa.Parameters.AddWithValue("@Ngay", att.Ngay);
                                    deleteTangCa.ExecuteNonQuery();
                                }
                            }
                        }

                        transaction.Commit();
                        WriteLog($"Đã lưu dữ liệu chấm công & tăng ca cho kỳ {month}/{year} ({currentStartDate:dd/MM} - {currentEndDate:dd/MM})");
                        MessageBox.Show("Đã lưu dữ liệu chấm công và tăng ca!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                        foreach (var rec in records)
                        {
                            foreach (var att in rec.Attendance.Where(a => a.SoGioTangCa > 0))
                            {
                                WriteLog($"Lưu tăng ca cho nhân viên {rec.NhanVien.Ten} ngày {att.Ngay:dd/MM/yyyy}: {att.SoGioTangCa} giờ, hệ số {att.HeSoTangCa}, ghi chú: '{att.OvertimeGhiChu}'");
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        MessageBox.Show($"Lỗi khi lưu dữ liệu: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                        WriteLog($"Lỗi khi lưu dữ liệu: {ex.Message}");
                    }
                }
            }
        }

        // Trong BtnMarkPresent_Click:
        private void BtnMarkPresent_Click(object sender, RoutedEventArgs e)
        {
            var rec = dgTimekeeping.SelectedItem as TimekeepingRecord;
            if (rec == null)
            {
                MessageBox.Show("Vui lòng chọn một nhân viên trước!");
                return;
            }

            var dlg = new QuickMarkWindow();
            dlg.Owner = Window.GetWindow(this);
            dlg.PeriodStart = currentStartDate;
            dlg.PeriodEnd = currentEndDate;

            if (dlg.ShowDialog() == true)
            {
                // Không cần kiểm tra from/to nữa vì đã validate trong dialog
                for (int d = dlg.FromDay; d <= dlg.ToDay; d++)
                {
                    var att = rec.Attendance[d - 1];
                    att.Status = dlg.ExcludedDays.Contains(d) ? AttendanceStatus.None : AttendanceStatus.DiLam;
                }
                dgTimekeeping.Items.Refresh();
            }
        }

        // Trong BtnMarkLate_Click:
        private void BtnMarkLate_Click(object sender, RoutedEventArgs e)
        {
            var rec = dgTimekeeping.SelectedItem as TimekeepingRecord;
            if (rec == null)
            {
                MessageBox.Show("Vui lòng chọn một nhân viên trước!");
                return;
            }

            var dlg = new MarkLateEarlyWindow("Late");
            dlg.Owner = Window.GetWindow(this);
            dlg.PeriodStart = currentStartDate;
            dlg.PeriodEnd = currentEndDate;

            if (dlg.ShowDialog() == true)
            {
                try
                {
                    var days = dlg.SelectedDays;
                    var minutes = dlg.SelectedMinutes;

                    for (int i = 0; i < days.Count; i++)
                    {
                        int d = days[i];
                        var att = rec.Attendance[d - 1];

                        if (minutes[i] > 0)
                        {
                            att.Status = AttendanceStatus.DiTre;
                            att.SoGioDiTre = Math.Round(minutes[i] / 60m, 2);
                        }
                        else
                        {
                            // Nếu nhập 0 phút thì reset lại
                            att.Status = AttendanceStatus.None;
                            att.SoGioDiTre = 0;
                        }
                    }
                    dgTimekeeping.Items.Refresh();
                }
                catch
                {
                    MessageBox.Show("Lỗi định dạng dữ liệu!");
                }
            }
        }

        private void BtnMarkEarly_Click(object sender, RoutedEventArgs e)
        {
            var rec = dgTimekeeping.SelectedItem as TimekeepingRecord;
            if (rec == null)
            {
                MessageBox.Show("Vui lòng chọn một nhân viên trước!");
                return;
            }

            var dlg = new MarkLateEarlyWindow("Early");
            dlg.Owner = Window.GetWindow(this);
            dlg.PeriodStart = currentStartDate;
            dlg.PeriodEnd = currentEndDate;

            if (dlg.ShowDialog() == true)
            {
                try
                {
                    var days = dlg.SelectedDays;
                    var minutes = dlg.SelectedMinutes;

                    for (int i = 0; i < days.Count; i++)
                    {
                        int d = days[i];
                        var att = rec.Attendance[d - 1];

                        if (minutes[i] > 0)
                        {
                            att.Status = AttendanceStatus.VeSom;
                            att.SoGioVeSom = Math.Round(minutes[i] / 60m, 2);
                        }
                        else
                        {
                            // Nếu nhập 0 phút thì reset lại
                            att.Status = AttendanceStatus.None;
                            att.SoGioVeSom = 0;
                        }
                    }
                    dgTimekeeping.Items.Refresh();
                }
                catch
                {
                    MessageBox.Show("Lỗi định dạng dữ liệu!");
                }
            }
        }

        private void BtnClearAll_Click(object sender, RoutedEventArgs e)
        {
            var rec = dgTimekeeping.SelectedItem as TimekeepingRecord;
            if (rec == null) return;

            foreach (var att in rec.Attendance)
            {
                att.Status = AttendanceStatus.None;
                att.GhiChu = null;
                att.SoGioDiTre = 0;
                att.SoGioVeSom = 0;
                att.SoGioTangCa = 0;
                att.OvertimeGhiChu = null;
            }

            dgTimekeeping.Items.Refresh();
        }

        private void cbMonth_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdatePeriodAndLoad();
        }

        private void cbYear_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdatePeriodAndLoad();
        }

        private void MenuViewSummary_Click(object sender, RoutedEventArgs e)
        {
            var mi = sender as MenuItem;
            if (mi == null) return;

            var cm = mi.Parent as ContextMenu;
            if (cm == null) return;

            var target = cm.PlacementTarget as FrameworkElement;
            if (target == null) return;

            var cell = FindVisualParent<DataGridCell>(target);
            var row = FindVisualParent<DataGridRow>(cell);
            var rec = row?.Item as TimekeepingRecord;

            if (rec != null)
            {
                // Kiểm tra xem nhân viên có dữ liệu chấm công không (bất kỳ ngày nào có Status != None)
                bool hasData = rec.Attendance.Any(att => att.Status != AttendanceStatus.None);

                if (!hasData)
                {
                    MessageBox.Show("Không có dữ liệu chấm công", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                var dialog = new EmployeeSummaryDialog(rec.IdNhanVien, rec.NhanVien.Ten, currentStartDate, currentEndDate);
                dialog.Owner = Window.GetWindow(this);
                dialog.ShowDialog();
            }
            else
            {
                MessageBox.Show("Không thể hiển thị tổng hợp: Vui lòng chọn một nhân viên!",
                    "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private void WriteLog(string noiDung)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand(
                    "INSERT INTO LichSu (NoiDung, NgayGhi) VALUES (@NoiDung, GETDATE())", conn);
                cmd.Parameters.AddWithValue("@NoiDung", noiDung);
                cmd.ExecuteNonQuery();
            }
        }
    }

    public class RelayCommand : ICommand
    {
        private readonly Action<object> _execute;
        private readonly Func<object, bool> _canExecute;

        public RelayCommand(Action<object> execute, Func<object, bool> canExecute = null)
        {
            _execute = execute;
            _canExecute = canExecute;
        }

        public bool CanExecute(object parameter) => _canExecute == null || _canExecute(parameter);
        public void Execute(object parameter) => _execute(parameter);
        public event EventHandler CanExecuteChanged
        {
            add { CommandManager.RequerySuggested += value; }
            remove { CommandManager.RequerySuggested -= value; }
        }
    }


    public class StatusToRadioButtonConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value is AttendanceStatus status && parameter is AttendanceStatus paramStatus)
            {
                return status == paramStatus;
            }
            return false;
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value is bool isChecked && isChecked && parameter is AttendanceStatus paramStatus)
            {
                return paramStatus;
            }
            return AttendanceStatus.None;
        }
    }
    public class MultiGroupNameConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values.Length == 2 && values[0] is int idNhanVien && values[1] is int day)
            {
                return $"{idNhanVien}_{day}";
            }
            return "DefaultGroup";
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}