using System;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;

namespace FastDesk.Views
{
    public partial class BotView : UserControl
    {
        private const string BotUsername = "fastdeskuzbot";

        private static readonly Regex CafeCodeRegex =
            new Regex(@"^[A-Za-z][A-Za-z0-9]*_[0-9]+$", RegexOptions.Compiled);

        private readonly string _deviceId;

        public BotView()
        {
            InitializeComponent();

            _deviceId = DeviceInfo.GetDeviceId(); // shu kompyuterga xos
            LoadSavedSettings();
        }

        private void LoadSavedSettings()
        {
            try
            {
                var savedCafeCode = FastDesk.DeviceAccountRepository.GetCafeCode(_deviceId);
                CafeIdBox.Text = savedCafeCode ?? "";

                UpdateStartLink();

                StatusText.Text = !string.IsNullOrWhiteSpace(savedCafeCode)
                    ? "Holat: Cafe Code saqlangan ✅"
                    : "Holat: Cafe Code kiritilmagan";
            }
            catch
            {
                StatusText.Text = "Holat: DB ulanish xatosi";
            }
        }

        private void CafeIdBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            UpdateStartLink();

            var code = (CafeIdBox.Text ?? "").Trim();

            if (string.IsNullOrWhiteSpace(code))
            {
                StatusText.Text = "Holat: Cafe Code kiritilmagan";
                return;
            }

            StatusText.Text = IsValidCafeCode(code)
                ? "Holat: format to‘g‘ri ✅"
                : "Holat: format noto‘g‘ri (misol: orzu_15) ❌";
        }

        private void UpdateStartLink()
        {
            var cafeCode = (CafeIdBox.Text ?? "").Trim();

            if (string.IsNullOrWhiteSpace(cafeCode))
            {
                StartLinkText.Text = "https://t.me/" + BotUsername + "?start=";
                return;
            }

            StartLinkText.Text = "https://t.me/" + BotUsername + "?start=" + cafeCode;
        }

        private static bool IsValidCafeCode(string code)
        {
            if (string.IsNullOrWhiteSpace(code)) return false;
            if (code.Length < 3 || code.Length > 32) return false;
            return CafeCodeRegex.IsMatch(code);
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            var newCafeCode = (CafeIdBox.Text ?? "").Trim();

            if (string.IsNullOrWhiteSpace(newCafeCode))
            {
                MessageBox.Show("Cafe Code majburiy! (misol: orzu_15)", "Xatolik",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!IsValidCafeCode(newCafeCode))
            {
                MessageBox.Show(
                    "Cafe Code formati noto‘g‘ri.\n\n" +
                    "To‘g‘ri misol: orzu_15\n" +
                    "Noto‘g‘ri: orzu 15, orzu-15, _orzu15, orzu_, orzu_aa\n\n" +
                    "Qoidalar: harf bilan boshlansin, underscore (_) bo‘lsin, undan keyin faqat raqam.",
                    "Xatolik",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            try
            {
                var oldCafeCode = (FastDesk.DeviceAccountRepository.GetCafeCode(_deviceId) ?? "").Trim();

                if (!string.IsNullOrWhiteSpace(oldCafeCode) &&
                    !oldCafeCode.Equals(newCafeCode, StringComparison.OrdinalIgnoreCase))
                {
                    // Eski navbatni yopish (Pending/Processing)
                    try
                    {
                        FastDesk.OrderRepository.CancelAllByCafeCode(oldCafeCode, includeAccepted: false);
                    }
                    catch { }
                }

                // 1) Cafes jadvaliga kiritib/aktiv qilib qo'yamiz
                FastDesk.CafeRepository.UpsertCafe(newCafeCode);

                // 2) DeviceAccounts ga shu kompyuter uchun bog'laymiz
                FastDesk.DeviceAccountRepository.SetCafeCode(_deviceId, newCafeCode);

                UpdateStartLink();
                StatusText.Text = "Holat: saqlandi ✅";

                MessageBox.Show(
                    "Cafe Code saqlandi ✅\n\nMijoz uchun link:\n" + StartLinkText.Text,
                    "OK",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                StatusText.Text = "Holat: DB ga saqlanmadi ❌";
                MessageBox.Show("DB xato:\n" + ex.Message,
                    "Xatolik", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Disconnect_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var oldCafeCode = (FastDesk.DeviceAccountRepository.GetCafeCode(_deviceId) ?? "").Trim();

                if (string.IsNullOrWhiteSpace(oldCafeCode))
                {
                    StatusText.Text = "Holat: allaqachon uzilgan";
                    CafeIdBox.Text = "";
                    UpdateStartLink();
                    return;
                }

                var res = MessageBox.Show(
                    "Ulashni uzmoqchimisiz?\n\nHozirgi Cafe Code: " + oldCafeCode + "\n\nEski navbat (Pending/Processing) yopilishi mumkin.",
                    "Uzishni tasdiqlash",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (res != MessageBoxResult.Yes) return;

                // 1) Eski navbatni yopish
                try
                {
                    FastDesk.OrderRepository.CancelAllByCafeCode(oldCafeCode, includeAccepted: false);
                }
                catch { }

                // 2) DeviceAccounts cafeCode ni NULL qilamiz
                FastDesk.DeviceAccountRepository.SetCafeCode(_deviceId, null);

                // 3) UI
                CafeIdBox.Text = "";
                UpdateStartLink();
                StatusText.Text = "Holat: uzildi ✅";

                MessageBox.Show("Ulash uzildi ✅", "OK",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                StatusText.Text = "Holat: uzishda xato ❌";
                MessageBox.Show("Uzishda xato:\n" + ex.Message,
                    "Xatolik", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Clear_Click(object sender, RoutedEventArgs e)
        {
            CafeIdBox.Text = "";
            UpdateStartLink();
            StatusText.Text = "Holat: Cafe Code kiritilmagan";
        }

        private void Copy_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var link = (StartLinkText.Text ?? "").Trim();
                if (string.IsNullOrWhiteSpace(link))
                {
                    MessageBox.Show("Link yo‘q.", "Xatolik",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                Clipboard.SetText(link);
                StatusText.Text = "Holat: link nusxa olindi ✅";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Nusxa olishda xato:\n" + ex.Message,
                    "Xatolik", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
