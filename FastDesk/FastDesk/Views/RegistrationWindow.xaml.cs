using System.Text.RegularExpressions;
using System.Windows;

namespace FastDesk
{
    public partial class RegistrationWindow : Window
    {
        private readonly string _deviceId;
        private const string AdminRole = "Admin";

        public RegistrationWindow()
        {
            InitializeComponent();
            _deviceId = DeviceInfo.GetDeviceId(); // UI’da ko‘rsatmaymiz
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            var cafeName = (CafeNameBox.Text ?? "").Trim();
            var phoneRaw = (PhoneBox.Text ?? "").Trim();

            var p1 = Pass1.Password ?? "";
            var p2 = Pass2.Password ?? "";

            // 1) DeviceId tekshirish
            if (string.IsNullOrWhiteSpace(_deviceId) || _deviceId == "UNKNOWN_DEVICE")
            {
                MessageBox.Show("DeviceId olinmadi.", "Xatolik",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // 2) Kafe nomi
            if (cafeName.Length < 2)
            {
                MessageBox.Show("Kafe nomini kiriting (kamida 2 ta belgi).", "Xatolik",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // 3) Telefon raqamni normallashtirish: faqat raqamlar
            var phoneDigits = Regex.Replace(phoneRaw, @"[^\d]", "");

            // Uzbekistan format: 998XXXXXXXXX => 12 ta raqam
            if (phoneDigits.Length != 12 || !phoneDigits.StartsWith("998"))
            {
                MessageBox.Show("Telefon raqam noto‘g‘ri. Masalan: +998 91 449 02 19", "Xatolik",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var phone = "+" + phoneDigits; // +998914490219

            // 4) Parol
            if (p1.Length < 4)
            {
                MessageBox.Show("Parol kamida 4 ta belgidan iborat bo‘lsin.", "Xatolik",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (p1 != p2)
            {
                MessageBox.Show("Parollar mos emas.", "Xatolik",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // 5) Registratsiya (Admin)
            // Eslatma: DeviceAccountRepository.Register methodini kengaytirasiz:
            // Register(string deviceId, string role, string password, string cafeName, string phone)
            var ok = DeviceAccountRepository.Register(_deviceId, AdminRole, p1, cafeName, phone);

            if (!ok)
            {
                MessageBox.Show("Bu kompyuter uchun Admin allaqachon ro‘yxatdan o‘tgan.", "Xatolik",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            MessageBox.Show("Admin registratsiya muvaffaqiyatli ✅", "OK",
                MessageBoxButton.OK, MessageBoxImage.Information);

            Close();
        }
    }
}
