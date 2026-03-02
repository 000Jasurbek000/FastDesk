using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;

namespace FastDesk
{
    public partial class ForgotPasswordWindow : Window
    {
        public ForgotPasswordWindow()
        {
            InitializeComponent();
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Phone_Click(object sender, MouseButtonEventArgs e)
        {
            // Telefonni clipboardga nusxalab qo'yamiz (Windows desktop uchun qulay)
            Clipboard.SetText("+99891449219");
            MessageBox.Show("Telefon raqami nusxalandi: +99891449219", "Ma’lumot",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void Email_Click(object sender, MouseButtonEventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo(
                    $"mailto:fastdeskuz@gmail.com?subject=FastDesk%20-%20Parolni%20tiklash")
                { UseShellExecute = true });
            }
            catch
            {
                Clipboard.SetText("fastdeskuz@gmail.com");
                MessageBox.Show("Email nusxalandi: fastdeskuz@gmail.com", "Ma’lumot",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
    }
}
