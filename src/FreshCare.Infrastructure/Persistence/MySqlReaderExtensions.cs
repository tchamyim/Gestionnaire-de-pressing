using MySqlConnector;

namespace FreshCare.Infrastructure.Persistence;

internal static class MySqlReaderExtensions
{
    public static string GetString(this MySqlDataReader reader, string column) => reader.GetString(reader.GetOrdinal(column));
    public static int GetInt32(this MySqlDataReader reader, string column) => reader.GetInt32(reader.GetOrdinal(column));
    public static decimal GetDecimal(this MySqlDataReader reader, string column) => reader.GetDecimal(reader.GetOrdinal(column));
    public static DateTime GetDateTime(this MySqlDataReader reader, string column) => reader.GetDateTime(reader.GetOrdinal(column));
    public static bool GetBoolean(this MySqlDataReader reader, string column) => reader.GetBoolean(reader.GetOrdinal(column));
    public static bool IsDBNull(this MySqlDataReader reader, string column) => reader.IsDBNull(reader.GetOrdinal(column));
}
