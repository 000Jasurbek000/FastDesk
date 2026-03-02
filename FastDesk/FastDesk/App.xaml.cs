using System;
using System.Windows;

namespace FastDesk
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            try
            {
                // 1) Device
                var deviceId = DeviceInfo.GetDeviceId();
                var deviceHash = LicenseUtil.Sha256Bytes(deviceId);

                // 2) Trial yaratish (1 marta) — CafeCode kerak emas
                LicenseRepository.EnsureTrialIfNeeded(
                    deviceIdHash: deviceHash,
                    machineName: Environment.MachineName,
                    trialDays: 5
                );

                // 3) Ruxsat bormi? (faqat trial bilan)
                bool allowed = LicenseRepository.HasActiveTrialByDevice(deviceHash, out _);

                // 4) Trial ham yo'q bo'lsa — dastur ochilsin, lekin activation keyin qilinadi
                //    (CafeCode keyin boshqa joydan olinadi)
                if (!allowed)
                {
                    MessageBox.Show(
                        "Trial muddati tugagan yoki ruxsat yo‘q.\n\n" +
                        "Dastur ochiladi, lekin aktivatsiya qilish uchun keyinroq CafeCode sozlab, Aktivatsiya oynasini oching.",
                        "Ogohlantirish",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information
                    );
                }

                // ✅ 5) MainWindow ni ochamiz
                var main = new MainWindow();
                MainWindow = main;
                main.Show();

                // ✅ 6) Warning ni MainWindow ustiga chiqaramiz
                FastDesk.Views.LicenseWarningWindow.ShowIfNeeded(main);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Startup xatolik:\n" + ex.Message, "Xatolik",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown();
            }
        }
    }
}
