using Microsoft.Data.Sqlite;

namespace ECC.Data
{
    internal static class DatabaseSchema
    {
        public static void EnsureSimConnectColumns(string dbPath)
        {
            using var connection = new SqliteConnection($"Data Source={dbPath}");
            connection.Open();

            EnsureColumn(connection, "SimConnect_Unit", "TEXT NULL");
            EnsureColumn(connection, "SimConnect_DataType", "TEXT NULL DEFAULT 'FLOAT64'");
        }

        private static void EnsureColumn(SqliteConnection connection, string columnName, string definition)
        {
            using var command = connection.CreateCommand();
            command.CommandText = $"SELECT COUNT(*) FROM pragma_table_info('ChecklistItems') WHERE name = '{columnName}';";
            var exists = Convert.ToInt32(command.ExecuteScalar()) > 0;
            if (exists)
                return;

            command.CommandText = $"ALTER TABLE ChecklistItems ADD COLUMN {columnName} {definition};";
            command.ExecuteNonQuery();
        }
    }
}
