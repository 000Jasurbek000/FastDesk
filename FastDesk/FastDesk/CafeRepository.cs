using System;
using System.Data.SqlClient;

namespace FastDesk
{
    public static class CafeRepository
    {
        public static void UpsertCafe(string cafeCode)
        {
            const string sql = @"
IF EXISTS (SELECT 1 FROM dbo.Cafes WHERE CafeCode=@CafeCode)
BEGIN
    UPDATE dbo.Cafes
    SET IsActive=1
    WHERE CafeCode=@CafeCode;
END
ELSE
BEGIN
    INSERT INTO dbo.Cafes(CafeCode, CafeName, IsActive)
    VALUES(@CafeCode, NULL, 1);
END";

            using (var con = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.AddWithValue("@CafeCode", cafeCode ?? "");
                con.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public static bool Exists(string cafeCode)
        {
            const string sql = @"
SELECT CASE WHEN EXISTS(
    SELECT 1 FROM dbo.Cafes WHERE CafeCode=@CafeCode AND IsActive=1
) THEN 1 ELSE 0 END;";

            using (var con = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.AddWithValue("@CafeCode", cafeCode ?? "");
                con.Open();
                var v = cmd.ExecuteScalar();
                return Convert.ToInt32(v) == 1;
            }
        }


    }
}
