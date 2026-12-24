using ECC.Data;
using ECC.Data.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ECC.Tests.Data
{
    public class SQLiteStorageManagerTests : IDisposable
    {
        private readonly string _tempFolder;
        private readonly string _dbFile;
        private readonly SQLiteStorageManager _storage;

        public SQLiteStorageManagerTests()
        {
            // Crea una cartella temporanea per il test
            _tempFolder = Path.Combine(Path.GetTempPath(), $"ECCTests_{Guid.NewGuid()}");
            Directory.CreateDirectory(_tempFolder);
            _dbFile = Path.Combine(_tempFolder, "test.db");

            // Crea il DB di test con dati
            CreateTestDatabase();

            _storage = new SQLiteStorageManager(_tempFolder, "test.db");
        }

        private void CreateTestDatabase()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite($"Data Source={_dbFile}")
                .Options;

            using var context = new AppDbContext(options);
            context.Database.EnsureCreated();

            // Inserisci dati di test
            var airplane = new Airplane
            {
                AirplaneName = "Boeing 737",
                SimConnectName = "B737"
            };
            context.Airplanes.Add(airplane);
            context.SaveChanges();

            var checklist = new Checklist
            {
                ChecklistName = "Normal operation",
                AirplaneId = airplane.AirplaneId,
                Sections = new List<ChecklistSection>
                {
                    new ChecklistSection
                    {
                        SectionName = "Secure cabin",
                        SectionOrder = 1,
                        ChecklistItems = new List<ChecklistItem>
                        {
                            new ChecklistItem
                            {
                                Description = "Landing gear",
                                Value = "DOWN",
                                ItemOrder = 1,
                                Checked = false
                            },
                            new ChecklistItem
                            {
                                Description = "Speed-brakes",
                                Value = "DOWN",
                                ItemOrder = 2,
                                Checked = false
                            }
                        }
                    },
                    new ChecklistSection
                    {
                        SectionName = "Before start",
                        SectionOrder = 2,
                        ChecklistItems = new List<ChecklistItem>
                        {
                            new ChecklistItem
                            {
                                Description = "Parking brake",
                                Value = "SET",
                                ItemOrder = 1
                            }
                        }
                    }
                }
            };
            context.Checklists.Add(checklist);
            context.SaveChanges();
        }

        [Fact]
        public async Task GetAirplanesListAsync_ReturnsAirplanes()
        {
            // Act
            var result = await _storage.GetAirplanesListAsync();

            // Assert
            Assert.NotNull(result);
            Assert.Single(result);
            Assert.Equal("Boeing 737", result[0].AirplaneName);
        }

        [Fact]
        public async Task GetAirplaneChecklistsListForAirplaneAsync_ReturnsChecklists()
        {
            // Arrange
            var airplanes = await _storage.GetAirplanesListAsync();
            var airplaneId = airplanes[0].AirplaneId;

            // Act
            var result = await _storage.GetAirplaneChecklistsListForAirplaneAsync(airplaneId);

            // Assert
            Assert.NotNull(result);
            Assert.Single(result);
            Assert.Equal("Normal operation", result[0].ChecklistName);
        }

        [Fact]
        public async Task GetAirplaneCheclistDataAsync_ReturnsFullData()
        {
            // Act
            var result = await _storage.GetAirplaneCheclistDataAsync(1);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("Boeing 737", result.AirplaneName);
            Assert.Single(result.Checklist);

            var checklist = result.Checklist[0];
            Assert.Equal("Normal operation", checklist.ChecklistName);
            Assert.Equal(2, checklist.Sections.Count);

            var secureCabin = checklist.Sections.FirstOrDefault(s => s.SectionName == "Secure cabin");
            Assert.NotNull(secureCabin);
            Assert.Equal(2, secureCabin.ChecklistItems.Count);
        }

        [Fact]
        public async Task GetAirplaneCheclistDataAsync_InvalidId_ReturnsNull()
        {
            // Act
            var result = await _storage.GetAirplaneCheclistDataAsync(999);

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public void Constructor_InvalidFolder_ThrowsException()
        {
            // Act & Assert
            var ex = Assert.Throws<Exception>(() =>
                new SQLiteStorageManager("/nonexistent/folder", "test.db"));
            Assert.Contains("not found", ex.Message);
        }

        public void Dispose()
        {
            // Non eliminiamo la cartella temp per evitare problemi di file bloccati da SQLite
            // I file temp vengono puliti dal sistema operativo
        }
    }
}
