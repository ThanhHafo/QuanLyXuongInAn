using QuanLyXuongInAn.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Configuration;
using System.Data.SqlClient;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace QuanLyXuongInAn.Views
{
    public partial class AddImportDialog : Window, INotifyPropertyChanged
    {
        private readonly string _connectionString = ConfigurationManager.ConnectionStrings["DB"].ConnectionString;
        public ObservableCollection<Import> ImportItems { get; set; } = new ObservableCollection<Import>();
        private List<Material> _materials;
        private DateTime? _ngayNhap = DateTime.Now.Date;

        public event PropertyChangedEventHandler PropertyChanged;

        public DateTime? NgayNhap
        {
            get => _ngayNhap;
            set
            {
                _ngayNhap = value;
                OnPropertyChanged(nameof(NgayNhap));
            }
        }

        public AddImportDialog(List<Material> materials)
        {
            InitializeComponent();
            _materials = materials;

            // Set default NgayNhap to today
            NgayNhap = DateTime.Now.Date;

            // Binding danh sách vật liệu vào DataGrid ComboBox
            var comboColumn = dgImportItems.Columns[0] as DataGridComboBoxColumn;
            if (comboColumn != null)
            {
                comboColumn.ItemsSource = _materials;
            }

            dgImportItems.ItemsSource = ImportItems;

            // Load sẵn 100 dòng trống
            LoadEmptyRows(100);

            // Bind NgayNhap to DatePicker
            DataContext = this;
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateInput()) return;

            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    // Only save rows with valid data
                    var validItems = ImportItems.Where(item => item.VatLieuId != 0 && (item.SoLuong > 0 || item.TongTien > 0));
                    foreach (var item in validItems)
                    {
                        string query = @"INSERT INTO NhapHang (VatLieuId, SoLuong, TongTien, GhiChu, NgayNhap)
                                 VALUES (@VatLieuId, @SoLuong, @TongTien, @GhiChu, @NgayNhap)";
                        using (SqlCommand cmd = new SqlCommand(query, conn))
                        {
                            cmd.Parameters.AddWithValue("@VatLieuId", item.VatLieuId);
                            cmd.Parameters.AddWithValue("@SoLuong", item.SoLuong);
                            cmd.Parameters.AddWithValue("@TongTien", item.TongTien);

                            // Ghi chú có thể null
                            if (string.IsNullOrWhiteSpace(item.GhiChu))
                                cmd.Parameters.AddWithValue("@GhiChu", DBNull.Value);
                            else
                                cmd.Parameters.AddWithValue("@GhiChu", item.GhiChu);

                            cmd.Parameters.AddWithValue("@NgayNhap", NgayNhap.Value);
                            cmd.ExecuteNonQuery();
                        }
                    }

                    if (validItems.Any())
                    {
                        // 📝 Ghi vào lịch sử tổng
                        decimal tongTien = validItems.Sum(i => i.TongTien);
                        DateTime ngayNhap = NgayNhap.Value;
                        string logContent = $"Nhập hàng ngày {ngayNhap:dd/MM/yyyy}: {validItems.Count()} loại vật liệu, tổng tiền {tongTien:N0} VND";

                        SqlCommand logCmd = new SqlCommand("INSERT INTO LichSu (NoiDung, NgayGhi) VALUES (@NoiDung, @NgayGhi)", conn);
                        logCmd.Parameters.AddWithValue("@NoiDung", logContent);
                        logCmd.Parameters.AddWithValue("@NgayGhi", ngayNhap);
                        logCmd.ExecuteNonQuery();

                        MessageBox.Show("Đã lưu dữ liệu nhập hàng thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                        this.DialogResult = true;
                    }
                    else
                    {
                        MessageBox.Show("Không có dữ liệu hợp lệ để lưu.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khi lưu dữ liệu: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
        }

        private void LoadEmptyRows(int count)
        {
            ImportItems.Clear();
            for (int i = 0; i < count; i++)
            {
                ImportItems.Add(new Import
                {
                    Id = 0,             // chưa lưu DB
                    VatLieuId = 0,      // chưa chọn
                    SoLuong = 0,
                    TongTien = 0,
                    GhiChu = string.Empty,
                    NgayNhap = DateTime.Now.Date // Default to today
                });
            }
        }

        private bool ValidateInput()
        {
            // Validate NgayNhap
            if (!NgayNhap.HasValue)
            {
                MessageBox.Show("Vui lòng chọn ngày nhập hàng.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            // Validate only rows with data
            var itemsToValidate = ImportItems.Where(item => item.VatLieuId != 0 && (item.SoLuong > 0 || item.TongTien > 0));
            foreach (var item in itemsToValidate)
            {
                if (item.SoLuong <= 0)
                {
                    MessageBox.Show("Số lượng phải là số và lớn hơn 0.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
                if (item.TongTien <= 0)
                {
                    MessageBox.Show("Tổng tiền phải là số và lớn hơn 0.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
                // Additional check to ensure numeric input
                if (!int.TryParse(item.SoLuong.ToString(), out _) || !decimal.TryParse(item.TongTien.ToString(), out _))
                {
                    MessageBox.Show("Số lượng và tổng tiền phải là số hợp lệ.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
            }

            return true;
        }

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}