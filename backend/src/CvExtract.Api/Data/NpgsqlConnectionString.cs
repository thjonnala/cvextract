using Npgsql;

namespace CvExtract.Api.Data;

/// <summary>
/// Normalizes a PostgreSQL connection string. Hosts like Render/Supabase/Neon hand out a
/// URL (postgres://user:pass@host:port/db); Npgsql expects key/value form. This converts a
/// URL to Npgsql form (with SSL), and passes a key/value string through unchanged.
/// </summary>
public static class NpgsqlConnectionString
{
    public static string Normalize(string raw)
    {
        var value = (raw ?? string.Empty).Trim();
        if (!value.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
            !value.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            return value; // already key/value form
        }

        var uri = new Uri(value);
        var userInfo = uri.UserInfo.Split(':', 2);

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Username = Uri.UnescapeDataString(userInfo[0]),
            Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty,
            Database = uri.AbsolutePath.TrimStart('/'),
            // Require SSL without CA validation (Npgsql 10's Require no longer validates the cert),
            // which is what managed hosts like Render/Supabase need.
            SslMode = SslMode.Require,
        };

        return builder.ConnectionString;
    }
}
