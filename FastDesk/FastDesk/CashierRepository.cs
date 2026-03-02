using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data.SqlClient;

namespace FastDesk
{
    public class CashierRow : INotifyPropertyChanged
    {
        public int Id { get; set; }

        private string _userName = "";
        public string UserName
        {
            get { return _userName; }
            set { _userName = value ?? ""; OnChanged("UserName"); }
        }

        private bool _isRevealed;
        public bool IsRevealed
        {
            get { return _isRevealed; }
            set
            {
                _isRevealed = value;
                OnChanged("IsRevealed");
                OnChanged("PasswordDisplay");
                OnChanged("ShowButtonText");
            }
        }

        private bool _isEditing;
        public bool IsEditing
        {
            get { return _isEditing; }
            set { _isEditing = value; OnChanged("IsEditing"); }
        }

        private string _realPassword = "";
        public string RealPassword
        {
            get { return _realPassword; }
            set
            {
                _realPassword = value ?? "";
                OnChanged("RealPassword");
                OnChanged("PasswordDisplay");
            }
        }

        // ✅ faqat ko‘rsatish uchun (read-only)
        public string PasswordDisplay
        {
            get { return IsRevealed ? (RealPassword == "" ? "—" : RealPassword) : "••••"; }
        }

        public string ShowButtonText
        {
            get { return IsRevealed ? "Yashirish" : "Ko‘rish"; }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnChanged(string name)
        {
            if (PropertyChanged != null) PropertyChanged(this, new PropertyChangedEventArgs(name));
        }
    }

    public static class CashierRepository
    {
        public static bool AddCashier(string pcId, string userName, string password, out string error)
        {
            error = "";

            const string sql = @"
IF EXISTS (SELECT 1 FROM dbo.Cashiers WHERE PcId=@PcId AND UserName=@UserName)
BEGIN
    SELECT 0;
END
ELSE
BEGIN
    INSERT INTO dbo.Cashiers(PcId,UserName,[Password],CreatedAt,UpdatedAt)
    VALUES(@PcId,@UserName,@Password,SYSUTCDATETIME(),NULL);
    SELECT 1;
END";

            try
            {
                using (var con = new SqlConnection(AppConfig.ConnectionString))
                using (var cmd = new SqlCommand(sql, con))
                {
                    cmd.Parameters.AddWithValue("@PcId", pcId);
                    cmd.Parameters.AddWithValue("@UserName", userName);
                    cmd.Parameters.AddWithValue("@Password", password);

                    con.Open();
                    var result = Convert.ToInt32(cmd.ExecuteScalar());
                    return result == 1;
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        // ✅ User login: faqat parol orqali (shu PcId ichida)
        public static bool ValidateByPassword(string pcId, string password)
        {
            const string sql = @"
SELECT TOP 1 1
FROM dbo.Cashiers
WHERE PcId=@PcId AND [Password]=@Password;";

            using (var con = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.AddWithValue("@PcId", pcId);
                cmd.Parameters.AddWithValue("@Password", password);

                con.Open();
                var obj = cmd.ExecuteScalar();
                return obj != null;
            }
        }

        // ✅ Ro‘yxat (parolsiz)
        public static List<CashierRow> ListCashiers(string pcId)
        {
            var list = new List<CashierRow>();

            const string sql = @"
SELECT Id, UserName
FROM dbo.Cashiers
WHERE PcId=@PcId
ORDER BY UserName;";

            using (var con = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.AddWithValue("@PcId", pcId);
                con.Open();

                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        list.Add(new CashierRow
                        {
                            Id = Convert.ToInt32(r["Id"]),
                            UserName = Convert.ToString(r["UserName"]) ?? "",
                            IsRevealed = false,
                            IsEditing = false,
                            RealPassword = ""
                        });
                    }
                }
            }

            return list;
        }

        // ✅ Ko‘rsatish uchun parolni olib beradi (PcId tekshiriladi)
        public static string GetPasswordById(string pcId, int id)
        {
            const string sql = @"
SELECT [Password]
FROM dbo.Cashiers
WHERE PcId=@PcId AND Id=@Id;";

            using (var con = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.AddWithValue("@PcId", pcId);
                cmd.Parameters.AddWithValue("@Id", id);

                con.Open();
                var obj = cmd.ExecuteScalar();
                return obj == null ? "" : (Convert.ToString(obj) ?? "");
            }
        }

        // ✅ Parolni yangilash
        public static bool UpdatePassword(string pcId, int id, string newPassword)
        {
            const string sql = @"
UPDATE dbo.Cashiers
SET [Password]=@Password,
    UpdatedAt=SYSUTCDATETIME()
WHERE PcId=@PcId AND Id=@Id;";

            using (var con = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.AddWithValue("@PcId", pcId);
                cmd.Parameters.AddWithValue("@Id", id);
                cmd.Parameters.AddWithValue("@Password", newPassword);

                con.Open();
                var rows = cmd.ExecuteNonQuery();
                return rows > 0;
            }
        }
        public static bool DeleteCashier(string pcId, int id)
        {
            const string sql = @"
DELETE FROM dbo.Cashiers
WHERE PcId=@PcId AND Id=@Id;";

            using (var con = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.AddWithValue("@PcId", pcId);
                cmd.Parameters.AddWithValue("@Id", id);

                con.Open();
                var rows = cmd.ExecuteNonQuery();
                return rows > 0;
            }
        }

    }
}
