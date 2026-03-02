
using System;
using System.Data.SqlClient;
using System.Windows;

namespace FastDesk.Views
{
    public partial class ChangePasswordWindow : Window
    {
        private readonly string _deviceId;

        public ChangePasswordWindow()
        {
            InitializeComponent();

            // ✅ Activation/App da ishlatilayotgan bilan 100% bir xil
            _deviceId = DeviceInfo.GetDeviceId();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            var pass1 = PassBox.Password ?? "";
            var pass2 = ConfirmBox.Password ?? "";

            if (pass1.Length < 4)
            {
                MessageBox.Show("Parol kamida 4 ta belgidan iborat bo‘lsin.",
                    "Xatolik", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (pass1 != pass2)
            {
                MessageBox.Show("Parol va tasdiq mos emas.",
                    "Xatolik", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                // Senda Crypto.Sha256 string qaytaradi (hex)
                var hash = FastDesk.Crypto.Sha256(pass1);

                const string sql = @"
-- ✅ shu DeviceId + Admin bo‘lsa update, bo‘lmasa insert
IF EXISTS (SELECT 1 FROM dbo.DeviceAccounts WHERE DeviceId=@DeviceId AND Role='Admin')
BEGIN
    UPDATE dbo.DeviceAccounts
    SET PasswordHash=@PasswordHash,
        IsActive=1
    WHERE DeviceId=@DeviceId
      AND Role='Admin';
END
ELSE
BEGIN
    INSERT INTO dbo.DeviceAccounts (DeviceId, Role, PasswordHash, IsActive, CreatedAt)
    VALUES (@DeviceId, 'Admin', @PasswordHash, 1, SYSUTCDATETIME());
END
";

                using (var con = new SqlConnection(FastDesk.AppConfig.ConnectionString))
                using (var cmd = new SqlCommand(sql, con))
                {
                    cmd.Parameters.AddWithValue("@DeviceId", _deviceId);
                    cmd.Parameters.AddWithValue("@PasswordHash", hash);

                    con.Open();
                    cmd.ExecuteNonQuery();
                }

                MessageBox.Show(
                    "Admin paroli muvaffaqiyatli saqlandi ✅\n\nDeviceId:\n" + _deviceId,
                    "FastDesk",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("DB xato:\n" + ex.Message,
                    "Xatolik", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
