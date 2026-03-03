using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace QuanLyXuongInAn.Views.Dialogs
{
    public partial class QuickMarkWindow : Window
    {
        public int FromDay { get; private set; }
        public int ToDay { get; private set; }
        public List<int> ExcludedDays { get; private set; } = new List<int>();
        public DateTime PeriodStart { get; set; }
        public DateTime PeriodEnd { get; set; }

        public QuickMarkWindow()
        {
            InitializeComponent();
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(txtFrom.Text, out int from) || !int.TryParse(txtTo.Text, out int to))
            {
                MessageBox.Show("Vui lòng nhập số ngày hợp lệ!");
                return;
            }

            DateTime fromDt, toDt;
            try
            {
                // Nếu from >= 25, coi là tháng trước (PeriodStart)
                if (from >= 25)
                {
                    fromDt = new DateTime(PeriodStart.Year, PeriodStart.Month, from);
                }
                else
                {
                    // Nếu from < 25, coi là tháng hiện tại (PeriodEnd)
                    fromDt = new DateTime(PeriodEnd.Year, PeriodEnd.Month, from);
                }

                // Nếu to >= 25, coi là tháng trước (PeriodStart), nếu không thì tháng hiện tại (PeriodEnd)
                if (to >= 25)
                {
                    toDt = new DateTime(PeriodStart.Year, PeriodStart.Month, to);
                }
                else
                {
                    toDt = new DateTime(PeriodEnd.Year, PeriodEnd.Month, to);
                }
            }
            catch
            {
                MessageBox.Show("Ngày không hợp lệ trong kỳ chốt công nợ!");
                return;
            }

            // Kiểm tra khoảng ngày hợp lệ
            if (fromDt < PeriodStart || fromDt > PeriodEnd || toDt < PeriodStart || toDt > PeriodEnd || fromDt > toDt)
            {
                MessageBox.Show("Khoảng ngày không hợp lệ trong kỳ chốt công nợ!");
                return;
            }

            // Tính toán FromDay và ToDay dựa trên khoảng cách từ PeriodStart
            FromDay = (int)(fromDt - PeriodStart).TotalDays + 1;
            ToDay = (int)(toDt - PeriodStart).TotalDays + 1;

            // Xử lý ngày loại trừ (linh hoạt theo kỳ: nếu >=25 thì tháng trước, else tháng hiện tại)
            if (!string.IsNullOrWhiteSpace(txtExclude.Text))
            {
                List<int> indices = new List<int>();
                foreach (var exStr in txtExclude.Text.Split(','))
                {
                    if (int.TryParse(exStr.Trim(), out int exd) && exd > 0)
                    {
                        try
                        {
                            DateTime exDt;
                            if (exd >= 25)
                            {
                                // Ngày >=25: coi là tháng trước (PeriodStart)
                                exDt = new DateTime(PeriodStart.Year, PeriodStart.Month, exd);
                            }
                            else
                            {
                                // Ngày <25: tháng hiện tại (PeriodEnd)
                                exDt = new DateTime(PeriodEnd.Year, PeriodEnd.Month, exd);
                            }
                            if (exDt >= PeriodStart && exDt <= PeriodEnd)
                            {
                                int idx = (int)(exDt - PeriodStart).TotalDays + 1;
                                indices.Add(idx);
                            }
                        }
                        catch
                        {
                            // Bỏ qua ngày không hợp lệ
                        }
                    }
                }
                ExcludedDays = indices.Distinct().ToList(); // Loại bỏ trùng lặp nếu có
            }

            DialogResult = true;
            Close();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}