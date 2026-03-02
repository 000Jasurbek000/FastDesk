using System;
using System.Windows;

namespace FastDesk.Views
{
    public partial class ActivationWindow : Window
    {
        private readonly string _deviceId;
        private readonly byte[] _deviceHash;

        public ActivationWindow(string cafeCode, string deviceId)
        {
            InitializeComponent();

            CafeBox.Text = cafeCode ?? "";
            _deviceId = deviceId ?? "";
            _deviceHash = LicenseUtil.Sha256Bytes(_deviceId);

            HintText.Text = "Device ID: " + _deviceId;
        }

        private void CopyDevice_Click(object sender, RoutedEventArgs e)
        {

            try
            {
                Clipboard.SetText(_deviceId);
                HintText.Text = "Device ID nusxa olindi ✅";
            }
            catch { }



        }

        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void Activate_Click(object sender, RoutedEventArgs e)
        {
            var cafe = (CafeBox.Text ?? "").Trim();
            var key = (KeyBox.Text ?? "").Trim();

            if (string.IsNullOrWhiteSpace(cafe))
            {
                MessageBox.Show("CafeCode topilmadi (BotView’dan saqlanmagan).");
                return;
            }

            if (string.IsNullOrWhiteSpace(key))
            {
                MessageBox.Show("Aktivatsiya kodini kiriting.");
                return;
            }

            try
            {
                var rows = LicenseRepository.ActivateOnce(cafe, key, _deviceHash, Environment.MachineName);

                if (rows == 1)
                {
                    MessageBox.Show("Aktivatsiya muvaffaqiyatli ✅");
                    DialogResult = true;
                    Close();
                    return;
                }

                MessageBox.Show("Kod noto‘g‘ri yoki ishlatilgan / muddati tugagan / blok qilingan ❌");
            }
            catch (Exception ex)
            {
                MessageBox.Show("DB xato:\n" + ex.Message);
            }
        }
    }
}
