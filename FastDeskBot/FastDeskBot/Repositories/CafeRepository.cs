using FastDeskBot.Repositories;
using Microsoft.Data.SqlClient;

public static class CafeRepository
{
    public static bool Exists(Db db, string cafeCode)
    {
        const string sql = @"SELECT CASE WHEN EXISTS(
            SELECT 1 FROM dbo.Cafes WHERE CafeCode=@CafeCode
        ) THEN 1 ELSE 0 END;";

        using var con = new SqlConnection(db.ConnectionString);
        using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.AddWithValue("@CafeCode", cafeCode ?? "");

        con.Open();
        var v = cmd.ExecuteScalar();
        return Convert.ToInt32(v) == 1;
    }
}
