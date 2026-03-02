using System;
using System.Data;
using System.Data.SqlClient;

namespace FastDesk
{
    public static class LicenseRepository
    {
        // ===============================
        // 1) PAID/TRIAL (CafeCode+Device) bo'yicha aktivmi?
        // ===============================
        public static bool HasActiveLicense(string cafeCode, byte[] deviceIdHash, out DateTime endUtc)
        {
            endUtc = DateTime.MinValue;
            if (string.IsNullOrWhiteSpace(cafeCode)) return false;

            const string sql = @"
SELECT TOP 1 EndUtc
FROM dbo.Licenses
WHERE CafeCode = @CafeCode
  AND IsRevoked = 0
  AND IsActivated = 1
  AND EndUtc > SYSUTCDATETIME()
  AND DeviceIdHash = @DeviceIdHash
ORDER BY EndUtc DESC;";

            using (var con = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.AddWithValue("@CafeCode", cafeCode.Trim());
                cmd.Parameters.Add("@DeviceIdHash", SqlDbType.VarBinary, 32).Value = deviceIdHash;

                con.Open();
                var obj = cmd.ExecuteScalar();
                if (obj == null || obj == DBNull.Value) return false;

                endUtc = Convert.ToDateTime(obj);
                return true;
            }
        }

        // ===============================
        // 2) TRIAL (faqat Device) bo'yicha aktivmi?  (CafeCode xato o'zgarsa ham ishlashi uchun)
        // ===============================
        public static bool HasActiveTrialByDevice(byte[] deviceIdHash, out DateTime endUtc)
        {
            endUtc = DateTime.MinValue;
            if (deviceIdHash == null || deviceIdHash.Length != 32) return false;

            const string sql = @"
SELECT TOP 1 EndUtc
FROM dbo.Licenses
WHERE IsRevoked = 0
  AND IsActivated = 1
  AND EndUtc > SYSUTCDATETIME()
  AND DeviceIdHash = @DeviceIdHash
  AND Notes = N'TRIAL'
ORDER BY EndUtc DESC;";

            using (var con = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@DeviceIdHash", SqlDbType.VarBinary, 32).Value = deviceIdHash;

                con.Open();
                var obj = cmd.ExecuteScalar();
                if (obj == null || obj == DBNull.Value) return false;

                endUtc = Convert.ToDateTime(obj);
                return true;
            }
        }

        // ===============================
        // 3) 5 kunlik TRIAL'ni faqat 1 marta (Device bo'yicha) yaratish
        // ===============================
        public static void EnsureTrialIfNeeded(byte[] deviceIdHash, string machineName, int trialDays = 5)
        {
            if (deviceIdHash == null || deviceIdHash.Length != 32) return;

            // LicenseKeyHash NOT NULL bo'lgani uchun trial uchun maxsus hash
            var trialKeySource = "TRIAL|DEVICE|" + Convert.ToBase64String(deviceIdHash);
            var trialKeyHash = Crypto.Sha256Bytes(trialKeySource);

            const string sql = @"
IF NOT EXISTS (
    SELECT 1
    FROM dbo.Licenses
    WHERE DeviceIdHash = @DeviceIdHash
      AND Notes = N'TRIAL'
)
BEGIN
    INSERT INTO dbo.Licenses
    (
        CafeCode,
        LicenseKeyHash,
        IsActivated,
        ActivatedAtUtc,
        DeviceIdHash,
        MachineName,
        StartUtc,
        EndUtc,
        IsRevoked,
        Notes,
        CreatedAtUtc
    )
    VALUES
    (
        N'TRIAL_DEVICE',
        @LicenseKeyHash,
        1,
        SYSUTCDATETIME(),
        @DeviceIdHash,
        @MachineName,
        SYSUTCDATETIME(),
        DATEADD(DAY, @TrialDays, SYSUTCDATETIME()),
        0,
        N'TRIAL',
        SYSUTCDATETIME()
    );
END";

            using (var con = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@LicenseKeyHash", SqlDbType.VarBinary, 32).Value = trialKeyHash;
                cmd.Parameters.Add("@DeviceIdHash", SqlDbType.VarBinary, 32).Value = deviceIdHash;
                cmd.Parameters.Add("@MachineName", SqlDbType.NVarChar, 200).Value = machineName ?? "";
                cmd.Parameters.Add("@TrialDays", SqlDbType.Int).Value = trialDays;

                con.Open();
                cmd.ExecuteNonQuery();
            }
        }

        // ===============================
        // 4) PAID LICENSE aktivatsiyasi (sizdagi holat)
        // ===============================
        public static int ActivateOnce(string cafeCode, string licenseKey, byte[] deviceIdHash, string machineName)
        {
            if (string.IsNullOrWhiteSpace(cafeCode)) return 0;
            if (string.IsNullOrWhiteSpace(licenseKey)) return 0;

            var keyHash = Crypto.Sha256Bytes(licenseKey.Trim());

            const string sql = @"
UPDATE dbo.Licenses
SET IsActivated = 1,
    ActivatedAtUtc = SYSUTCDATETIME(),
    DeviceIdHash = @DeviceIdHash,
    MachineName = @MachineName
WHERE CafeCode = @CafeCode
  AND LicenseKeyHash = @LicenseKeyHash
  AND IsRevoked = 0
  AND EndUtc > SYSUTCDATETIME()
  AND IsActivated = 0;";

            using (var con = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@CafeCode", SqlDbType.NVarChar, 100).Value = cafeCode.Trim();
                cmd.Parameters.Add("@LicenseKeyHash", SqlDbType.VarBinary, 32).Value = keyHash;
                cmd.Parameters.Add("@DeviceIdHash", SqlDbType.VarBinary, 32).Value = deviceIdHash;
                cmd.Parameters.Add("@MachineName", SqlDbType.NVarChar, 200).Value = machineName ?? "";

                con.Open();
                return cmd.ExecuteNonQuery(); // 1 = SUCCESS
            }
        }
        public static bool TryGetBestEndUtc(string cafeCode, byte[] deviceHash, out DateTime endUtc)
        {
            endUtc = DateTime.MinValue;
            if (deviceHash == null || deviceHash.Length != 32) return false;

            const string sql = @"
;WITH candidates AS (
    -- 1) Paid: CafeCode + Device
    SELECT TOP 1 EndUtc
    FROM dbo.Licenses
    WHERE IsRevoked=0 AND IsActivated=1
      AND EndUtc IS NOT NULL
      AND CafeCode=@CafeCode
      AND DeviceIdHash=@DeviceHash
    ORDER BY EndUtc DESC

    UNION ALL

    -- 2) Trial: Device + Notes='TRIAL'
    SELECT TOP 1 EndUtc
    FROM dbo.Licenses
    WHERE IsRevoked=0 AND IsActivated=1
      AND EndUtc IS NOT NULL
      AND DeviceIdHash=@DeviceHash
      AND Notes=N'TRIAL'
    ORDER BY EndUtc DESC
)
SELECT TOP 1 EndUtc
FROM candidates
ORDER BY EndUtc DESC;";

            using (var con = new SqlConnection(AppConfig.ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@CafeCode", SqlDbType.NVarChar, 100).Value = (cafeCode ?? "").Trim();
                cmd.Parameters.Add("@DeviceHash", SqlDbType.VarBinary, 32).Value = deviceHash;

                con.Open();
                var obj = cmd.ExecuteScalar();
                if (obj == null || obj == DBNull.Value) return false;

                endUtc = Convert.ToDateTime(obj);
                return true;
            }
        }

    }
}
