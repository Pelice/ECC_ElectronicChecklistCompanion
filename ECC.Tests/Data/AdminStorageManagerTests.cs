using ECC.Core;
using ECC.Data;
using ECC.Data.Models;
using ECC.Web.Services;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace ECC.Tests.Data
{
    public class AdminStorageManagerTests : IDisposable
    {
        private readonly string _tempFolder;
        private readonly AdminStorageManager _storage;
        private readonly ChecklistAdminManager _manager;

        public AdminStorageManagerTests()
        {
            _tempFolder = Path.Combine(Path.GetTempPath(), $"ECCAdminTests_{Guid.NewGuid()}");
            Directory.CreateDirectory(_tempFolder);

            // Crea un DB vuoto con lo schema
            var dbFile = Path.Combine(_tempFolder, "test.db");
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite($"Data Source={dbFile}")
                .Options;
            using (var ctx = new AppDbContext(options))
            {
                ctx.Database.EnsureCreated();
            }

            _storage = new AdminStorageManager(_tempFolder, "test.db");
            _manager = new ChecklistAdminManager(_storage);
        }

        // ===== Airplane CRUD =====

        [Fact]
        public async Task SaveAirplane_New_CreatesAirplane()
        {
            // Arrange
            var airplane = new Airplane { AirplaneName = "Test Plane", SimConnectName = "TEST" };

            // Act
            var saved = await _manager.SaveAirplaneAsync(airplane);

            // Assert
            Assert.NotEqual(0, saved.AirplaneId);
            var all = await _manager.GetAirplanesAsync();
            Assert.Single(all);
            Assert.Equal("Test Plane", all[0].AirplaneName);
        }

        [Fact]
        public async Task SaveAirplane_Existing_UpdatesAirplane()
        {
            // Arrange
            var airplane = new Airplane { AirplaneName = "Old Name" };
            var saved = await _manager.SaveAirplaneAsync(airplane);

            // Act
            saved.AirplaneName = "New Name";
            await _manager.SaveAirplaneAsync(saved);

            // Assert
            var loaded = await _manager.GetAirplaneAsync(saved.AirplaneId);
            Assert.Equal("New Name", loaded?.AirplaneName);
        }

        [Fact]
        public async Task SaveAirplane_EmptyName_Throws()
        {
            // Arrange
            var airplane = new Airplane { AirplaneName = "" };

            // Act & Assert
            await Assert.ThrowsAsync<ArgumentException>(() => _manager.SaveAirplaneAsync(airplane));
        }

        [Fact]
        public async Task DeleteAirplane_RemovesAirplaneAndChecklists()
        {
            // Arrange
            var airplane = await _manager.SaveAirplaneAsync(new Airplane { AirplaneName = "Plane" });
            var checklist = new Checklist
            {
                ChecklistName = "Test Checklist",
                AirplaneId = airplane.AirplaneId,
                Sections = new List<ChecklistSection>
                {
                    new ChecklistSection
                    {
                        SectionName = "Section",
                        ChecklistItems = new List<ChecklistItem>
                        {
                            new ChecklistItem { Description = "Item" }
                        }
                    }
                }
            };
            var savedChecklist = await _manager.SaveChecklistAsync(checklist);

            // Act
            await _manager.DeleteAirplaneAsync(airplane.AirplaneId);

            // Assert
            Assert.Null(await _manager.GetAirplaneAsync(airplane.AirplaneId));
            Assert.Null(await _manager.GetChecklistAsync(savedChecklist.ChecklistId));
        }

        // ===== Checklist CRUD =====

        [Fact]
        public async Task SaveChecklist_New_CreatesFullGraph()
        {
            // Arrange
            var airplane = await _manager.SaveAirplaneAsync(new Airplane { AirplaneName = "Plane" });
            var checklist = new Checklist
            {
                ChecklistName = "My Checklist",
                AirplaneId = airplane.AirplaneId,
                Sections = new List<ChecklistSection>
                {
                    new ChecklistSection
                    {
                        SectionName = "Sec 1",
                        ChecklistItems = new List<ChecklistItem>
                        {
                            new ChecklistItem { Description = "Item 1", Value = "V1" },
                            new ChecklistItem { Description = "Item 2", Value = "V2" }
                        }
                    }
                }
            };

            // Act
            var saved = await _manager.SaveChecklistAsync(checklist);

            // Assert
            Assert.NotEqual(0, saved.ChecklistId);
            var loaded = await _manager.GetChecklistAsync(saved.ChecklistId);
            Assert.NotNull(loaded);
            Assert.Single(loaded.Sections);
            Assert.Equal(2, loaded.Sections[0].ChecklistItems.Count);
        }

        [Fact]
        public async Task SaveChecklist_Existing_UpdatesAndSyncsSections()
        {
            // Arrange
            var airplane = await _manager.SaveAirplaneAsync(new Airplane { AirplaneName = "Plane" });
            var checklist = new Checklist
            {
                ChecklistName = "Original",
                AirplaneId = airplane.AirplaneId,
                Sections = new List<ChecklistSection>
                {
                    new ChecklistSection
                    {
                        SectionName = "Sec 1",
                        ChecklistItems = new List<ChecklistItem>
                        {
                            new ChecklistItem { Description = "Item 1" },
                            new ChecklistItem { Description = "Item 2" }
                        }
                    },
                    new ChecklistSection { SectionName = "Sec 2" }
                }
            };
            var saved = await _manager.SaveChecklistAsync(checklist);
            var loaded = await _manager.GetChecklistAsync(saved.ChecklistId);
            var sectionToKeep = loaded!.Sections.First();
            var sectionToRemove = loaded.Sections.Last();

            // Act - update: rename, remove one section, remove one item from the other
            loaded.ChecklistName = "Updated";
            loaded.Sections.Remove(sectionToRemove);
            sectionToKeep.ChecklistItems.RemoveAt(1);
            sectionToKeep.ChecklistItems[0].Description = "Item 1 Updated";

            await _manager.SaveChecklistAsync(loaded);

            // Assert
            var updated = await _manager.GetChecklistAsync(saved.ChecklistId);
            Assert.Equal("Updated", updated?.ChecklistName);
            Assert.Single(updated!.Sections);
            Assert.Single(updated.Sections[0].ChecklistItems);
            Assert.Equal("Item 1 Updated", updated.Sections[0].ChecklistItems[0].Description);
        }

        [Fact]
        public async Task SaveChecklist_EmptyName_Throws()
        {
            // Arrange
            var checklist = new Checklist { ChecklistName = "" };

            // Act & Assert
            await Assert.ThrowsAsync<ArgumentException>(() => _manager.SaveChecklistAsync(checklist));
        }

        [Fact]
        public async Task DeleteChecklist_RemovesChecklistSectionsAndItems()
        {
            // Arrange
            var airplane = await _manager.SaveAirplaneAsync(new Airplane { AirplaneName = "Plane" });
            var checklist = new Checklist
            {
                ChecklistName = "To Delete",
                AirplaneId = airplane.AirplaneId,
                Sections = new List<ChecklistSection>
                {
                    new ChecklistSection
                    {
                        SectionName = "Sec",
                        ChecklistItems = new List<ChecklistItem> { new ChecklistItem { Description = "Item" } }
                    }
                }
            };
            var saved = await _manager.SaveChecklistAsync(checklist);

            // Act
            await _manager.DeleteChecklistAsync(saved.ChecklistId);

            // Assert
            Assert.Null(await _manager.GetChecklistAsync(saved.ChecklistId));
            // L'airplane deve ancora esistere
            Assert.NotNull(await _manager.GetAirplaneAsync(airplane.AirplaneId));
        }

        [Fact]
        public async Task GetChecklists_FilterByAirplane()
        {
            // Arrange
            var plane1 = await _manager.SaveAirplaneAsync(new Airplane { AirplaneName = "Plane 1" });
            var plane2 = await _manager.SaveAirplaneAsync(new Airplane { AirplaneName = "Plane 2" });
            await _manager.SaveChecklistAsync(new Checklist { ChecklistName = "C1", AirplaneId = plane1.AirplaneId });
            await _manager.SaveChecklistAsync(new Checklist { ChecklistName = "C2", AirplaneId = plane2.AirplaneId });

            // Act
            var plane1Checklists = await _manager.GetChecklistsAsync(plane1.AirplaneId);
            var allChecklists = await _manager.GetChecklistsAsync();

            // Assert
            Assert.Single(plane1Checklists);
            Assert.Equal("C1", plane1Checklists[0].ChecklistName);
            Assert.Equal(2, allChecklists.Count);
        }

        [Fact]
        public async Task SaveChecklist_AutoMatchesAndPersistsSimConnectData()
        {
            var catalog = new Mock<ISimConnectCatalog>();
            catalog.SetupGet(c => c.Variables).Returns(new List<string> { "BRAKE PARKING INDICATOR" });
            var manager = new ChecklistAdminManager(
                _storage,
                new SimConnectAutoMatcher(catalog.Object));
            var airplane = await _manager.SaveAirplaneAsync(new Airplane { AirplaneName = "Plane" });
            var checklist = new Checklist
            {
                ChecklistName = "Auto match",
                AirplaneId = airplane.AirplaneId,
                Sections = new List<ChecklistSection>
                {
                    new ChecklistSection
                    {
                        SectionName = "Before start",
                        ChecklistItems = new List<ChecklistItem>
                        {
                            new ChecklistItem
                            {
                                Description = "Parking brake",
                                SimConnect_DataType = string.Empty
                            }
                        }
                    }
                }
            };

            var saved = await manager.SaveChecklistAsync(checklist);
            var loaded = await _manager.GetChecklistAsync(saved.ChecklistId);
            var item = Assert.Single(Assert.Single(loaded!.Sections).ChecklistItems);

            Assert.Equal("BRAKE PARKING INDICATOR", item.SimConnect_VarID);
            Assert.Equal("FLOAT64", item.SimConnect_DataType);
        }

        public void Dispose()
        {
            // Non eliminiamo per evitare file bloccati da SQLite
        }
    }
}
