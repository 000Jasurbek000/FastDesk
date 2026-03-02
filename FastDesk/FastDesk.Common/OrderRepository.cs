using System.Data.SqlClient;

namespace FastDesk
{
    public static class OrderRepository
    {
        public static void InsertOrder(long chatId, string phone, string cafeCode)
        {
            const string sql = @"
INSERT INTO dbo.Orders (ChatId, Phone, CafeId, CafeCode)
VALUES (@ChatId, @Phone, @CafeId, @CafeCode);";

            using (var con = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.AddWithValue("@ChatId", chatId);
                cmd.Parameters.AddWithValue("@Phone", phone ?? "");
                cmd.Parameters.AddWithValue("@CafeId", cafeCode ?? "");   // ✅ CafeId ham to'lsin
                cmd.Parameters.AddWithValue("@CafeCode", cafeCode ?? ""); // ✅ CafeCode ham
                con.Open();
                cmd.ExecuteNonQuery();
            }

        }
        public static int CancelAllByCafeCode(string cafeCode, bool includeAccepted = false)
        {
            // includeAccepted=false -> faqat Pending/Processing
            // includeAccepted=true  -> Accepted ham cancel bo'ladi (xohishga ko'ra)

            var statuses = includeAccepted
                ? "'Pending','Processing','Accepted'"
                : "'Pending','Processing'";

            var sql = $@"
UPDATE dbo.Orders
SET [Status]='Canceled',
    CanceledAt=SYSUTCDATETIME()
WHERE CafeCode=@CafeCode
  AND [Status] IN ({statuses});";

            using (var con = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.AddWithValue("@CafeCode", cafeCode ?? "");
                con.Open();
                return cmd.ExecuteNonQuery(); // nechta order yopildi
            }
        }

    }
}
