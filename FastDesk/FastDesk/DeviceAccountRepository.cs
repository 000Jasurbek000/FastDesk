using System;
using System.Data;
using System.Data.SqlClient;

namespace FastDesk
{
    public static class DeviceAccountRepository
    {
        // ====== 1) Device mavjudmi (aktiv) ======
        public static bool Exists(string deviceId)
        {
            const string sql = @"
SELECT COUNT(1)
FROM dbo.DeviceAccounts
WHERE DeviceId=@DeviceId AND IsActive=1;";

            using (var con = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.AddWithValue("@DeviceId", deviceId ?? "");
                con.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        // ====== 2) Admin mavjudmi (shu device uchun) ======
        public static bool AdminExists(string deviceId)
        {
            const string sql = @"
SELECT COUNT(1)
FROM dbo.DeviceAccounts
WHERE DeviceId=@DeviceId AND Role=N'Admin' AND IsActive=1;";

            using (var con = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.AddWithValue("@DeviceId", deviceId ?? "");
                con.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        // ====== 3) Register (device+role) ======
        // CafeCode avtomatik NULL bo'ladi, IsActive=1 bo'ladi
        // ====== 3) Register (device+role) ======
        // CafeCode avtomatik NULL bo'ladi, IsActive=1 bo'ladi
        public static bool Register(string deviceId, string role, string password, string cafeName, string phone)
        {
            const string sql = @"
IF EXISTS (SELECT 1 FROM dbo.DeviceAccounts WHERE DeviceId=@DeviceId AND Role=@Role)
    SELECT 0;
ELSE
BEGIN
    INSERT INTO dbo.DeviceAccounts(DeviceId, Role, PasswordHash, IsActive, CreatedAt, CafeCode, CafeName, Phone)
    VALUES(@DeviceId, @Role, @PasswordHash, 1, SYSUTCDATETIME(), NULL, @CafeName, @Phone);
    SELECT 1;
END";

            using (var con = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@DeviceId", SqlDbType.NVarChar, 200).Value = deviceId ?? "";
                cmd.Parameters.Add("@Role", SqlDbType.NVarChar, 40).Value = role ?? "";
                cmd.Parameters.Add("@PasswordHash", SqlDbType.NVarChar, 256).Value = Crypto.Sha256(password ?? "");

                // NULL bo‘lishi mumkin bo‘lsa, DBga NULL yuboramiz
                cmd.Parameters.Add("@CafeName", SqlDbType.NVarChar, 120).Value =
                    string.IsNullOrWhiteSpace(cafeName) ? (object)DBNull.Value : cafeName.Trim();

                cmd.Parameters.Add("@Phone", SqlDbType.NVarChar, 32).Value =
                    string.IsNullOrWhiteSpace(phone) ? (object)DBNull.Value : phone.Trim();

                con.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
            }
        }


        // ====== 4) Validate (login) ======
        public static bool Validate(string deviceId, string role, string password)
        {
            const string sql = @"
SELECT COUNT(1)
FROM dbo.DeviceAccounts
WHERE DeviceId=@DeviceId
  AND Role=@Role
  AND PasswordHash=@PasswordHash
  AND IsActive=1;";

            using (var con = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@DeviceId", SqlDbType.NVarChar, 200).Value = deviceId ?? "";
                cmd.Parameters.Add("@Role", SqlDbType.NVarChar, 40).Value = role ?? "";
                cmd.Parameters.Add("@PasswordHash", SqlDbType.NVarChar, 256).Value = Crypto.Sha256(password ?? "");

                con.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        // ====== 5) CafeCode o'qish (Admin role bo'yicha) ======
        public static string GetCafeCode(string deviceId)
        {
            const string sql = @"
SELECT TOP 1 CafeCode
FROM dbo.DeviceAccounts
WHERE DeviceId=@DeviceId AND Role=N'Admin' AND IsActive=1;";

            using (var con = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@DeviceId", SqlDbType.NVarChar, 200).Value = deviceId ?? "";
                con.Open();

                var obj = cmd.ExecuteScalar();
                return obj == null || obj == DBNull.Value ? "" : (Convert.ToString(obj) ?? "");
            }
        }

        // ====== 6) CafeCode yozish / NULL qilish (Admin role bo'yicha) ======
        public static void SetCafeCode(string deviceId, string cafeCode)
        {
            const string sql = @"
UPDATE dbo.DeviceAccounts
SET CafeCode=@CafeCode
WHERE DeviceId=@DeviceId AND Role=N'Admin' AND IsActive=1;";

            using (var con = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@DeviceId", SqlDbType.NVarChar, 200).Value = deviceId ?? "";
                cmd.Parameters.Add("@CafeCode", SqlDbType.NVarChar, 64).Value =
                    string.IsNullOrWhiteSpace(cafeCode) ? (object)DBNull.Value : cafeCode.Trim();

                con.Open();
                cmd.ExecuteNonQuery();
            }
        }

        // ====== 7) Device ni o'chirmay, deaktivatsiya qilish (ixtiyoriy) ======
        public static bool DeactivateDevice(string deviceId)
        {
            const string sql = @"
UPDATE dbo.DeviceAccounts
SET IsActive=0
WHERE DeviceId=@DeviceId AND IsActive=1;";

            using (var con = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@DeviceId", SqlDbType.NVarChar, 200).Value = deviceId ?? "";
                con.Open();
                return cmd.ExecuteNonQuery() > 0;
            }
        }
    }
}
