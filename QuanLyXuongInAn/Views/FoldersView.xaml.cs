using QuanLyXuongInAn.Models;
using QuanLyXuongInAn.Views.Dialogs;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace QuanLyXuongInAn.Views
{
    public partial class FoldersView : UserControl
    {
        private readonly string rootPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "PTL");
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["DB"].ConnectionString;
        private List<Document> documents = new List<Document>();
        private List<Document> _allDocuments = new List<Document>();
        private string currentFolderPath;

        public FoldersView()
        {
            InitializeComponent();
            Directory.CreateDirectory(rootPath);
            LoadDocuments();
            UpdateFolderView();
            LoadYears();
            UpdateCounts();
            cbViewMode.SelectedIndex = 0; // Default to grid view
            this.KeyDown += FoldersView_KeyDown; // Thêm sự kiện KeyDown để xử lý Ctrl+V
        }

        private void LoadYears()
        {
            int startYear = 2025; // năm bắt đầu công ty
            int currentYear = DateTime.Now.Year;

            var years = new List<object> { "Năm" }
                .Concat(Enumerable.Range(startYear, currentYear - startYear + 1)
                .Cast<object>())
                .ToList();

            cbYear.ItemsSource = years;
            cbYear.SelectedItem = "Năm";
        }

        private void FoldersView_KeyDown(object sender, KeyEventArgs e)
        {
            // Kiểm tra nếu phím Ctrl+V được nhấn
            if (e.Key == Key.V && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            {
                HandlePastedItems();
                e.Handled = true;
            }
        }

        private void HandlePastedItems()
        {
            try
            {
                // Lấy dữ liệu từ clipboard
                if (Clipboard.ContainsFileDropList())
                {
                    var fileDropList = Clipboard.GetFileDropList();
                    foreach (string itemPath in fileDropList)
                    {
                        string destFolderPath = Path.Combine(rootPath, Path.GetFileName(itemPath));

                        if (Directory.Exists(itemPath))
                        {
                            // Xử lý thư mục
                            if (Directory.Exists(destFolderPath))
                            {
                                MessageBox.Show($"Thư mục '{Path.GetFileName(itemPath)}' đã tồn tại trong ứng dụng.");
                                continue;
                            }

                            // Sao chép thư mục và các tệp bên trong
                            CopyDirectory(itemPath, destFolderPath);

                            // Cập nhật cơ sở dữ liệu cho các tệp trong thư mục
                            foreach (string file in Directory.GetFiles(itemPath, "*", SearchOption.AllDirectories))
                            {
                                string relativePath = file.Substring(itemPath.Length + 1);
                                string destFilePath = Path.Combine(destFolderPath, relativePath);
                                DateTime create = File.GetCreationTime(destFilePath);
                                DateTime mod = File.GetLastWriteTime(destFilePath);
                                InsertDocument(destFilePath, Path.GetFileName(file), create, mod);
                            }
                        }
                        else if (File.Exists(itemPath))
                        {
                            // Xử lý tệp tin (nếu không có thư mục được chọn, đặt vào thư mục đầu tiên)
                            string targetFolder = GetFolders().Any() ? GetFolders().First() : rootPath;
                            HandleDroppedFiles(targetFolder, new[] { itemPath });
                        }
                    }

                    LoadDocuments();
                    UpdateFolderView();
                    UpdateCounts();
                    if (!string.IsNullOrEmpty(currentFolderPath))
                    {
                        SelectFolder(currentFolderPath, Path.GetFileName(currentFolderPath));
                    }
                }
                else
                {
                    MessageBox.Show("Clipboard không chứa tệp tin hoặc thư mục nào.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi dán: {ex.Message}");
            }
        }

        private void BtnNewFolder_Click(object sender, RoutedEventArgs e)
        {
            NewFolderDialog dialog = new NewFolderDialog(dialogTitle: "Tạo thư mục mới", instructionText: "Nhập tên thư mục:");
            if (dialog.ShowDialog() == true)
            {
                string name = dialog.FolderName;
                if (string.IsNullOrWhiteSpace(name)) return;

                string fullPath = Path.Combine(rootPath, name);
                if (Directory.Exists(fullPath))
                {
                    MessageBox.Show("Thư mục đã tồn tại.");
                    return;
                }

                Directory.CreateDirectory(fullPath);
                UpdateFolderView();
                UpdateCounts();
            }
        }

        private void LoadDocuments()
        {
            documents.Clear();

            // Tạo bảng nếu chưa tồn tại (chỉ chạy lần đầu)
            CreateTableIfNotExists();

            // Load documents from the database
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand("SELECT * FROM TaiLieu", conn);
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        documents.Add(new Document
                        {
                            Id = (int)reader["Id"],
                            DuongDan = reader["DuongDan"].ToString(),
                            Ten = reader["Ten"].ToString(),
                            NgayTao = (DateTime)reader["NgayTao"],
                            NgayChinhSua = reader["NgayChinhSua"] is DBNull ? null : (DateTime?)reader["NgayChinhSua"]
                        });
                    }
                }
            }

            // Synchronize file system with database
            if (Directory.Exists(rootPath))
            {
                // Get all files in the PTL folder and its subfolders
                var supportedExtensions = new List<string> { ".doc", ".docx", ".pdf", ".txt", ".pptx", ".jpg", ".jpeg", ".png", ".bmp", ".webp", ".xlsx" };
                var allFiles = Directory.GetFiles(rootPath, "*.*", SearchOption.AllDirectories)
                                       .Where(f => supportedExtensions.Contains(Path.GetExtension(f)?.ToLower()))
                                       .ToList();

                foreach (var filePath in allFiles)
                {
                    // Check if the file is already in the database
                    if (!documents.Any(d => d.DuongDan == filePath))
                    {
                        // Add new file to the database
                        string fileName = Path.GetFileName(filePath);
                        DateTime create = File.GetCreationTime(filePath);
                        DateTime mod = File.GetLastWriteTime(filePath);
                        InsertDocument(filePath, fileName, create, mod);
                        // Add to the documents list
                        documents.Add(new Document
                        {
                            DuongDan = filePath,
                            Ten = fileName,
                            NgayTao = create,
                            NgayChinhSua = mod
                        });
                    }
                }

                // Remove database entries for files that no longer exist
                var docsToRemove = documents.Where(d => !File.Exists(d.DuongDan)).ToList();
                foreach (var doc in docsToRemove)
                {
                    using (SqlConnection conn = new SqlConnection(connectionString))
                    {
                        conn.Open();
                        SqlCommand cmd = new SqlCommand("DELETE FROM TaiLieu WHERE DuongDan = @dd", conn);
                        cmd.Parameters.AddWithValue("@dd", doc.DuongDan);
                        cmd.ExecuteNonQuery();
                    }
                    documents.Remove(doc);
                }
            }

            _allDocuments = new List<Document>(documents);
        }

        // Method mới: Tạo bảng nếu chưa tồn tại
        private void CreateTableIfNotExists()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string createTableSql = @"
                        IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='TaiLieu' AND xtype='U')
                        CREATE TABLE TaiLieu(
                            Id INT IDENTITY(1,1) PRIMARY KEY,
                            DuongDan VARCHAR(200),
                            Ten NVARCHAR(50),
                            NgayTao DATE NOT NULL,
                            NgayChinhSua DATE
                        )";
                    SqlCommand cmd = new SqlCommand(createTableSql, conn);
                    cmd.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                // Log lỗi nếu cần (hoặc throw lên UI)
                MessageBox.Show($"Lỗi khi tạo bảng TaiLieu: {ex.Message}", "Lỗi DB", MessageBoxButton.OK, MessageBoxImage.Error);
                // Có thể throw ex; để app crash và debug, hoặc xử lý graceful
            }
        }

        private void CbDateFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!string.IsNullOrEmpty(currentFolderPath))
            {
                SelectFolder(currentFolderPath, Path.GetFileName(currentFolderPath));
            }
        }

        private List<string> GetFolders()
        {
            var dbFolders = documents.Select(d => Path.GetDirectoryName(d.DuongDan))
                                    .Distinct()
                                    .Where(dir => Path.GetDirectoryName(dir) == rootPath)
                                    .ToList();
            var diskFolders = Directory.Exists(rootPath) ? Directory.GetDirectories(rootPath).ToList() : new List<string>();
            return dbFolders.Union(diskFolders).Distinct().OrderBy(f => Path.GetFileName(f)).ToList();
        }

        private void UpdateFolderView()
        {
            var folders = GetFolders().Select(f => new
            {
                Name = Path.GetFileName(f),
                Path = f,
                ItemCount = documents.Count(d => Path.GetDirectoryName(d.DuongDan) == f),
                CreatedDate = Directory.Exists(f) ? Directory.GetCreationTime(f) : documents.Where(d => Path.GetDirectoryName(d.DuongDan) == f).Min(d => d.NgayTao),
                ModifiedDate = Directory.Exists(f) ? Directory.GetLastWriteTime(f) : documents.Where(d => Path.GetDirectoryName(d.DuongDan) == f).Max(d => d.NgayChinhSua ?? d.NgayTao)
            }).ToList();

            icFolders.ItemsSource = folders;
            lvFolders.ItemsSource = folders;
        }

        private void InsertDocument(string duongDan, string ten, DateTime ngayTao, DateTime? ngayChinhSua)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand("INSERT INTO TaiLieu (DuongDan, Ten, NgayTao, NgayChinhSua) VALUES (@dd, @ten, @nt, @ncs)", conn);
                cmd.Parameters.AddWithValue("@dd", duongDan);
                cmd.Parameters.AddWithValue("@ten", ten);
                cmd.Parameters.AddWithValue("@nt", ngayTao);
                cmd.Parameters.AddWithValue("@ncs", (object)ngayChinhSua ?? DBNull.Value);
                cmd.ExecuteNonQuery();
            }
        }

        private void UpdateDocument(string duongDan, string ten, DateTime ngayTao, DateTime? ngayChinhSua)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                SqlCommand cmd = new SqlCommand("UPDATE TaiLieu SET Ten = @ten, NgayTao = @nt, NgayChinhSua = @ncs WHERE DuongDan = @dd", conn);
                cmd.Parameters.AddWithValue("@dd", duongDan);
                cmd.Parameters.AddWithValue("@ten", ten);
                cmd.Parameters.AddWithValue("@nt", ngayTao);
                cmd.Parameters.AddWithValue("@ncs", (object)ngayChinhSua ?? DBNull.Value);
                cmd.ExecuteNonQuery();
            }
        }

        private void Folder_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is Border border && border.Tag is object folder)
            {
                var folderInfo = (dynamic)folder;
                SelectFolder(folderInfo.Path, folderInfo.Name);
            }
        }

        private void ListView_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (lvFolders.SelectedItem is object folder)
            {
                var folderInfo = (dynamic)folder;
                SelectFolder(folderInfo.Path, folderInfo.Name);
            }
        }

        private void SelectFolder(string folderPath, string folderName)
        {
            currentFolderPath = folderPath;
            txtSelectedFolder.Text = folderName;
            spFiles.Children.Clear();

            var docsInFolder = _allDocuments.Where(d => Path.GetDirectoryName(d.DuongDan) == folderPath).ToList();

            if (cbYear.SelectedItem is ComboBoxItem selectedYear && selectedYear.Content.ToString() != "Năm")
            {
                if (int.TryParse(selectedYear.Content.ToString(), out int year))
                {
                    docsInFolder = docsInFolder.Where(d => d.NgayTao.Year == year).ToList();
                }
            }

            if (cbMonth.SelectedItem is ComboBoxItem selectedMonth && selectedMonth.Content.ToString() != "Tháng")
            {
                if (int.TryParse(selectedMonth.Content.ToString(), out int month))
                {
                    docsInFolder = docsInFolder.Where(d => d.NgayTao.Month == month).ToList();
                }
            }

            if (cbDay.SelectedItem is ComboBoxItem selectedDay && selectedDay.Content.ToString() != "Ngày")
            {
                if (int.TryParse(selectedDay.Content.ToString(), out int day))
                {
                    docsInFolder = docsInFolder.Where(d => d.NgayTao.Day == day).ToList();
                }
            }

            foreach (var doc in docsInFolder.OrderBy(d => d.Ten))
            {
                if (doc == null || string.IsNullOrEmpty(doc.Ten)) continue;

                Border fileBorder = new Border { Style = (Style)FindResource("FileItemStyle") };
                StackPanel sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                sp.MouseDown += (s, evt) =>
                {
                    if (evt.ClickCount == 2)
                    {
                        OpenFile(doc.DuongDan);
                        evt.Handled = true;
                    }
                };
                sp.MouseRightButtonDown += (s, evt) => File_MouseRightButtonDown(s, evt, doc);

                var icon = new ContentControl
                {
                    ContentTemplate = (DataTemplate)FindResource("FileIconTemplate"),
                    Width = 24,
                    Height = 24,
                    Margin = new Thickness(0, 0, 12, 0)
                };

                TextBlock nameText = new TextBlock
                {
                    Text = doc.Ten,
                    FontSize = 13,
                    Foreground = (Brush)FindResource("TextPrimary"),
                    VerticalAlignment = VerticalAlignment.Center,
                    TextWrapping = TextWrapping.Wrap,  // Thêm để wrap nếu dài
                    MaxWidth = 200
                };
                TextBlock dateText = new TextBlock
                {
                    Text = doc.NgayTao.ToString("dd/MM/yyyy"),
                    FontSize = 11,
                    Foreground = (Brush)FindResource("TextSecondary"),
                    Margin = new Thickness(20, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };

                sp.Children.Add(icon);
                sp.Children.Add(nameText);
                sp.Children.Add(dateText);
                fileBorder.Child = sp;
                fileBorder.Tag = doc;
                spFiles.Children.Add(fileBorder);
            }
        }

        private void File_MouseRightButtonDown(object sender, MouseButtonEventArgs e, Document doc)
        {
            ContextMenu menu = new ContextMenu { Style = (Style)FindResource("ModernContextMenu") };

            MenuItem openItem = new MenuItem { Header = "📄 Mở tệp tin" };
            openItem.Click += (s, evt) => OpenFile(doc.DuongDan);
            menu.Items.Add(openItem);

            MenuItem renameItem = new MenuItem { Header = "✏️ Đổi tên" };
            renameItem.Click += (s, evt) => RenameFile(doc);
            menu.Items.Add(renameItem);

            MenuItem copyItem = new MenuItem { Header = "📋 Sao chép" };
            copyItem.Click += (s, evt) => CopyFile(doc);
            menu.Items.Add(copyItem);

            MenuItem deleteItem = new MenuItem { Header = "🗑️ Xóa tệp tin" };
            deleteItem.Click += (s, evt) => DeleteFile(doc);
            menu.Items.Add(deleteItem);

            if (sender is FrameworkElement element)
            {
                element.ContextMenu = menu;
                menu.IsOpen = true;
            }
            e.Handled = true;
        }

        private void RenameFile(Document doc)
        {
            NewFolderDialog dialog = new NewFolderDialog(
                initialName: doc.Ten,
                dialogTitle: "Đổi tên tệp tin",
                instructionText: "Nhập tên tệp tin:");
            if (dialog.ShowDialog() == true)
            {
                string newName = dialog.FolderName;
                if (string.IsNullOrWhiteSpace(newName)) return;

                string extension = Path.GetExtension(doc.DuongDan);
                if (!newName.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
                {
                    newName += extension; // Preserve the file extension
                }

                string newPath = Path.Combine(Path.GetDirectoryName(doc.DuongDan), newName);
                if (File.Exists(newPath))
                {
                    MessageBox.Show("Tệp tin đã tồn tại.");
                    return;
                }

                try
                {
                    File.Move(doc.DuongDan, newPath);
                    UpdateDocument(doc.DuongDan, newName, doc.NgayTao, DateTime.Now);
                    LoadDocuments();
                    SelectFolder(currentFolderPath, Path.GetFileName(currentFolderPath));
                    UpdateCounts();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Lỗi khi đổi tên tệp tin: {ex.Message}");
                }
            }
        }

        private void CopyFile(Document doc)
        {
            try
            {
                // Create a StringCollection with the file path
                var fileDropList = new System.Collections.Specialized.StringCollection { doc.DuongDan };
                // Copy the file to the clipboard as a file drop list
                Clipboard.SetFileDropList(fileDropList);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi sao chép tệp tin vào clipboard: {ex.Message}");
            }
        }

        private void DeleteFile(Document doc)
        {
            if (MessageBox.Show($"Bạn có chắc chắn muốn xóa tệp tin '{doc.Ten}'?", "Xác nhận xóa", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                try
                {
                    using (SqlConnection conn = new SqlConnection(connectionString))
                    {
                        conn.Open();
                        SqlCommand cmd = new SqlCommand("DELETE FROM TaiLieu WHERE DuongDan = @dd", conn);
                        cmd.Parameters.AddWithValue("@dd", doc.DuongDan);
                        cmd.ExecuteNonQuery();
                    }

                    File.Delete(doc.DuongDan);
                    LoadDocuments();
                    SelectFolder(currentFolderPath, Path.GetFileName(currentFolderPath));
                    UpdateCounts();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Lỗi khi xóa tệp tin: {ex.Message}");
                }
            }
        }

        private void OpenFile(string filePath)
        {
            var supportedExtensions = new List<string> { ".doc", ".docx", ".pdf", ".txt", ".pptx", ".jpg", ".jpeg", ".png", ".bmp", ".webp", ".xlsx" };
            string extension = Path.GetExtension(filePath)?.ToLower();

            if (!supportedExtensions.Contains(extension))
            {
                MessageBox.Show("Chỉ hỗ trợ mở các tệp tài liệu (.doc, .docx, .pdf, .txt, .pptx, .xlsx) và hình ảnh (.webp, .jpg, .jpeg, .png, .bmp).");
                return;
            }

            if (!File.Exists(filePath))
            {
                MessageBox.Show("Tệp tin không tồn tại.");
                return;
            }

            try
            {
                ProcessStartInfo processInfo = new ProcessStartInfo
                {
                    FileName = filePath,
                    UseShellExecute = true
                };
                Process.Start(processInfo);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi mở tệp tin: {ex.Message}");
            }
        }

        private void BtnUpload_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(currentFolderPath))
            {
                MessageBox.Show("Vui lòng chọn thư mục trước khi tải lên.");
                return;
            }
            UploadToFolder(currentFolderPath);
        }

        private void BtnUploadToFolder_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(currentFolderPath)) return;
            UploadToFolder(currentFolderPath);
        }

        private void UploadToFolder(string folderPath)
        {
            Microsoft.Win32.OpenFileDialog dlg = new Microsoft.Win32.OpenFileDialog { Multiselect = true };
            if (dlg.ShowDialog() != true) return;

            if (!Directory.Exists(folderPath))
            {
                Directory.CreateDirectory(folderPath);
            }

            foreach (var file in dlg.FileNames)
            {
                string dest = Path.Combine(folderPath, Path.GetFileName(file));
                if (File.Exists(dest))
                {
                    if (MessageBox.Show("Tệp tin đã tồn tại, có ghi đè không?", "Xác nhận", MessageBoxButton.YesNo) == MessageBoxResult.No)
                        continue;
                }
                File.Copy(file, dest, true);
                DateTime create = File.GetCreationTime(dest);
                DateTime mod = File.GetLastWriteTime(dest);
                var existingDoc = documents.FirstOrDefault(d => d.DuongDan == dest);
                if (existingDoc != null)
                {
                    UpdateDocument(dest, Path.GetFileName(file), create, mod);
                }
                else
                {
                    InsertDocument(dest, Path.GetFileName(file), create, mod);
                }
            }
            LoadDocuments();
            SelectFolder(folderPath, Path.GetFileName(folderPath));
            UpdateFolderView();
            UpdateCounts();
        }

        private void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            LoadDocuments();
            UpdateFolderView();
            UpdateCounts();
            if (!string.IsNullOrEmpty(currentFolderPath))
            {
                SelectFolder(currentFolderPath, Path.GetFileName(currentFolderPath));
            }
        }

        private void CbViewMode_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cbViewMode.SelectedItem is ComboBoxItem item)
            {
                string mode = item.Tag.ToString();
                icFolders.Visibility = mode == "Grid" ? Visibility.Visible : Visibility.Collapsed;
                lvFolders.Visibility = mode == "List" ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            string searchText = txtSearch.Text.ToLower();
            if (string.IsNullOrEmpty(currentFolderPath))
            {
                spFiles.Children.Clear();
                return;
            }

            var docsInFolder = _allDocuments
                .Where(d => Path.GetDirectoryName(d.DuongDan) == currentFolderPath)
                .Where(d => d.Ten.ToLower().Contains(searchText))
                .ToList();

            spFiles.Children.Clear();
            foreach (var doc in docsInFolder.OrderBy(d => d.Ten))
            {
                if (doc == null || string.IsNullOrEmpty(doc.Ten)) continue;

                Border fileBorder = new Border { Style = (Style)FindResource("FileItemStyle") };
                StackPanel sp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                sp.MouseDown += (s, evt) =>
                {
                    if (evt.ClickCount == 2)
                    {
                        OpenFile(doc.DuongDan);
                        evt.Handled = true;
                    }
                };
                sp.MouseRightButtonDown += (s, evt) => File_MouseRightButtonDown(s, evt, doc);

                var icon = new ContentControl
                {
                    ContentTemplate = (DataTemplate)FindResource("FileIconTemplate"),
                    Width = 24,
                    Height = 24,
                    Margin = new Thickness(0, 0, 12, 0)
                };

                TextBlock nameText = new TextBlock
                {
                    Text = doc.Ten,
                    FontSize = 13,
                    Foreground = (Brush)FindResource("TextPrimary"),
                    VerticalAlignment = VerticalAlignment.Center,
                    MaxWidth = 200
                };
                TextBlock dateText = new TextBlock
                {
                    Text = doc.NgayTao.ToString("dd/MM/yyyy"),
                    FontSize = 11,
                    Foreground = (Brush)FindResource("TextSecondary"),
                    Margin = new Thickness(20, 0, 0, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };

                sp.Children.Add(icon);
                sp.Children.Add(nameText);
                sp.Children.Add(dateText);
                fileBorder.Child = sp;
                fileBorder.Tag = doc;
                spFiles.Children.Add(fileBorder);
            }
        }

        private void UpdateCounts()
        {
            txtFolderCount.Text = $"{GetFolders().Count} thư mục";
            txtFileCount.Text = $"{documents.Count} tệp tin";
        }

        private void Folder_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is Border border && border.Tag is object folder)
            {
                var folderInfo = (dynamic)folder;
                ContextMenu menu = new ContextMenu { Style = (Style)FindResource("ModernContextMenu") };

                MenuItem openItem = new MenuItem { Header = "📂 Mở thư mục" };
                openItem.Click += (s, evt) => SelectFolder(folderInfo.Path, folderInfo.Name);
                menu.Items.Add(openItem);

                MenuItem renameItem = new MenuItem { Header = "✏️ Đổi tên" };
                renameItem.Click += (s, evt) => RenameFolder(folderInfo.Path, folderInfo.Name);
                menu.Items.Add(renameItem);

                MenuItem deleteItem = new MenuItem { Header = "🗑️ Xóa thư mục" };
                deleteItem.Click += (s, evt) => DeleteFolder(folderInfo.Path);
                menu.Items.Add(deleteItem);

                MenuItem copyItem = new MenuItem { Header = "📋 Sao chép" };
                copyItem.Click += (s, evt) => CopyFolder(folderInfo.Path);
                menu.Items.Add(copyItem);

                border.ContextMenu = menu;
                menu.IsOpen = true;
                e.Handled = true;
            }
        }

        private void RenameFolder(string folderPath, string currentName)
        {
            NewFolderDialog dialog = new NewFolderDialog(
                initialName: currentName,
                dialogTitle: "Đổi tên thư mục",
                instructionText: "Nhập tên thư mục:");
            if (dialog.ShowDialog() == true)
            {
                string newName = dialog.FolderName;
                if (string.IsNullOrWhiteSpace(newName)) return;

                string newPath = Path.Combine(rootPath, newName);
                if (Directory.Exists(newPath))
                {
                    MessageBox.Show("Thư mục đã tồn tại.");
                    return;
                }

                try
                {
                    Directory.Move(folderPath, newPath);

                    var docsToUpdate = documents.Where(d => Path.GetDirectoryName(d.DuongDan) == folderPath).ToList();
                    foreach (var doc in docsToUpdate)
                    {
                        string oldPath = doc.DuongDan;
                        string newDocPath = Path.Combine(newPath, Path.GetFileName(doc.DuongDan));
                        // Cập nhật đường dẫn trong DB (cần sửa đường dẫn cũ thành mới)
                        using (SqlConnection conn = new SqlConnection(connectionString))
                        {
                            conn.Open();
                            SqlCommand cmd = new SqlCommand("UPDATE TaiLieu SET DuongDan = @newdd WHERE DuongDan = @olddd", conn);
                            cmd.Parameters.AddWithValue("@newdd", newDocPath);
                            cmd.Parameters.AddWithValue("@olddd", oldPath);
                            cmd.ExecuteNonQuery();
                        }
                    }

                    LoadDocuments();
                    UpdateFolderView();
                    UpdateCounts();
                    if (currentFolderPath == folderPath)
                    {
                        SelectFolder(newPath, newName);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Lỗi khi đổi tên thư mục: {ex.Message}");
                }
            }
        }

        private void DeleteFolder(string folderPath)
        {
            if (MessageBox.Show("Bạn có chắc chắn muốn xóa thư mục này và tất cả tệp tin bên trong?", "Xác nhận xóa", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                try
                {
                    var docsToDelete = documents.Where(d => Path.GetDirectoryName(d.DuongDan) == folderPath).ToList();
                    using (SqlConnection conn = new SqlConnection(connectionString))
                    {
                        conn.Open();
                        foreach (var doc in docsToDelete)
                        {
                            SqlCommand cmd = new SqlCommand("DELETE FROM TaiLieu WHERE DuongDan = @dd", conn);
                            cmd.Parameters.AddWithValue("@dd", doc.DuongDan);
                            cmd.ExecuteNonQuery();
                        }
                    }

                    Directory.Delete(folderPath, true);

                    LoadDocuments();
                    UpdateFolderView();
                    UpdateCounts();
                    if (currentFolderPath == folderPath)
                    {
                        currentFolderPath = null;
                        txtSelectedFolder.Text = "Chọn thư mục để xem";
                        spFiles.Children.Clear();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Lỗi khi xóa thư mục: {ex.Message}");
                }
            }
        }

        private void CopyFolder(string folderPath)
        {
            NewFolderDialog dialog = new NewFolderDialog(
                dialogTitle: "Sao chép thư mục",
                instructionText: "Nhập tên thư mục:");
            if (dialog.ShowDialog() == true)
            {
                string newFolderName = dialog.FolderName;
                if (string.IsNullOrWhiteSpace(newFolderName)) return;

                string newFolderPath = Path.Combine(rootPath, newFolderName);
                if (Directory.Exists(newFolderPath))
                {
                    MessageBox.Show("Thư mục đã tồn tại.");
                    return;
                }

                try
                {
                    CopyDirectory(folderPath, newFolderPath);

                    var docsToCopy = documents.Where(d => Path.GetDirectoryName(d.DuongDan) == folderPath).ToList();
                    foreach (var doc in docsToCopy)
                    {
                        string newDocPath = Path.Combine(newFolderPath, Path.GetFileName(doc.DuongDan));
                        InsertDocument(newDocPath, doc.Ten, doc.NgayTao, doc.NgayChinhSua);
                    }

                    LoadDocuments();
                    UpdateFolderView();
                    UpdateCounts();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Lỗi khi sao chép thư mục: {ex.Message}");
                }
            }
        }

        private void CopyDirectory(string sourceDir, string destDir)
        {
            Directory.CreateDirectory(destDir);
            foreach (string file in Directory.GetFiles(sourceDir))
            {
                string destFile = Path.Combine(destDir, Path.GetFileName(file));
                File.Copy(file, destFile, true);
            }
            // Hỗ trợ sao chép thư mục con (nếu cần trong tương lai)
            foreach (string subDir in Directory.GetDirectories(sourceDir))
            {
                string destSubDir = Path.Combine(destDir, Path.GetFileName(subDir));
                CopyDirectory(subDir, destSubDir);
            }
        }

        private void BtnFolderSettings_Click(object sender, RoutedEventArgs e)
        {
            // Handle folder settings if needed
        }

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            // No action needed as there are no nested subfolders
        }

        private void Folder_DragOver(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] items = (string[])e.Data.GetData(DataFormats.FileDrop);
                // Chỉ cho phép kéo thả tệp tin, không cho phép thư mục
                if (items.All(item => File.Exists(item)))
                {
                    e.Effects = DragDropEffects.Copy;
                }
                else
                {
                    e.Effects = DragDropEffects.None;
                }
            }
            else
            {
                e.Effects = DragDropEffects.None;
            }
            e.Handled = true;
        }

        private void Folder_Drop(object sender, DragEventArgs e)
        {
            if (sender is Border border && border.Tag is object folder)
            {
                var folderInfo = (dynamic)folder;
                string folderPath = folderInfo.Path;
                if (e.Data.GetDataPresent(DataFormats.FileDrop))
                {
                    string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                    HandleDroppedFiles(folderPath, files);
                }
            }
            e.Handled = true;
        }

        private void IcFolders_DragOver(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] items = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (items.All(item => File.Exists(item)))
                {
                    e.Effects = DragDropEffects.Copy;
                }
                else
                {
                    e.Effects = DragDropEffects.None;
                }
            }
            else
            {
                e.Effects = DragDropEffects.None;
            }
            e.Handled = true;
        }

        private void IcFolders_Drop(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop) && GetFolders().Any())
            {
                string folderPath = GetFolders().First();
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                HandleDroppedFiles(folderPath, files);
            }
            e.Handled = true;
        }

        private void LvFolders_DragOver(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] items = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (items.All(item => File.Exists(item)))
                {
                    e.Effects = DragDropEffects.Copy;
                }
                else
                {
                    e.Effects = DragDropEffects.None;
                }
            }
            else
            {
                e.Effects = DragDropEffects.None;
            }
            e.Handled = true;
        }

        private void LvFolders_Drop(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop) && GetFolders().Any())
            {
                string folderPath = GetFolders().First();
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                HandleDroppedFiles(folderPath, files);
            }
            e.Handled = true;
        }

        private void HandleDroppedFiles(string folderPath, string[] files)
        {
            if (!Directory.Exists(folderPath))
            {
                Directory.CreateDirectory(folderPath);
            }

            bool hasFolder = files.Any(item => Directory.Exists(item));
            if (hasFolder)
            {
                MessageBox.Show("Không hỗ trợ kéo thả thư mục. Vui lòng sử dụng Ctrl+V để sao chép thư mục.");
                return;
            }

            foreach (var file in files)
            {
                if (!File.Exists(file))
                {
                    continue; // Bỏ qua nếu không phải tệp tin
                }

                string dest = Path.Combine(folderPath, Path.GetFileName(file));
                if (File.Exists(dest))
                {
                    if (MessageBox.Show($"Tệp tin '{Path.GetFileName(file)}' đã tồn tại, có ghi đè không?", "Xác nhận", MessageBoxButton.YesNo) == MessageBoxResult.No)
                        continue;
                }
                File.Copy(file, dest, true);
                DateTime create = File.GetCreationTime(dest);
                DateTime mod = File.GetLastWriteTime(dest);
                var existingDoc = documents.FirstOrDefault(d => d.DuongDan == dest);
                if (existingDoc != null)
                {
                    UpdateDocument(dest, Path.GetFileName(file), create, mod);
                }
                else
                {
                    InsertDocument(dest, Path.GetFileName(file), create, mod);
                }
            }
            LoadDocuments();
            SelectFolder(folderPath, Path.GetFileName(folderPath));
            UpdateFolderView();
            UpdateCounts();
        }
    }
}