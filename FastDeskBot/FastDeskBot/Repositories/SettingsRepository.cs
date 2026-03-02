using FastDeskBot.Repositories;
using Microsoft.Data.SqlClient;

public static class SettingsRepository
{
    public static string Get(Db db, string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return "";

        const string sql = @"SELECT [Value] FROM dbo.AppSettings WHERE [Key]=@Key;";

        using var con = new SqlConnection(db.ConnectionString);
        using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.AddWithValue("@Key", key.Trim());

        con.Open();
        var obj = cmd.ExecuteScalar();
        return obj == null || obj == DBNull.Value ? "" : Convert.ToString(obj) ?? "";
    }
}
