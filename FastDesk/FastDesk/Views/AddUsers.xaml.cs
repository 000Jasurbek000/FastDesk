using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace FastDesk.Views
{
    public partial class AddUsers : UserControl
    {
        private string _pcId = "";

        public AddUsers()
        {
            InitializeComponent();
            Loaded += AddUsers_Loaded;
        }

        private void AddUsers_Loaded(object sender, RoutedEventArgs e)
        {
            _pcId = DeviceInfo.GetDeviceId();
            LoadUsers();
        }

        private void LoadUsers()
        {
            try
            {
                UsersList.ItemsSource = CashierRepository.ListCashiers(_pcId);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ro‘yxatni olishda xatolik:\n" + ex.Message, "Xatolik",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Refresh_Click(object sender, RoutedEventArgs e) => LoadUsers();

        private void Clear_Click(object sender, RoutedEventArgs e)
        {
            UserNameBox.Text = "";
            UserPassBox.Password = "";
            UserNameBox.Focus();
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            var name = (UserNameBox.Text ?? "").Trim();
            var pass = UserPassBox.Password ?? "";

            if (name.Length < 2)
            {
                MessageBox.Show("Ism kamida 2 ta harf bo‘lsin.", "Xatolik",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (pass.Length < 4)
            {
                MessageBox.Show("Parol kamida 4 ta belgidan iborat bo‘lsin.", "Xatolik",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(_pcId) || _pcId == "UNKNOWN_DEVICE")
            {
                MessageBox.Show("PcId (DeviceId) olinmadi.", "Xatolik",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            string err;
            var ok = CashierRepository.AddCashier(_pcId, name, pass, out err);

            if (!ok)
            {
                MessageBox.Show(!string.IsNullOrWhiteSpace(err) ? ("DB xato:\n" + err) : "Bu ism allaqachon bor.",
                    "Xatolik", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            MessageBox.Show("Kassir qo‘shildi ✅", "OK",
                MessageBoxButton.OK, MessageBoxImage.Information);

            Clear_Click(null, null);
            LoadUsers();
        }

        private void ShowHide_Click(object sender, RoutedEventArgs e)
        {
            var row = (sender as Button)?.Tag as CashierRow;
            if (row == null) return;

            if (row.IsRevealed)
            {
                row.IsRevealed = false;
                row.RealPassword = "";
                return;
            }

            try
            {
                row.RealPassword = CashierRepository.GetPasswordById(_pcId, row.Id);
                row.IsRevealed = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Parolni olishda xato:\n" + ex.Message, "Xatolik",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Edit_Click(object sender, RoutedEventArgs e)
        {
            var row = (sender as Button)?.Tag as CashierRow;
            if (row == null) return;

            row.IsEditing = !row.IsEditing;
        }

        private void CancelEdit_Click(object sender, RoutedEventArgs e)
        {
            var row = (sender as Button)?.Tag as CashierRow;
            if (row == null) return;

            row.IsEditing = false;
        }

        private void SaveNewPass_Click(object sender, RoutedEventArgs e)
        {
            var row = (sender as Button)?.Tag as CashierRow;
            if (row == null) return;

            var listViewItem = FindAncestor<ListViewItem>((DependencyObject)sender);
            if (listViewItem == null) return;

            var passBox = FindChildByName<PasswordBox>(listViewItem, "NewPassBox");
            if (passBox == null) return;

            var newPass = passBox.Password ?? "";
            if (newPass.Length < 4)
            {
                MessageBox.Show("Yangi parol kamida 4 ta belgi bo‘lsin.", "Xatolik",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var ok = CashierRepository.UpdatePassword(_pcId, row.Id, newPass);
                if (!ok)
                {
                    MessageBox.Show("Parol yangilanmadi.", "Xatolik",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (row.IsRevealed)
                    row.RealPassword = newPass;

                row.IsEditing = false;
                passBox.Password = "";

                MessageBox.Show("Parol o‘zgartirildi ✅", "OK",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("DB xato:\n" + ex.Message, "Xatolik",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static T FindAncestor<T>(DependencyObject child) where T : DependencyObject
        {
            var current = child;
            while (current != null)
            {
                if (current is T t) return t;
                current = VisualTreeHelper.GetParent(current);
            }
            return null;
        }

        private static T FindChildByName<T>(DependencyObject parent, string name) where T : FrameworkElement
        {
            if (parent == null) return null;

            var count = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < count; i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);

                if (child is T fe && fe.Name == name)
                    return fe;

                var found = FindChildByName<T>(child, name);
                if (found != null) return found;
            }
            return null;
        }
        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            var row = (sender as Button)?.Tag as CashierRow;
            if (row == null) return;

            var confirm = MessageBox.Show(
                $"Kassirni o‘chirasizmi?\n\n{row.UserName}",
                "Tasdiqlash",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (confirm != MessageBoxResult.Yes) return;

            try
            {
                var ok = CashierRepository.DeleteCashier(_pcId, row.Id);
                if (!ok)
                {
                    MessageBox.Show("O‘chirilmadi (topilmadi yoki PcId mos emas).", "Xatolik",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                MessageBox.Show("Kassir o‘chirildi ✅", "OK",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                LoadUsers();
            }
            catch (Exception ex)
            {
                MessageBox.Show("DB xato:\n" + ex.Message, "Xatolik",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

    }
}
