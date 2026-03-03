using QuanLyXuongInAn.Models;
using QuanLyXuongInAn.Views;
using QuanLyXuongInAn.Views.Dialogs;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace QuanLyXuongInAn
{
    public partial class MainWindow : Window
    {
        private readonly List<Button> menuButtons;

        public MainWindow()
        {
            InitializeComponent();
            var bitmap = Properties.Resources.logo; // đây là System.Drawing.Bitmap
            LogoImage.Source = Imaging.CreateBitmapSourceFromHBitmap(
                bitmap.GetHbitmap(),
                IntPtr.Zero,
                Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions());
            // Lưu danh sách các button menu, thay btnHistory bằng btnFolders
            menuButtons = new List<Button>
            {
                btnDashboard,
                btnCustomers,
                btnEmployees,
                btnOrders,
                btnInventory,
                btnTasks,
                btnFolders,
                btnHistory,
                btnPrices
            };


            string connStr = ConfigurationManager.ConnectionStrings["DB"].ConnectionString;
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();
            }

            MainContent.Content = new DashboardView();
            HighlightButton(btnDashboard); // Mặc định highlight Dashboard
        }

        private void HighlightButton(Button clickedButton)
        {
            // Reset tất cả về màu mặc định
            var defaultBrush = (Brush)FindResource("DefaultButtonBrush");
            foreach (var btn in menuButtons)
            {
                btn.Background = defaultBrush;
                btn.FontWeight = FontWeights.Normal;
            }

            // Set màu cho nút được click
            var highlightBrush = (Brush)FindResource("LightGrayBrush");
            clickedButton.Background = highlightBrush;
            clickedButton.FontWeight = FontWeights.Bold;
        }

        private void Dashboard_Click(object sender, RoutedEventArgs e)
        {
            MainContent.Content = new DashboardView();
            HighlightButton((Button)sender);
        }

        private void Customers_Click(object sender, RoutedEventArgs e)
        {
            MainContent.Content = new CustomersView();
            HighlightButton((Button)sender);
        }

        private void Employees_Click(object sender, RoutedEventArgs e)
        {
            MainContent.Content = new EmployeesView();
            HighlightButton((Button)sender);
        }

        private void Price_Click(object sender, RoutedEventArgs e)
        {
            MainContent.Content = new PriceList();
            HighlightButton((Button)sender);
        }

        private void Orders_Click(object sender, RoutedEventArgs e)
        {
            MainContent.Content = new OrdersView();
            HighlightButton((Button)sender);
        }

        private void Import_Click(object sender, RoutedEventArgs e)
        {
            MainContent.Content = new ImportView();
            HighlightButton((Button)sender);
        }

        private void Tasks_Click(object sender, RoutedEventArgs e)
        {
            MainContent.Content = new TimekeepingView();
            HighlightButton((Button)sender);
        }

        private void Folders_Click(object sender, RoutedEventArgs e)
        {
            MainContent.Content = new FoldersView();
            HighlightButton((Button)sender);
        }

        private void History_Click(object sender, RoutedEventArgs e)
        {
            MainContent.Content = new HistoryView();
            HighlightButton((Button)sender);
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            LoginWindow loginWindow = new LoginWindow();
            loginWindow.Show();
            this.Close(); // Close the current MainWindow
        }
    }
}