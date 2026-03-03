using System.ComponentModel;
using System.Windows;

namespace QuanLyXuongInAn.Views.Dialogs
{
    public partial class NoteTimekeeping : Window, INotifyPropertyChanged
    {
        private string _noteText;
        private string _title;

        public string NoteText
        {
            get => _noteText;
            set
            {
                _noteText = value;
                OnPropertyChanged(nameof(NoteText));
            }
        }

        public string Titles
        {
            get => _title;
            set
            {
                _title = value;
                OnPropertyChanged(nameof(Titles));
            }
        }

        public NoteTimekeeping(string title, string defaultText)
        {
            InitializeComponent();
            DataContext = this;
            Titles = title;
            NoteText = defaultText;
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}