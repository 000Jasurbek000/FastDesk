using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;

namespace FastDesk
{
    public static class DbOrderQueue
    {
        // 1) Pending navbatdan 1 ta olib Processing qiladi (atomik)
        public static PendingOrder Dequeue(string cafeCode)
        {
            // Diagnostika (xohlasangiz keyin olib tashlaysiz)
            using (var con0 = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd0 = new SqlCommand("SELECT DB_NAME()", con0))
            {
                con0.Open();
                Debug.WriteLine("WPF DB: " + cmd0.ExecuteScalar());
            }

            const string sql = @"
;WITH cte AS (
  SELECT TOP 1 *
  FROM dbo.Orders WITH (READPAST,UPDLOCK,ROWLOCK)
  WHERE [Status]='Pending' AND CafeCode=@CafeCode
  ORDER BY CreatedAt
)
UPDATE cte SET [Status]='Processing'
OUTPUT inserted.Id, inserted.ChatId, inserted.Phone, inserted.CafeCode, inserted.CreatedAt;";

            using (var con = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.AddWithValue("@CafeCode", cafeCode ?? "");
                con.Open();

                using (var r = cmd.ExecuteReader())
                {
                    if (!r.Read()) return null;

                    return new PendingOrder
                    {
                        Id = Convert.ToInt32(r["Id"]),
                        ChatId = Convert.ToInt64(r["ChatId"]),
                        Phone = Convert.ToString(r["Phone"]) ?? "",
                        CafeId = Convert.ToString(r["CafeCode"]) ?? "",
                        CreatedAt = Convert.ToDateTime(r["CreatedAt"]),
                        Code = "" // hali yo'q
                    };
                }
            }
        }

        // 2) Accept: kassir kiritgan Code ham saqlanadi
        public static void Accept(int orderId, string code)
        {
            const string sql = @"
UPDATE dbo.Orders
SET [Status]='Accepted',
    AcceptedAt=SYSUTCDATETIME(),
    Code=@Code
WHERE Id=@Id AND [Status] IN ('Pending','Processing');";

            using (var con = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.AddWithValue("@Id", orderId);
                cmd.Parameters.Add("@Code", SqlDbType.NVarChar, 40).Value =
                    string.IsNullOrWhiteSpace(code) ? (object)DBNull.Value : code.Trim();

                con.Open();
                cmd.ExecuteNonQuery();
            }
        }

        // 3) Ready
        public static void Ready(int orderId)
        {
            Execute(
                @"UPDATE dbo.Orders
                  SET [Status]='Ready', ReadyAt=SYSUTCDATETIME()
                  WHERE Id=@Id AND [Status]='Accepted';",
                orderId
            );
        }

        // 4) Cancel
        public static void Cancel(int orderId)
        {
            Execute(
                @"UPDATE dbo.Orders
                  SET [Status]='Canceled', CanceledAt=SYSUTCDATETIME()
                  WHERE Id=@Id AND [Status] IN ('Pending','Processing','Accepted');",
                orderId
            );
        }

        // 5) Dastur qayta ochilganda Accepted buyurtmalarni qayta olish (soat davom etishi uchun)
        //    UserWindow ochilganda shu method chaqirasiz.
        public static List<PendingOrder> GetAcceptedActive(string cafeCode)
        {
            const string sql = @"
SELECT Id, ChatId, Phone, CafeCode, CreatedAt, AcceptedAt, Code
FROM dbo.Orders
WHERE CafeCode=@CafeCode AND [Status]='Accepted'
ORDER BY AcceptedAt DESC;";

            var list = new List<PendingOrder>();

            using (var con = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.AddWithValue("@CafeCode", cafeCode ?? "");
                con.Open();

                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        var p = new PendingOrder
                        {
                            Id = Convert.ToInt32(r["Id"]),
                            ChatId = Convert.ToInt64(r["ChatId"]),
                            Phone = Convert.ToString(r["Phone"]) ?? "",
                            CafeId = Convert.ToString(r["CafeCode"]) ?? "",
                            CreatedAt = Convert.ToDateTime(r["CreatedAt"]),
                            Code = Convert.ToString(r["Code"]) ?? ""
                        };

                        // PendingOrder modelingizda bo'lishi kerak:
                        // public DateTime? AcceptedAt {get;set;}
                        p.AcceptedAt = r["AcceptedAt"] == DBNull.Value
                            ? (DateTime?)null
                            : Convert.ToDateTime(r["AcceptedAt"]);

                        list.Add(p);
                    }
                }
            }

            return list;
        }

        private static void Execute(string sql, int id)
        {
            using (var con = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.AddWithValue("@Id", id);
                con.Open();
                cmd.ExecuteNonQuery();
            }
        }
        public static void CancelOlderThan90Minutes(string cafeCode)
        {
            const string sql = @"
UPDATE dbo.Orders
SET [Status]='Canceled',
    CanceledAt=SYSUTCDATETIME()
WHERE CafeCode=@CafeCode
  AND [Status] IN ('Pending','Processing','Accepted')
  AND CreatedAt < DATEADD(MINUTE, -90, SYSUTCDATETIME());";

            using (var con = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.AddWithValue("@CafeCode", cafeCode ?? "");
                con.Open();
                cmd.ExecuteNonQuery();
            }
        }

    }
}
