using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;

namespace FastDesk
{
    public partial class UserWindow : Window
    {
        private readonly ObservableCollection<OrderDraft> _all = new ObservableCollection<OrderDraft>();
        private readonly ObservableCollection<OrderDraft> _view = new ObservableCollection<OrderDraft>();

        private DispatcherTimer _pollTimer; // DB polling (2s)
        private DispatcherTimer _uiTimer;   // UI refresh (1s)
        private DispatcherTimer _cleanupTimer; // 5 daqiqalik avtomatik bekor qilish

        private bool _dialogOpen = false;

        public UserWindow()
        {
            InitializeComponent();


            OrdersList.ItemsSource = _view;
            RefreshView();

            // ✅ DB polling (2s)
            _pollTimer = new DispatcherTimer();
            _pollTimer.Interval = TimeSpan.FromSeconds(2);
            _pollTimer.Tick += PollTimer_Tick;
            _pollTimer.Start();

            // ✅ UI timer (1s)
            _uiTimer = new DispatcherTimer();
            _uiTimer.Interval = TimeSpan.FromSeconds(1);
            _uiTimer.Tick += UiTimer_Tick;
            _uiTimer.Start();

            // ✅ 90 daqiqadan eski buyurtmalarni avtomatik cancel qilish (5 min)
            _cleanupTimer = new DispatcherTimer();
            _cleanupTimer.Interval = TimeSpan.FromMinutes(5);
            _cleanupTimer.Tick += CleanupTimer_Tick;
            _cleanupTimer.Start();


            LoadAcceptedFromDb();

        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            var area = SystemParameters.WorkArea;
            Left = area.Right - Width - 16;
            Top = area.Bottom - Height - 16;
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            var res = MessageBox.Show(
                "Dasturdan chiqmoqchimisiz?",
                "Chiqishni tasdiqlash",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (res != MessageBoxResult.Yes)
                return;

            // ⛔ barcha timerlarni to‘xtatamiz
            SafeStopTimers();

            // ❌ dasturni to‘liq yopamiz
            Application.Current.Shutdown();
        }


        private void Minimize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void SafeStopTimers()
        {
            if (_pollTimer != null)
            {
                _pollTimer.Stop();
                _pollTimer.Tick -= PollTimer_Tick;
                _pollTimer = null;
            }

            if (_uiTimer != null)
            {
                _uiTimer.Stop();
                _uiTimer.Tick -= UiTimer_Tick;
                _uiTimer = null;
            }
            if (_cleanupTimer != null)
            {
                _cleanupTimer.Stop();
                _cleanupTimer.Tick -= CleanupTimer_Tick;
                _cleanupTimer = null;
            }

        }

        // ✅ UI: har 1 sekundda elapsed yangilash
        private void UiTimer_Tick(object sender, EventArgs e)
        {
            foreach (var it in _all)
                it.RefreshElapsed();

            CountText.Text = "Jami: " + _all.Count;
        }

        // ✅ Navbat: Orders jadvalidan 1 ta Pending olib dialog ochadi
        private void PollTimer_Tick(object sender, EventArgs e)
        {
            // ✅ Oyna yopilgan/close bo'lgan bo'lsa umuman ishlamasin
            if (!IsLoaded || !IsVisible)
                return;

            if (_dialogOpen) return;

            var cafeCode = (DeviceAccountRepository.GetCafeCode(DeviceInfo.GetDeviceId()) ?? "").Trim();
            if (string.IsNullOrWhiteSpace(cafeCode))
            {
                Debug.WriteLine("CafeId bo‘sh. Admin paneldan CafeId saqlang.");
                return;
            }

            PendingOrder p = null;

            try
            {
                p = DbOrderQueue.Dequeue(cafeCode);
            }
            catch (Exception ex)
            {
                Debug.WriteLine("DbOrderQueue.Dequeue XATO: " + ex);
                return;
            }

            if (p == null) return;

            _dialogOpen = true;

            try
            {
                // ✅ Owner muammosini oldini olamiz
                var dlg = new AddOrderDialog(p.Phone);

                // faqat oyna yopilmagan bo'lsa Owner beramiz
                if (IsLoaded && IsVisible)
                    dlg.Owner = this;

                var ok = dlg.ShowDialog();

                if (ok != true)
                {
                    try { DbOrderQueue.Cancel(p.Id); } catch { }
                    return;
                }

                try { DbOrderQueue.Accept(p.Id, dlg.Code); } catch { }

                try
                {
                    _ = TelegramSender.SendConfirmedAsync(p.ChatId, dlg.Code);
                }
                catch { }

                var item = new OrderDraft
                {
                    OrderId = p.Id,
                    ChatId = p.ChatId,
                    Phone = p.Phone,
                    Code = dlg.Code,
                    AcceptedAtUtc = DateTime.UtcNow
                };

                _all.Insert(0, item);
                RefreshView();
            }
            finally
            {
                // ✅ nima bo'lsa ham flag qaytsin (exception bo'lsa ham)
                _dialogOpen = false;
            }
        }
        private void CleanupTimer_Tick(object sender, EventArgs e)
        {
            var cafeCode = (DeviceAccountRepository.GetCafeCode(DeviceInfo.GetDeviceId()) ?? "").Trim();
            if (string.IsNullOrWhiteSpace(cafeCode))
                return;

            try
            {
                DbOrderQueue.CancelOlderThan90Minutes(cafeCode);
            }
            catch (Exception ex)
            {
                Debug.WriteLine("CleanupTimer XATO: " + ex.Message);
            }
        }


        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            var fe = sender as FrameworkElement;
            if (fe == null) return;

            var item = fe.Tag as OrderDraft;
            if (item == null) return;

            var res = MessageBox.Show(
                "Buyurtmani bekor qilmoqchimisiz?\n\nKod: " + item.Code + "\nTelefon: " + item.Phone,
                "Tasdiqlash",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (res != MessageBoxResult.Yes) return;

            // ✅ DB da ham cancel qilamiz
            try { DbOrderQueue.Cancel(item.OrderId); } catch { }

            _all.Remove(item);
            RefreshView();
        }

        private void Send_Click(object sender, RoutedEventArgs e)
        {
            var fe = sender as FrameworkElement;
            if (fe == null) return;

            var item = fe.Tag as OrderDraft;
            if (item == null) return;

            var duration = DateTime.UtcNow - item.AcceptedAtUtc;

            var durationText = FormatDuration(duration);

            // ✅ DB da Ready
            try { DbOrderQueue.Ready(item.OrderId); } catch { }

            // ✅ Telegramga tayyor xabar
            try { _ = TelegramSender.SendReadyAsync(item.ChatId, item.Code, durationText); } catch { }

            MessageBox.Show("Yuborildi ✅\nKod: " + item.Code + "\nVaqt: " + durationText,
                "OK", MessageBoxButton.OK, MessageBoxImage.Information);

            _all.Remove(item);
            RefreshView();
        }

        private static string FormatDuration(TimeSpan ts)
        {
            var totalMinutes = (int)ts.TotalMinutes;
            return totalMinutes.ToString("00") + ":" + ts.Seconds.ToString("00");
        }

        private void RefreshView()
        {
            _view.Clear();
            foreach (var it in _all)
                _view.Add(it);

            CountText.Text = "Jami: " + _all.Count;
        }
        private void LoadAcceptedFromDb()
        {
            var cafeCode = (DeviceAccountRepository.GetCafeCode(DeviceInfo.GetDeviceId()) ?? "").Trim();

            if (string.IsNullOrWhiteSpace(cafeCode)) return;

            try
            {
                var list = DbOrderQueue.GetAcceptedActive(cafeCode);

                foreach (var p in list)
                {
                    if (ContainsOrder(p.Id)) continue;

                    var acceptedUtc = p.AcceptedAt ?? DateTime.UtcNow;
                    acceptedUtc = DateTime.SpecifyKind(acceptedUtc, DateTimeKind.Utc);

                    var item = new OrderDraft
                    {
                        OrderId = p.Id,
                        ChatId = p.ChatId,
                        Phone = p.Phone,
                        Code = p.Code,
                        AcceptedAtUtc = acceptedUtc
                    };

                    _all.Add(item);
                }

                RefreshView();
            }
            catch (Exception ex)
            {
                Debug.WriteLine("LoadAcceptedFromDb xato: " + ex);
            }
        }

        private bool ContainsOrder(int orderId)
        {
            foreach (var it in _all)
                if (it.OrderId == orderId) return true;
            return false;
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            var res = MessageBox.Show(
        "Hisobdan chiqmoqchimisiz?",
        "Chiqish",
        MessageBoxButton.YesNo,
        MessageBoxImage.Question);

            if (res != MessageBoxResult.Yes)
                return;

            // 🔹 Login oynani ochamiz
            var login = new MainWindow();
            login.Show();

            // 🔹 Joriy oynani yopamiz
            this.Close();
        }
    }

