using FastDesk.Views;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace FastDesk
{
    public partial class AdminWindow : Window
    {
        public AdminWindow()
        {
            InitializeComponent();

            // Dastur ochilganda Dashboard ko‘rinsin
            ShowDashboard();

            // AdminWindow yuklanganda license holatini DB'dan o‘qiymiz
            Loaded += AdminWindow_Loaded;
        }

        private void AdminWindow_Loaded(object sender, RoutedEventArgs e)
        {
            RefreshLicenseUiFromDb();
        }

        // ====== LICENSE UI (DB’dan) ======
        private void RefreshLicenseUiFromDb()
        {
            try
            {
                var deviceId = DeviceInfo.GetDeviceId();
                var deviceHash = LicenseUtil.Sha256Bytes(deviceId);

                // 1) Avval TRIAL tekshiramiz (bot ulanmagan bo'lsa ham ishlaydi)
                if (TryGetActiveTrialEndUtc(deviceHash, out var trialEndUtc))
                {
                    var daysLeft = CalcDaysLeft(trialEndUtc);
                    LicenseStatusText.Text = "✅ Trial aktiv (Bot ulanmagan)";
                    DaysLeftText.Text = "Qolgan kun: " + daysLeft;
                    return;
                }

                // 2) Keyin CafeCode (bot ulanganmi) tekshiramiz
                var cafeCode = (DeviceAccountRepository.GetCafeCode(deviceId) ?? "").Trim();

                if (string.IsNullOrWhiteSpace(cafeCode))
                {
                    // Trial ham yo'q, bot ham ulanmagan
                    LicenseStatusText.Text = "⚠️ Bot ulanmagan";
                    DaysLeftText.Text = "Qolgan kun: —";
                    return;
                }

                // 3) Bot ulangan bo'lsa — PAID tekshiramiz (CafeCode + Device)
                if (TryGetActivePaidEndUtc(cafeCode, deviceHash, out var paidEndUtc))
                {
                    var daysLeft = CalcDaysLeft(paidEndUtc);
                    LicenseStatusText.Text = "✅ Aktiv";
                    DaysLeftText.Text = "Qolgan kun: " + daysLeft;
                    return;
                }

                // 4) Hech narsa yo'q (bot ulangan, lekin aktiv litsenziya yo'q)
                LicenseStatusText.Text = "⛔ Muddat tugagan (Read-only)";
                DaysLeftText.Text = "Qolgan kun: 0";
            }
            catch (Exception ex)
            {
                LicenseStatusText.Text = "⛔ Xato";
                DaysLeftText.Text = "Qolgan kun: —";
                MessageBox.Show("License o‘qishda xato:\n" + ex.Message, "Xatolik",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }


        // ✅ Bitta standart: faqat sana bo‘yicha (2/1 muammosini yo‘q qiladi)
        private static int CalcDaysLeft(DateTime endUtc)
        {
            // 1) UTC → LOCAL
            var endLocalDate = DateTime
                .SpecifyKind(endUtc, DateTimeKind.Utc)
                .ToLocalTime()
                .Date;

            var todayLocal = DateTime.Today;

            var daysLeft = (endLocalDate - todayLocal).Days;

            return daysLeft < 0 ? 0 : daysLeft;
        }


        private static bool TryGetActiveTrialEndUtc(byte[] deviceIdHash, out DateTime endUtc)
        {
            endUtc = DateTime.MinValue;

            const string sql = @"
SELECT TOP 1 EndUtc
FROM dbo.Licenses
WHERE IsRevoked = 0
  AND IsActivated = 1
  AND EndUtc > SYSUTCDATETIME()
  AND Notes = N'TRIAL'
  AND DeviceIdHash = @DeviceIdHash
ORDER BY EndUtc DESC;";

            using (var con = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@DeviceIdHash", SqlDbType.VarBinary, 32).Value = deviceIdHash;

                con.Open();
                var obj = cmd.ExecuteScalar();
                if (obj == null || obj == DBNull.Value) return false;

                endUtc = Convert.ToDateTime(obj);
                return true;
            }
        }

        private static bool TryGetActivePaidEndUtc(string cafeCode, byte[] deviceIdHash, out DateTime endUtc)
        {
            endUtc = DateTime.MinValue;

            const string sql = @"
SELECT TOP 1 EndUtc
FROM dbo.Licenses
WHERE CafeCode = @CafeCode
  AND IsRevoked = 0
  AND IsActivated = 1
  AND EndUtc > SYSUTCDATETIME()
  AND DeviceIdHash = @DeviceIdHash
ORDER BY EndUtc DESC;";

            using (var con = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@CafeCode", SqlDbType.NVarChar, 100).Value = cafeCode.Trim();
                cmd.Parameters.Add("@DeviceIdHash", SqlDbType.VarBinary, 32).Value = deviceIdHash;

                con.Open();
                var obj = cmd.ExecuteScalar();
                if (obj == null || obj == DBNull.Value) return false;

                endUtc = Convert.ToDateTime(obj);
                return true;
            }
        }

        // ====== PAGE SWITCHER ======
        private void SetPage(string title, string subtitle, UIElement view)
        {
            PageTitle.Text = title;
            PageSubTitle.Text = subtitle;
            MainContent.Content = view;
        }

        // ====== NAV CLICK HANDLERS ======
        private void Nav_Dashboard_Click(object sender, RoutedEventArgs e) => ShowDashboard();

        private void Nav_Users_Click(object sender, RoutedEventArgs e)
            => SetPage("Foydalanuvchilar", "Ro‘yxat", new UsersView());

        private void Nav_Bot_Click(object sender, RoutedEventArgs e)
            => SetPage("Bot ulash", "Telegram sozlash", new BotView());

        private void Nav_Terms_Click(object sender, RoutedEventArgs e)
            => SetPage("Shartlar & Bog‘lanish", "Foydalanish shartlari", new TermsView());

        private void Nav_AddCashier_Click(object sender, RoutedEventArgs e)
            => SetPage("Kassir qo‘shish", "Yangi kassir yaratish", new AddUsers());

        private void ShowDashboard()
            => SetPage("Dashboard", "Umumiy holat", new DashboardView());

        // ====== ACTIONS ======
        private void Update_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Sizda hozirda oxirgi versiya ✅", "Update",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            var res = MessageBox.Show(
                "Hisobdan chiqmoqchimisiz?",
                "Chiqishni tasdiqlash",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (res != MessageBoxResult.Yes)
                return;

            var login = new MainWindow();
            login.Show();
            Close();
        }

        private void ChangePassword_Click(object sender, RoutedEventArgs e)
        {
            var w = new ChangePasswordWindow();
            w.ShowDialog();
        }
    }
}
