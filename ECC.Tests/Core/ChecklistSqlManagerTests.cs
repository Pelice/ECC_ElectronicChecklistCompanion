using ECC.Core;
using ECC.Data;
using ECC.Data.Models;
using Moq;

namespace ECC.Tests.Core
{
    public class ChecklistSqlManagerTests
    {
        [Fact]
        public async Task GetAvailableAirplaneChecklists_CallsStorage()
        {
            // Arrange
            var mockStorage = new Mock<ISQLiteStorageManager>();
            var expectedAirplanes = new List<Airplane>
            {
                new Airplane { AirplaneId = 1, AirplaneName = "Boeing 737" },
                new Airplane { AirplaneId = 2, AirplaneName = "Airbus A320" }
            };
            mockStorage.Setup(s => s.GetAirplanesListAsync())
                .ReturnsAsync(expectedAirplanes);

            var manager = new ChecklistSqlManager(mockStorage.Object);

            // Act
            var result = await manager.GetAvailableAirplaneChecklists();

            // Assert
            Assert.NotNull(result);
            Assert.Equal(2, result.Count);
            mockStorage.Verify(s => s.GetAirplanesListAsync(), Times.Once);
        }

        [Fact]
        public async Task GetChecklistsForAirplane_CallsStorageWithCorrectId()
        {
            var mockStorage = new Mock<ISQLiteStorageManager>();
            var expectedChecklists = new List<Checklist>
            {
                new Checklist { ChecklistId = 2, ChecklistName = "Normal procedures", AirplaneId = 3 }
            };
            mockStorage.Setup(s => s.GetAirplaneChecklistsListForAirplaneAsync(3))
                .ReturnsAsync(expectedChecklists);

            var manager = new ChecklistSqlManager(mockStorage.Object);

            var result = await manager.GetChecklistsForAirplane(3);

            Assert.Single(result);
            Assert.Equal("Normal procedures", result[0].ChecklistName);
            mockStorage.Verify(s => s.GetAirplaneChecklistsListForAirplaneAsync(3), Times.Once);
        }

        [Fact]
        public async Task GetChecklistForAirplane_CallsStorageWithCorrectId()
        {
            // Arrange
            var mockStorage = new Mock<ISQLiteStorageManager>();
            var expectedAirplane = new Airplane
            {
                AirplaneId = 1,
                AirplaneName = "Boeing 737",
                Checklist = new List<Checklist>
                {
                    new Checklist { ChecklistId = 1, ChecklistName = "Normal" }
                }
            };
            mockStorage.Setup(s => s.GetAirplaneCheclistDataAsync(1))
                .ReturnsAsync(expectedAirplane);

            var manager = new ChecklistSqlManager(mockStorage.Object);

            // Act
            var result = await manager.GetChecklistForAirplane(1);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("Boeing 737", result.AirplaneName);
            mockStorage.Verify(s => s.GetAirplaneCheclistDataAsync(1), Times.Once);
        }

        [Fact]
        public async Task GetChecklistForAirplane_InvalidId_ReturnsNull()
        {
            // Arrange
            var mockStorage = new Mock<ISQLiteStorageManager>();
            mockStorage.Setup(s => s.GetAirplaneCheclistDataAsync(999))
                .ReturnsAsync((Airplane?)null);

            var manager = new ChecklistSqlManager(mockStorage.Object);

            // Act
            var result = await manager.GetChecklistForAirplane(999);

            // Assert
            Assert.Null(result);
        }
    }
}
