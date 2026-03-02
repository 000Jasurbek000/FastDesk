using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;

namespace FastDesk.Views
{
    public partial class LicenseWarningWindow : Window, INotifyPropertyChanged
    {
        private readonly DateTime _endUtc;

        public string WarningLine { get; private set; } = "";
        public string DetailLine { get; private set; } = "";
        public string ExpireAtLine { get; private set; } = "";

        public event PropertyChangedEventHandler PropertyChanged;

        public LicenseWarningWindow(DateTime endUtc)
        {
            InitializeComponent();

            _endUtc = DateTime.SpecifyKind(endUtc, DateTimeKind.Utc);

            DataContext = this;
            BuildText();
        }

        /// <summary>
        /// App yoki MainWindow ochilganda 1 marta chaqirasiz.
        /// Trial yoki Paid dan qaysi biri aktiv bo'lsa - EndUtc topadi,
        /// 3 kun yoki kam qolsa warning ko'rsatadi.
        /// </summary>
        public static void ShowIfNeeded(Window owner = null)
        {
            try
            {
                var cafeCode = (SettingsRepository.Get("CafeCode") ?? "").Trim();
                if (string.IsNullOrWhiteSpace(cafeCode))
                    return;

                var deviceId = DeviceInfo.GetDeviceId();
                var deviceHash = LicenseUtil.Sha256Bytes(deviceId);

                // Trial yoki Paid dan qaysi biri bo'lsa ham eng yaxshi (uzoqroq) EndUtc ni olamiz
                if (!LicenseRepository.TryGetBestEndUtc(cafeCode, deviceHash, out var endUtc))
                    return;

                // Kun hisoblash HAR DOIM LOCAL DATE bilan:
                // UTC -> Local -> Date
                var daysLeft = CalcDaysLeftLocal(endUtc);

                // 3 kun yoki kam qolsa ko'rsatamiz (0 va manfiy ham kiradi)
                if (daysLeft <= 3)
                {
                    var w = new LicenseWarningWindow(endUtc);

                    if (owner != null)
                    {
                        w.Owner = owner;
                        w.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                    }

                    w.ShowDialog();
                }
            }
            catch
            {
                // xohlasangiz log yozasiz
            }
        }

        // ✅ yagona, to'g'ri kun hisoblash (UTC -> LOCAL -> DATE)
        private static int CalcDaysLeftLocal(DateTime endUtc)
        {
            var endLocalDate = DateTime
                .SpecifyKind(endUtc, DateTimeKind.Utc)
                .ToLocalTime()
                .Date;

            var todayLocal = DateTime.Today;

            var daysLeft = (endLocalDate - todayLocal).Days;
            return daysLeft < 0 ? 0 : daysLeft;
        }

        private void BuildText()
        {
            var daysLeft = CalcDaysLeftLocal(_endUtc);

            if (daysLeft >= 2)
            {
                WarningLine = "Litsenziya tugashiga " + daysLeft + " kun qoldi.";
                DetailLine = "Litsenziya muddati tugashidan oldin yangilab qo‘ying, aks holda tizim cheklanishi mumkin.";
            }
            else if (daysLeft == 1)
            {
                WarningLine = "Litsenziya tugashiga 1 kun qoldi.";
                DetailLine = "Iltimos, litsenziyani bugunoq yangilang.";
            }
            else // 0
            {
                WarningLine = "Litsenziya bugun tugaydi.";
                DetailLine = "Bugun yangilamasangiz, ertadan tizim cheklanishi mumkin.";
            }

            // Sana ham LOCAL ko'rinishda chiqsin
            var endLocal = DateTime.SpecifyKind(_endUtc, DateTimeKind.Utc).ToLocalTime();
            ExpireAtLine = "Tugash sanasi: " + endLocal.ToString("yyyy-MM-dd");

            OnPropertyChanged(nameof(WarningLine));
            OnPropertyChanged(nameof(DetailLine));
            OnPropertyChanged(nameof(ExpireAtLine));
        }

        private void OnPropertyChanged(string name)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }

        private void Renew_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "https://t.me/jasurbek_0521",
                    UseShellExecute = true
                });
            }
            catch
            {
                MessageBox.Show("Kontaktni ochib bo‘lmadi.", "Info",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void TopBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
                DragMove();
        }
    }
}
