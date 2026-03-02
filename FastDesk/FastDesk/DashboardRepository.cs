using System;
using System.Collections.Generic;
using System.Data.SqlClient;

namespace FastDesk
{
    public static class DashboardRepository
    {
        // ✅ CafeCode bo‘lsa shuni, bo‘lmasa CafeId ni ishlatadi
        public static DashboardSnapshot GetDashboardSnapshot_Adaptive(string cafeKey)
        {
            try
            {
                return GetDashboardSnapshot_ByCafeColumn(cafeKey, "CafeCode");
            }
            catch (SqlException ex)
            {
                if (ex.Number == 207) // invalid column
                    return GetDashboardSnapshot_ByCafeColumn(cafeKey, "CafeId");
                throw;
            }
        }

        private static DashboardSnapshot GetDashboardSnapshot_ByCafeColumn(string cafeKey, string cafeColumn)
        {
            var snap = new DashboardSnapshot();

            var sqlTotals = @"
SELECT
    COUNT(*) AS TotalOrders,
    COUNT(DISTINCT Phone) AS TotalUsers
FROM dbo.Orders
WHERE [" + cafeColumn + @"] = @CafeKey AND Phone IS NOT NULL AND LTRIM(RTRIM(Phone)) <> '';";

            var sqlToday = @"
;WITH todayOrders AS (
    SELECT Phone, CreatedAt
    FROM dbo.Orders
    WHERE [" + cafeColumn + @"] = @CafeKey
      AND Phone IS NOT NULL AND LTRIM(RTRIM(Phone)) <> ''
      AND CreatedAt >= CAST(GETDATE() AS date)
)
SELECT TOP 200
    Phone,
    COUNT(*) AS TodayOrders,
    MAX(CreatedAt) AS LastTime
FROM todayOrders
GROUP BY Phone
ORDER BY MAX(CreatedAt) DESC;";

            using (var con = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand(sqlTotals, con))
            {
                cmd.Parameters.AddWithValue("@CafeKey", cafeKey ?? "");
                con.Open();

                using (var r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        snap.TotalOrders = Convert.ToInt32(r["TotalOrders"]);
                        snap.TotalUsers = Convert.ToInt32(r["TotalUsers"]);
                    }
                }
            }

            using (var con = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand(sqlToday, con))
            {
                cmd.Parameters.AddWithValue("@CafeKey", cafeKey ?? "");
                con.Open();

                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        var phone = Convert.ToString(r["Phone"]) ?? "";
                        var cnt = Convert.ToInt32(r["TodayOrders"]);
                        var last = Convert.ToDateTime(r["LastTime"]).ToString("HH:mm");

                        snap.TodayUsers.Add(new TodayUserRow
                        {
                            Phone = phone,
                            TodayOrders = cnt,
                            LastTime = last
                        });
                    }
                }
            }

            return snap;
        }

        // ✅ Bot online/offline: DB heartbeat orqali
        public static bool IsBotOnlineByHeartbeat(string cafeCode, int onlineSeconds = 25)
        {
            cafeCode = (cafeCode ?? "").Trim();
            if (cafeCode.Length == 0) return false;

            const string sql = @"
SELECT LastSeenUtc
FROM dbo.BotHeartbeat
WHERE CafeCode = @CafeCode;";

            using (var con = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.AddWithValue("@CafeCode", cafeCode);
                con.Open();

                var obj = cmd.ExecuteScalar();
                if (obj == null || obj == DBNull.Value) return false;

                var lastSeenUtc = (DateTime)obj;
                return (DateTime.UtcNow - lastSeenUtc).TotalSeconds <= onlineSeconds;
            }
        }
    }

    // Repository bilan birga turishi mumkin (yoki alohida faylga chiqarasiz)
    public class DashboardSnapshot
    {
        public int TotalOrders;
        public int TotalUsers;
        public List<TodayUserRow> TodayUsers = new List<TodayUserRow>();
    }

    public class TodayUserRow
    {
        public string Phone { get; set; }
        public int TodayOrders { get; set; }
        public string LastTime { get; set; }

        public TodayUserRow()
        {
            Phone = "";
            LastTime = "";
        }
    }
}
