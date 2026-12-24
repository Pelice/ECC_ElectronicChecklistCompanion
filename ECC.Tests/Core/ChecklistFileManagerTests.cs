using ECC.Core;
using ECC.Data.Models;
using Moq;
using Serilog;
using System.Text.Json;

namespace ECC.Tests.Core
{
    public class ChecklistFileManagerTests : IDisposable
    {
        private readonly string _tempFolder;
        private readonly Mock<ILogger> _mockLogger;

        public ChecklistFileManagerTests()
        {
            _tempFolder = Path.Combine(Path.GetTempPath(), $"ECCFileTests_{Guid.NewGuid()}");
            Directory.CreateDirectory(_tempFolder);
            _mockLogger = new Mock<ILogger>();
        }

        [Fact]
        public async Task GetAvailableAirplaneChecklists_ValidJsonFile_ReturnsAirplane()
        {
            // Arrange
            var airplane = new Airplane
            {
                AirplaneId = 1,
                AirplaneName = "Test Plane",
                Checklist = new List<Checklist>()
            };
            var json = JsonSerializer.Serialize(airplane);
            File.WriteAllText(Path.Combine(_tempFolder, "test.json"), json);

            var manager = new ChecklistFileManager(_tempFolder, _mockLogger.Object);

            // Act
            var result = await manager.GetAvailableAirplaneChecklists();

            // Assert
            Assert.NotNull(result);
            Assert.Single(result);
            Assert.Equal("Test Plane", result[0].AirplaneName);
        }

        [Fact]
        public async Task GetAvailableAirplaneChecklists_EmptyFolder_ThrowsException()
        {
            // Arrange
            var manager = new ChecklistFileManager(_tempFolder, _mockLogger.Object);

            // Act & Assert
            var ex = await Assert.ThrowsAsync<Exception>(() => manager.GetAvailableAirplaneChecklists());
            Assert.Contains("no checklists", ex.Message);
        }

        [Fact]
        public async Task GetAvailableAirplaneChecklists_DuplicateIds_SkipsDuplicates()
        {
            // Arrange
            var airplane1 = new Airplane { AirplaneId = 1, AirplaneName = "Plane 1" };
            var airplane2 = new Airplane { AirplaneId = 1, AirplaneName = "Plane 1 Duplicate" };

            File.WriteAllText(Path.Combine(_tempFolder, "plane1.json"),
                JsonSerializer.Serialize(airplane1));
            File.WriteAllText(Path.Combine(_tempFolder, "plane2.json"),
                JsonSerializer.Serialize(airplane2));

            var manager = new ChecklistFileManager(_tempFolder, _mockLogger.Object);

            // Act
            var result = await manager.GetAvailableAirplaneChecklists();

            // Assert
            Assert.Single(result);
            // Il logger dovrebbe essere chiamato per il duplicato
            // Verifichiamo che il risultato contenga un solo airplane
        }

        [Fact]
        public async Task GetChecklistForAirplane_ExistingId_ReturnsAirplane()
        {
            // Arrange
            var airplane = new Airplane
            {
                AirplaneId = 1,
                AirplaneName = "Test Plane",
                Checklist = new List<Checklist> { new Checklist { ChecklistId = 1 } }
            };
            File.WriteAllText(Path.Combine(_tempFolder, "test.json"),
                JsonSerializer.Serialize(airplane));

            var manager = new ChecklistFileManager(_tempFolder, _mockLogger.Object);
            await manager.GetAvailableAirplaneChecklists();

            // Act
            var result = await manager.GetChecklistForAirplane(1);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("Test Plane", result.AirplaneName);
        }

        [Fact]
        public async Task GetChecklistForAirplane_NonExistingId_ReturnsNull()
        {
            // Arrange
            var airplane = new Airplane { AirplaneId = 1, AirplaneName = "Test Plane" };
            File.WriteAllText(Path.Combine(_tempFolder, "test.json"),
                JsonSerializer.Serialize(airplane));

            var manager = new ChecklistFileManager(_tempFolder, _mockLogger.Object);
            await manager.GetAvailableAirplaneChecklists();

            // Act
            var result = await manager.GetChecklistForAirplane(999);

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public void Constructor_NullFolder_ThrowsArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() =>
                new ChecklistFileManager(null!, _mockLogger.Object));
        }

        [Fact]
        public void Constructor_NonExistentFolder_ThrowsArgumentException()
        {
            // Act & Assert
            Assert.Throws<ArgumentException>(() =>
                new ChecklistFileManager("/nonexistent/folder", _mockLogger.Object));
        }

        public void Dispose()
        {
            if (Directory.Exists(_tempFolder))
            {
                try
                {
                    Directory.Delete(_tempFolder, recursive: true);
                }
                catch
                {
                    // Ignora errori di cleanup
                }
            }
        }
    }
}
