using ECC.Data;
using Microsoft.Data.Sqlite;

namespace ECC.Tests.Data
{
    public class DatabaseSchemaTests
    {
        [Fact]
        public void SQLiteStorageManager_AddsMissingSimConnectColumns()
        {
            var folder = Path.Combine(Path.GetTempPath(), $"ECCSchemaTests_{Guid.NewGuid()}");
            Directory.CreateDirectory(folder);
            var dbFile = Path.Combine(folder, "test.db");

            using (var connection = new SqliteConnection($"Data Source={dbFile}"))
            {
                connection.Open();
                using var setupCommand = connection.CreateCommand();
                setupCommand.CommandText = "CREATE TABLE ChecklistItems (ChecklistItemId INTEGER PRIMARY KEY);";
                setupCommand.ExecuteNonQuery();
                setupCommand.CommandText = "INSERT INTO ChecklistItems (ChecklistItemId) VALUES (1);";
                setupCommand.ExecuteNonQuery();
            }

            _ = new SQLiteStorageManager(folder, "test.db");

            using var verification = new SqliteConnection($"Data Source={dbFile}");
            verification.Open();
            using var command = verification.CreateCommand();
            command.CommandText = "SELECT name FROM pragma_table_info('ChecklistItems');";
            var columns = new List<string>();
            using (var reader = command.ExecuteReader())
            {
                while (reader.Read())
                    columns.Add(reader.GetString(0));
            }

            Assert.Contains("SimConnect_Unit", columns);
            Assert.Contains("SimConnect_DataType", columns);

            command.CommandText = "SELECT SimConnect_DataType FROM ChecklistItems WHERE ChecklistItemId = 1;";
            Assert.Equal("FLOAT64", command.ExecuteScalar());
        }
    }
}
