using Npgsql;

namespace AkilliAsistan.Data.Context;

/// <summary>
/// Hem standart Npgsql anahtar-değer dizesini hem Neon PostgreSQL URI biçimini destekler.
/// </summary>
public static class ConnectionStringHelper
{
    public static string Normalize(string rawConnectionString)
    {
        if (string.IsNullOrWhiteSpace(rawConnectionString))
        {
            throw new InvalidOperationException("Veritabanı bağlantı dizesi boş olamaz.");
        }

        var trimmed = rawConnectionString.Trim();
        if (!trimmed.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
            !trimmed.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            return trimmed;
        }

        var uri = new Uri(trimmed);
        var userInfo = uri.UserInfo.Split(':', 2);
        var username = Uri.UnescapeDataString(userInfo[0]);
        var password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty;

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = uri.AbsolutePath.TrimStart('/'),
            Username = username,
            Password = password,
            SslMode = SslMode.Require
        };

        var query = uri.Query.TrimStart('?');
        if (!string.IsNullOrWhiteSpace(query))
        {
            foreach (var pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                var kv = pair.Split('=', 2);
                var key = Uri.UnescapeDataString(kv[0]).ToLowerInvariant();
                var value = kv.Length > 1 ? Uri.UnescapeDataString(kv[1]) : string.Empty;

                if (key == "sslmode" && Enum.TryParse<SslMode>(value, ignoreCase: true, out var sslMode))
                {
                    builder.SslMode = sslMode;
                }
                else if (key == "channel_binding" && Enum.TryParse<ChannelBinding>(value, ignoreCase: true, out var channelBinding))
                {
                    builder.ChannelBinding = channelBinding;
                }
            }
        }

        return builder.ConnectionString;
    }
}
