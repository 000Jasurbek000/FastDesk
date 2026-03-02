using System;
using System.Data;
using System.Data.SqlClient;

namespace FastDesk
{
    public static class DbClientChecker
    {
        // ✅ 1) Navbatdan 1 ta Pending olib Processing qilamiz (PROC orqali atomik)
        public static PendingOrder DequeuePendingOrder(string cafeCode)
        {
            const string sql = "EXEC dbo.DequeuePendingOrder @CafeCode;";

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
                        CafeId = Convert.ToString(r["CafeCode"]) ?? "", // siz CafeCode'ni tegmadim degansiz
                        CreatedAt = Convert.ToDateTime(r["CreatedAt"])
                    };
                }
            }
        }

        // ✅ 2) Accept: orderId + kassir kiritgan Code
        public static bool AcceptOrder(int orderId, string code)
        {
            const string sql = "EXEC dbo.AcceptOrder @OrderId, @Code;";

            using (var con = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.AddWithValue("@OrderId", orderId);
                cmd.Parameters.Add("@Code", SqlDbType.NVarChar, 40).Value = (object)(code ?? "") ?? DBNull.Value;

                con.Open();
                return cmd.ExecuteNonQuery() > 0;
            }
        }

        // ✅ 3) Cancel
        public static bool CancelOrder(int orderId)
        {
            const string sql = "EXEC dbo.CancelOrder @OrderId;";

            using (var con = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.AddWithValue("@OrderId", orderId);
                con.Open();
                return cmd.ExecuteNonQuery() > 0;
            }
        }

        // ✅ 4) Ready
        public static bool MarkReadyOrder(int orderId)
        {
            const string sql = "EXEC dbo.MarkReadyOrder @OrderId;";

            using (var con = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.AddWithValue("@OrderId", orderId);
                con.Open();
                return cmd.ExecuteNonQuery() > 0;
            }
        }
    }
}
