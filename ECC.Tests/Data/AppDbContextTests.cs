using ECC.Data;
using ECC.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace ECC.Tests.Data
{
    public class AppDbContextTests : IDisposable
    {
        private readonly AppDbContext _context;

        public AppDbContextTests()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;
            _context = new AppDbContext(options);
            _context.Database.EnsureCreated();
        }

        [Fact]
        public async Task CanAddAirplane()
        {
            // Arrange
            var airplane = new Airplane
            {
                AirplaneName = "Test Plane",
                SimConnectName = "TEST"
            };

            // Act
            _context.Airplanes.Add(airplane);
            await _context.SaveChangesAsync();

            // Assert
            var saved = await _context.Airplanes.FirstOrDefaultAsync(a => a.AirplaneName == "Test Plane");
            Assert.NotNull(saved);
            Assert.Equal("Test Plane", saved.AirplaneName);
            Assert.Equal("TEST", saved.SimConnectName);
        }

        [Fact]
        public async Task CanAddChecklistWithSectionsAndItems()
        {
            // Arrange
            var airplane = new Airplane { AirplaneName = "Test Plane" };
            _context.Airplanes.Add(airplane);
            await _context.SaveChangesAsync();

            var checklist = new Checklist
            {
                ChecklistName = "Test Checklist",
                AirplaneId = airplane.AirplaneId,
                Sections = new List<ChecklistSection>
                {
                    new ChecklistSection
                    {
                        SectionName = "Test Section",
                        SectionOrder = 1,
                        ChecklistItems = new List<ChecklistItem>
                        {
                            new ChecklistItem
                            {
                                Description = "Test Item",
                                Value = "TEST",
                                ItemOrder = 1
                            }
                        }
                    }
                }
            };

            // Act
            _context.Checklists.Add(checklist);
            await _context.SaveChangesAsync();

            // Assert
            var saved = await _context.Checklists
                .Include(c => c.Sections)
                    .ThenInclude(s => s.ChecklistItems)
                .FirstOrDefaultAsync(c => c.ChecklistName == "Test Checklist");

            Assert.NotNull(saved);
            Assert.Single(saved.Sections);
            Assert.Single(saved.Sections.First().ChecklistItems);
            Assert.Equal("Test Item", saved.Sections.First().ChecklistItems.First().Description);
        }

        [Fact]
        public async Task CanQueryAirplaneWithChecklist()
        {
            // Arrange
            var airplane = new Airplane { AirplaneName = "Boeing 737" };
            _context.Airplanes.Add(airplane);
            await _context.SaveChangesAsync();

            var checklist = new Checklist
            {
                ChecklistName = "Normal",
                AirplaneId = airplane.AirplaneId
            };
            _context.Checklists.Add(checklist);
            await _context.SaveChangesAsync();

            // Act
            var result = await _context.Airplanes
                .Where(a => a.Checklist.Any(c => c.ChecklistId == checklist.ChecklistId))
                .FirstOrDefaultAsync();

            // Assert
            Assert.NotNull(result);
            Assert.Equal("Boeing 737", result.AirplaneName);
        }

        [Fact]
        public async Task CanDeleteAirplaneCascadesToChecklists()
        {
            // Arrange
            var airplane = new Airplane { AirplaneName = "Test Plane" };
            _context.Airplanes.Add(airplane);
            await _context.SaveChangesAsync();

            var checklist = new Checklist
            {
                ChecklistName = "Test",
                AirplaneId = airplane.AirplaneId
            };
            _context.Checklists.Add(checklist);
            await _context.SaveChangesAsync();

            var checklistId = checklist.ChecklistId;

            // Act
            _context.Airplanes.Remove(airplane);
            await _context.SaveChangesAsync();

            // Assert
            var deletedChecklist = await _context.Checklists.FindAsync(checklistId);
            Assert.Null(deletedChecklist);
        }

        public void Dispose()
        {
            _context.Dispose();
        }
    }
}
