using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace FastDesk
{
    public partial class MainWindow : Window
    {
        private bool _navigating = false;
        private bool _bootChecked = false;

        public MainWindow()
        {
            InitializeComponent();
            Loaded += MainWindow_Loaded;
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            if (RoleSelector != null && RoleSelector.SelectedIndex < 0)
                RoleSelector.SelectedIndex = 1; // User

            UpdateHint();

            if (_bootChecked) return;
            _bootChecked = true;

            EnsureRegisteredOrPrompt();
        }

        private bool IsAdminSelected()
        {
            // XAML: 0=Admin, 1=User
            return RoleSelector.SelectedIndex == 0;
        }

        private void Role_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateHint();
            TryAutoLogin();
        }

        private void Password_PasswordChanged(object sender, RoutedEventArgs e)
        {
            TryAutoLogin();
        }

        private void UpdateHint()
        {
            if (RoleHintText == null || RoleSelector == null) return;

            RoleHintText.Text = IsAdminSelected()
                ? "Admin parolini kiriting."
                : "User parolini kiriting.";
        }

        private void EnsureRegisteredOrPrompt()
        {
            try
            {
                var deviceId = DeviceInfo.GetDeviceId();

                if (!DeviceAccountRepository.Exists(deviceId))
                {
                    var res = MessageBox.Show(
                        "Bu kompyuter ro‘yxatdan o‘tmagan.\nRegistratsiya qilasizmi?",
                        "Registratsiya",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Question);

                    if (res == MessageBoxResult.Yes)
                        OpenRegistration();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("DB xato:\n" + ex.Message, "Xatolik",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void TryAutoLogin()
        {
            if (_navigating) return;
            if (CommonPassword == null || RoleSelector == null) return;

            var pass = CommonPassword.Password ?? "";
            if (pass.Length < 4) return;

            var deviceId = DeviceInfo.GetDeviceId();

            // ✅ Admin bazada bo'lmasa - User ham kirmasin
            if (!DeviceAccountRepository.AdminExists(deviceId))
                return;

            bool ok = false;

            try
            {
                if (IsAdminSelected())
                    ok = DeviceAccountRepository.Validate(deviceId, "Admin", pass);
                else
                    ok = CashierRepository.ValidateByPassword(deviceId, pass);
            }
            catch
            {
                return;
            }

            if (!ok) return;

            if (IsAdminSelected()) NavigateToAdmin();
            else NavigateToUser();
        }

        private void Login_Click(object sender, RoutedEventArgs e)
        {
            TryAutoLogin();

            if (!_navigating)
            {
                MessageBox.Show("Parol yoki rol noto‘g‘ri.", "Xatolik",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void Register_Click(object sender, MouseButtonEventArgs e)
        {
            OpenRegistration();
        }

        private void OpenRegistration()
        {
            var w = new RegistrationWindow();
            w.Owner = this;
            w.ShowDialog();

            TryAutoLogin();
        }

        private void NavigateToAdmin()
        {
            _navigating = true;
            var w = new AdminWindow();
            w.Show();
            Close();
        }

        private void NavigateToUser()
        {
            _navigating = true;
            var w = new UserWindow();
            w.Show();
            Close();
        }

        private void ForgotPassword_Click(object sender, MouseButtonEventArgs e)
        {
            var w = new ForgotPasswordWindow();
            w.Owner = this;
            w.ShowDialog();
        }
    }
}
