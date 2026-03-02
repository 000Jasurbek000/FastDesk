using FastDeskBot.Repositories;
using Microsoft.Data.SqlClient;

public static class OrderRepository
{
    public static void InsertOrder(Db db, long chatId, string phone, string cafeCode)
    {
        const string sql = @"
INSERT INTO dbo.Orders (ChatId, Phone, CafeId, CafeCode)
VALUES (@ChatId, @Phone, @CafeId, @CafeCode);";

        using var con = new SqlConnection(db.ConnectionString);
        using var cmd = new SqlCommand(sql, con);

        cmd.Parameters.AddWithValue("@ChatId", chatId);
        cmd.Parameters.AddWithValue("@Phone", phone ?? "");
        cmd.Parameters.AddWithValue("@CafeId", cafeCode ?? "");
        cmd.Parameters.AddWithValue("@CafeCode", cafeCode ?? "");

        con.Open();
        cmd.ExecuteNonQuery();
    }
}