    public class OrderDraft : INotifyPropertyChanged
    {
        public int OrderId { get; set; }          // ✅ Orders jadvalidagi Id
        public long ChatId { get; set; }
        public string Phone { get; set; }
        public string Code { get; set; }
        public DateTime AcceptedAtUtc { get; set; }


        private string _elapsedText = "00:00";
        public string ElapsedText
        {
            get { return _elapsedText; }
            private set
            {
                if (_elapsedText == value) return;
                _elapsedText = value;
                OnPropertyChanged("ElapsedText");
            }
        }

        public string CodeLine
        {
            get { return string.IsNullOrWhiteSpace(Code) ? "—" : Code; }
        }

        public void RefreshElapsed()
        {
            var ts = DateTime.UtcNow - AcceptedAtUtc;
            if (ts.TotalSeconds < 0) ts = TimeSpan.Zero;

            var totalMinutes = (int)ts.TotalMinutes;
            ElapsedText = totalMinutes.ToString("00") + ":" + ts.Seconds.ToString("00");
        }

        public OrderDraft()
        {
            Phone = "";
            Code = "";
            AcceptedAtUtc = DateTime.UtcNow;

        }

        public event PropertyChangedEventHandler PropertyChanged;

        private void OnPropertyChanged(string name)
        {
            var h = PropertyChanged;
            if (h != null) h(this, new PropertyChangedEventArgs(name));
        }
       
    }
}
