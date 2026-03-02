// Views/DashboardView.xaml.cs  (C# 7.3)
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;
using FastDesk;


namespace FastDesk.Views
{
    public partial class DashboardView : UserControl
    {
        private readonly DashboardVm _vm = new DashboardVm();
        private DispatcherTimer _timer;

        // ✅ Bot exe nomini shu yerda yoz (Process name, .exe siz!)
        // Masalan: FastBot.exe bo‘lsa => "FastBot"
        private const string BotProcessName = "FastDesk.Bot";

        public DashboardView()
        {
            InitializeComponent();
            DataContext = _vm;

            Loaded += DashboardView_Loaded;
            Unloaded += DashboardView_Unloaded;
        }

        private void DashboardView_Loaded(object sender, RoutedEventArgs e)
        {
            LoadAll();

            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromSeconds(5);
            _timer.Tick += (s, ev) => LoadAll();
            _timer.Start();
        }

        private void DashboardView_Unloaded(object sender, RoutedEventArgs e)
        {
            if (_timer != null)
            {
                _timer.Stop();
                _timer = null;
            }
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            LoadAll();
        }

        private void LoadAll()
        {
            var cafeCode = (DeviceAccountRepository.GetCafeCode(DeviceInfo.GetDeviceId()) ?? "").Trim();

            if (string.IsNullOrWhiteSpace(cafeCode))
            {
                _vm.TotalUsersText = "—";
                _vm.TotalOrdersText = "—";
                _vm.IsBotOnline = false;
                _vm.BotHintText = "CafeCode yo‘q";
                _vm.TodayUsers.Clear();
                _vm.TodayInfoText = "Bugun: 0";
                return;
            }

            // ✅ DB statistikalar (mavjud Orders dan)
            var snap = DashboardRepository.GetDashboardSnapshot_Adaptive(cafeCode);

            _vm.TotalUsersText = snap.TotalUsers.ToString();
            _vm.TotalOrdersText = snap.TotalOrders.ToString();

            // ✅ Bot holati (mavjudlardan): process bor/yo‘q
            bool botOnline = DashboardRepository.IsBotOnlineByHeartbeat(cafeCode);
_vm.IsBotOnline = botOnline;
_vm.BotHintText = botOnline ? "Bot ishlayapti" : "Bot ulanmagan";



            _vm.TodayUsers.Clear();
            for (int i = 0; i < snap.TodayUsers.Count; i++)
                _vm.TodayUsers.Add(snap.TodayUsers[i]);

            _vm.TodayInfoText = "Bugun: " + snap.TodayUsers.Count;
        }
    }

    public class DashboardVm : INotifyPropertyChanged
    {
        private string _totalUsersText = "—";
        public string TotalUsersText
        {
            get { return _totalUsersText; }
            set { if (_totalUsersText == value) return; _totalUsersText = value; OnPropertyChanged("TotalUsersText"); }
        }

        private string _totalOrdersText = "—";
        public string TotalOrdersText
        {
            get { return _totalOrdersText; }
            set { if (_totalOrdersText == value) return; _totalOrdersText = value; OnPropertyChanged("TotalOrdersText"); }
        }

        private bool _isBotOnline;
        public bool IsBotOnline
        {
            get { return _isBotOnline; }
            set { if (_isBotOnline == value) return; _isBotOnline = value; OnPropertyChanged("IsBotOnline"); }
        }

        private string _botHintText = "";
        public string BotHintText
        {
            get { return _botHintText; }
            set { if (_botHintText == value) return; _botHintText = value; OnPropertyChanged("BotHintText"); }
        }

        private string _todayInfoText = "Bugun: 0";
        public string TodayInfoText
        {
            get { return _todayInfoText; }
            set { if (_todayInfoText == value) return; _todayInfoText = value; OnPropertyChanged("TodayInfoText"); }
        }

        public ObservableCollection<TodayUserRow> TodayUsers { get; private set; }

        public DashboardVm()
        {
            TodayUsers = new ObservableCollection<TodayUserRow>();
        }

        public event PropertyChangedEventHandler PropertyChanged;

        private void OnPropertyChanged(string name)
        {
            var h = PropertyChanged;
            if (h != null) h(this, new PropertyChangedEventArgs(name));
        }
    }

   
    // ✅ Bot holatini process orqali tekshirish (DBsiz)
    public static class BotStatus
    {
        public static bool IsProcessRunning(string processName)
        {
            try
            {
                var arr = Process.GetProcessesByName(processName);
                return arr != null && arr.Length > 0;
            }
            catch
            {
                return false;
            }
        }
    }

    // ✅ Converterlar (UI)
    public class BoolToBotTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool b = false;
            if (value is bool) b = (bool)value;
            return b ? "Ulangan" : "Ulanmagan";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class BoolToBotBrushConverter : IValueConverter
    {
        private static readonly Brush Green = new SolidColorBrush(Color.FromRgb(66, 211, 146));
        private static readonly Brush Red = new SolidColorBrush(Color.FromRgb(255, 99, 132));

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            bool b = false;
            if (value is bool) b = (bool)value;
            return b ? Green : Red;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

}
