using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Linq;
using System.Windows.Controls;

namespace QuanLyXuongInAn.Views
{
    public partial class HistoryView : UserControl
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["DB"].ConnectionString;
        private readonly List<HistoryRecord> historyRecords = new List<HistoryRecord>();
        private List<int> years = new List<int>();
        private readonly int currentYear = DateTime.Now.Year;

        public HistoryView()
        {
            InitializeComponent();
            BuildYears();          // tạo dải năm 2025 -> hiện tại
            LoadComboBoxes();      // nạp dữ liệu cho Day/Month/Year
            LoadHistory();         // load dữ liệu ban đầu (không lọc)
        }

        private void BuildYears()
        {
            int start = 2025;
            if (currentYear >= start)
                years = Enumerable.Range(start, currentYear - start + 1).ToList();
            else
                years = new List<int>(); // nếu máy có năm hệ thống < 2025
        }

        private void LoadComboBoxes()
        {
            // NGÀY: placeholder + 1..31
            cbDay.ItemsSource = new List<string> { "NGÀY" }
                .Concat(Enumerable.Range(1, 31).Select(d => d.ToString()))
                .ToList();
            cbDay.SelectedIndex = 0;

            // THÁNG: placeholder + 1..12
            cbMonth.ItemsSource = new List<string> { "THÁNG" }
                .Concat(Enumerable.Range(1, 12).Select(m => m.ToString()))
                .ToList();
            cbMonth.SelectedIndex = 0;

            // NĂM: placeholder + 2025..currentYear
            cbYear.ItemsSource = new List<string> { "NĂM" }
                .Concat(years.Select(y => y.ToString()))
                .ToList();
            cbYear.SelectedIndex = 0;
        }

        /// <summary>
        /// Khi đã chọn THÁNG + NĂM cụ thể, co danh sách ngày về đúng DaysInMonth.
        /// Nếu còn placeholder => giữ 31 ngày để người dùng vẫn thấy đủ lựa chọn.
        /// </summary>
        private void UpdateDayComboBox()
        {
            // Nếu THÁNG/NĂM đang ở placeholder => giữ nguyên 31 ngày
            if (cbMonth.SelectedIndex <= 0 || cbYear.SelectedIndex <= 0)
                return;

            if (int.TryParse(cbMonth.SelectedItem.ToString(), out int month) &&
                int.TryParse(cbYear.SelectedItem.ToString(), out int year))
            {
                int daysInMonth = DateTime.DaysInMonth(year, month);

                var days = new List<string> { "NGÀY" };
                days.AddRange(Enumerable.Range(1, daysInMonth).Select(d => d.ToString()));
                cbDay.ItemsSource = days;
                cbDay.SelectedIndex = 0; // vẫn để placeholder là "NGÀY" (nghĩa là không lọc theo ngày)
            }
        }

        private static int? GetSelectedIntOrNull(ComboBox cb, string placeholder)
        {
            if (cb?.SelectedItem == null) return null;
            var s = cb.SelectedItem.ToString();
            if (string.Equals(s, placeholder, StringComparison.OrdinalIgnoreCase)) return null;
            return int.TryParse(s, out int val) ? val : (int?)null;
        }

        private void LoadHistory()
        {
            historyRecords.Clear();

            // Xây dựng điều kiện động
            var whereParts = new List<string> { "1=1" };
            var parameters = new List<SqlParameter>();

            int? year = GetSelectedIntOrNull(cbYear, "NĂM");
            int? month = GetSelectedIntOrNull(cbMonth, "THÁNG");
            int? day = GetSelectedIntOrNull(cbDay, "NGÀY");

            if (year.HasValue)
            {
                whereParts.Add("YEAR(NgayGhi) = @Year");
                parameters.Add(new SqlParameter("@Year", year.Value));
            }
            if (month.HasValue)
            {
                whereParts.Add("MONTH(NgayGhi) = @Month");
                parameters.Add(new SqlParameter("@Month", month.Value));
            }
            if (day.HasValue)
            {
                whereParts.Add("DAY(NgayGhi) = @Day");
                parameters.Add(new SqlParameter("@Day", day.Value));
            }
            if (!string.IsNullOrWhiteSpace(txtSearch.Text))
            {
                whereParts.Add("NoiDung LIKE @NoiDung");
                parameters.Add(new SqlParameter("@NoiDung", $"%{txtSearch.Text}%"));
            }

            string query = $"SELECT Id, NoiDung, NgayGhi FROM LichSu WHERE {string.Join(" AND ", whereParts)} ORDER BY Id DESC";

            using (SqlConnection conn = new SqlConnection(connectionString))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                if (parameters.Count > 0)
                    cmd.Parameters.AddRange(parameters.ToArray());

                conn.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        historyRecords.Add(new HistoryRecord
                        {
                            Id = reader.GetInt32(0),
                            NoiDung = reader.GetString(1),
                            NgayGhi = reader.GetDateTime(2)
                        });
                    }
                }
            }

            dgHistory.ItemsSource = null;
            dgHistory.ItemsSource = historyRecords;
            if (txtTotalRecords != null)
                txtTotalRecords.Text = historyRecords.Count.ToString();
        }

        // EVENTS
        private void CbMonth_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateDayComboBox();
            LoadHistory();
        }

        private void CbYear_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateDayComboBox();
            LoadHistory();
        }

        private void CbDay_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            LoadHistory();
        }

        private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            LoadHistory();
        }
    }

    public class HistoryRecord
    {
        public int Id { get; set; }
        public string NoiDung { get; set; }
        public DateTime NgayGhi { get; set; }
    }
}
