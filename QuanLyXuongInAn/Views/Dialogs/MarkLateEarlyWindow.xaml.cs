using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace QuanLyXuongInAn.Views.Dialogs
{
    public partial class MarkLateEarlyWindow : Window
    {
        public List<int> SelectedDays { get; private set; } = new List<int>();
        public List<decimal> SelectedMinutes { get; private set; } = new List<decimal>();
        public string Mode { get; private set; } // "Late" hoặc "Early"
        public DateTime PeriodStart { get; set; }
        public DateTime PeriodEnd { get; set; }

        public MarkLateEarlyWindow(string mode)
        {
            InitializeComponent();
            Mode = mode;
            lblTitle.Text = mode == "Late" ? "Nhập các ngày đi trễ (cách nhau bằng dấu ,):" : "Nhập các ngày về sớm (cách nhau bằng dấu ,):";
            lblMinutes.Text = mode == "Late" ? "Nhập số phút trễ tương ứng (cách nhau bằng dấu ,):" : "Nhập số phút về sớm tương ứng (cách nhau bằng dấu ,):";
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtDays.Text) || string.IsNullOrWhiteSpace(txtMinutes.Text))
            {
                MessageBox.Show("Vui lòng nhập cả ngày và số phút!");
                return;
            }

            try
            {
                var tempDays = txtDays.Text.Split(',')
                    .Select(x => int.TryParse(x.Trim(), out int d) ? d : -1)
                    .Where(d => d > 0)
                    .ToList();

                var tempMinutes = txtMinutes.Text.Split(',')
                    .Select(x => decimal.TryParse(x.Trim(), out decimal m) ? m : -1m)
                    .Where(m => m >= 0 && m <= 59994) // Giới hạn tối đa 59994 phút (~999.9 giờ)
                    .ToList();

                if (!tempDays.Any() || !tempMinutes.Any() || tempDays.Count != tempMinutes.Count)
                {
                    MessageBox.Show("Dữ liệu không hợp lệ: Số lượng ngày và phút phải khớp và không được để trống!");
                    return;
                }

                List<int> indices = new List<int>();
                for (int i = 0; i < tempDays.Count; i++)
                {
                    int dd = tempDays[i];
                    int targetMonth, targetYear;

                    // Xác định tháng và năm dựa trên ngày: 25+ là tháng trước, 1-24 là tháng hiện tại
                    if (dd >= 25)
                    {
                        targetMonth = PeriodStart.Month;
                        targetYear = PeriodStart.Year;
                    }
                    else
                    {
                        targetMonth = PeriodEnd.Month;
                        targetYear = PeriodEnd.Year;
                    }

                    DateTime dayDt;
                    try
                    {
                        dayDt = new DateTime(targetYear, targetMonth, dd);
                    }
                    catch
                    {
                        MessageBox.Show($"Ngày {dd} không hợp lệ trong tháng {targetMonth}/{targetYear}!");
                        return;
                    }

                    if (dayDt < PeriodStart || dayDt > PeriodEnd)
                    {
                        MessageBox.Show($"Ngày {dd}/{targetMonth} không hợp lệ trong kỳ ({PeriodStart:dd/MM} - {PeriodEnd:dd/MM})!");
                        return;
                    }

                    int index = (int)(dayDt - PeriodStart).TotalDays + 1;
                    indices.Add(index);
                }

                SelectedDays = indices;
                SelectedMinutes = tempMinutes;

                DialogResult = true;
                Close();
            }
            catch
            {
                MessageBox.Show("Lỗi định dạng dữ liệu! Vui lòng nhập số hợp lệ.");
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}