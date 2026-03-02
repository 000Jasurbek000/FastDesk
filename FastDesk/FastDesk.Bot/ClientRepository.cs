using System.Data.SqlClient;

namespace FastDesk
{
    public static class ClientRepository
    {
        public static void UpsertClient(long chatId, string phone, string cafeCode)
        {
            const string sql = @"
IF EXISTS (SELECT 1 FROM dbo.Clients WHERE ChatId=@ChatId AND CafeCode=@CafeCode)
BEGIN
    UPDATE dbo.Clients
    SET Phone=@Phone,
        UpdatedAt=SYSUTCDATETIME()
    WHERE ChatId=@ChatId AND CafeCode=@CafeCode;
END
ELSE
BEGIN
    INSERT INTO dbo.Clients(ChatId, Phone, CafeCode, CreatedAt)
    VALUES(@ChatId, @Phone, @CafeCode, SYSUTCDATETIME());
END";

            using (var con = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.AddWithValue("@ChatId", chatId);
                cmd.Parameters.AddWithValue("@Phone", phone ?? "");
                cmd.Parameters.AddWithValue("@CafeCode", cafeCode ?? "");

                con.Open();
                cmd.ExecuteNonQuery();
            }
        }
    }
}
