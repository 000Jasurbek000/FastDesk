using FastDesk;
using System;
using System.Data.SqlClient;
using System.Threading;

public static class BotHeartbeatSender
{
    private static Timer _timer;

    public static void Start(string cafeCode)
    {
        if (string.IsNullOrWhiteSpace(cafeCode)) return;

        // Har 10 sekundda yozadi
        _timer = new Timer(_ => Tick(cafeCode), null, TimeSpan.Zero, TimeSpan.FromSeconds(10));
    }

    private static void Tick(string cafeCode)
    {
        try
        {
            const string sql = @"
MERGE dbo.BotHeartbeat AS t
USING (SELECT @CafeCode AS CafeCode) AS s
ON t.CafeCode = s.CafeCode
WHEN MATCHED THEN
    UPDATE SET LastSeenUtc = SYSUTCDATETIME()
WHEN NOT MATCHED THEN
    INSERT (CafeCode, LastSeenUtc) VALUES (@CafeCode, SYSUTCDATETIME());";

            using (var con = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.AddWithValue("@CafeCode", cafeCode.Trim());
                con.Open();
                cmd.ExecuteNonQuery();
            }
        }
        catch
        {
            // DB bo'lmasa/uzilib qolsa shunchaki jim
        }
    }
}
