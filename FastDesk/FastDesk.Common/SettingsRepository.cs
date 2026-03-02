using System;
using System.Data;
using System.Data.SqlClient;

namespace FastDesk
{
    /// <summary>
    /// dbo.AppSettings: faqat o'qish uchun (READ-ONLY)
    /// Bu jadvalda faqat BotToken turadi.
    /// Save/Delete yo'q — bu jadvalga hech narsa yozilmaydi.
    /// </summary>
    public static class SettingsRepository
    {
        private const string BOT_TOKEN_KEY = "BotToken";

        /// <summary>
        /// Faqat BotToken ni qaytaradi. Topilmasa bo'sh string.
        /// </summary>
        public static string GetBotToken()
        {
            const string sql = @"SELECT [Value] FROM dbo.AppSettings WHERE [Key]=@Key;";

            using (var con = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.AddWithValue("@Key", BOT_TOKEN_KEY);
                con.Open();

                var obj = cmd.ExecuteScalar();
                return obj == null || obj == DBNull.Value ? "" : (Convert.ToString(obj) ?? "");
            }
        }

        /// <summary>
        /// Ixtiyoriy: key bo'yicha o'qish (READ-ONLY).
        /// Lekin amalda siz faqat BotToken ishlatasiz.
        /// </summary>
        public static string Get(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
                return "";

            const string sql = @"SELECT [Value] FROM dbo.AppSettings WHERE [Key]=@Key;";

            using (var con = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.AddWithValue("@Key", key.Trim());
                con.Open();

                var obj = cmd.ExecuteScalar();
                return obj == null || obj == DBNull.Value ? "" : (Convert.ToString(obj) ?? "");
            }
        }
    }
}
