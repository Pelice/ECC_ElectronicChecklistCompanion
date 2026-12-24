using Bunit;
using ECC.Core;
using ECC.Data.Models;
using ECC.Web.Components.Pages.Admin;
using ECC.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;
using Moq;

namespace ECC.Tests.Web.Admin
{
    public class ChecklistEditReorderTests : TestContext
    {
        private readonly Mock<IChecklistAdminManager> _mockAdmin;

        public ChecklistEditReorderTests()
        {
            Services.AddMudServices();
            JSInterop.Mode = JSRuntimeMode.Loose;
            _mockAdmin = new Mock<IChecklistAdminManager>();
            Services.AddSingleton(_mockAdmin.Object);
            var catalog = new Mock<ISimConnectCatalog>();
            catalog.SetupGet(c => c.Variables).Returns(new List<string> { "AIRSPEED TRUE" });
            catalog.SetupGet(c => c.DataTypes).Returns(new List<string> { "FLOAT64" });
            Services.AddSingleton(catalog.Object);
            // bUnit provides fake NavigationManager and JSInterop by default
        }

        private Checklist CreateChecklist()
        {
            return new Checklist
            {
                ChecklistId = 1,
                ChecklistName = "Test",
                AirplaneId = 1,
                Sections = new List<ChecklistSection>
                {
                    new ChecklistSection
                    {
                        SectionId = 1,
                        SectionName = "Sec 1",
                        SectionOrder = 1,
                        ChecklistItems = new List<ChecklistItem>
                        {
                            new ChecklistItem { ChecklistItemId = 1, Description = "Item A", ItemOrder = 1 },
                            new ChecklistItem { ChecklistItemId = 2, Description = "Item B", ItemOrder = 2 },
                            new ChecklistItem { ChecklistItemId = 3, Description = "Item C", ItemOrder = 3 }
                        }
                    }
                }
            };
        }

        [Fact]
        public async Task OnItemsReordered_ReordersItemsAccordingToNewIndices()
        {
            // Arrange
            var checklist = CreateChecklist();
            _mockAdmin.Setup(m => m.GetChecklistAsync(1)).ReturnsAsync(checklist);
            _mockAdmin.Setup(m => m.GetAirplanesAsync()).ReturnsAsync(new List<Airplane>
            {
                new Airplane { AirplaneId = 1, AirplaneName = "Plane" }
            });

            var cut = RenderComponent<ChecklistEdit>(parameters => parameters
                .Add(p => p.ChecklistId, 1));

            // Act — move item C (original index 2) to first position: new order [2, 0, 1]
            await cut.InvokeAsync(() => cut.Instance.OnItemsReordered(0, new[] { 2, 0, 1 }));

            // Assert
            var items = cut.Instance.GetType()
                .GetField("_model", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                ?.GetValue(cut.Instance) as Checklist;

            Assert.NotNull(items);
            var reordered = items!.Sections[0].ChecklistItems;
            Assert.Equal("Item C", reordered[0].Description);
            Assert.Equal("Item A", reordered[1].Description);
            Assert.Equal("Item B", reordered[2].Description);
            // ItemOrder renumbered sequentially
            Assert.Equal(1, reordered[0].ItemOrder);
            Assert.Equal(2, reordered[1].ItemOrder);
            Assert.Equal(3, reordered[2].ItemOrder);
        }

        [Fact]
        public void OnItemsReordered_InvalidSectionIndex_DoesNotThrow()
        {
            // Arrange
            var checklist = CreateChecklist();
            _mockAdmin.Setup(m => m.GetChecklistAsync(1)).ReturnsAsync(checklist);
            _mockAdmin.Setup(m => m.GetAirplanesAsync()).ReturnsAsync(new List<Airplane>());

            var cut = RenderComponent<ChecklistEdit>(parameters => parameters
                .Add(p => p.ChecklistId, 1));

            // Act & Assert — should not throw
            cut.Instance.OnItemsReordered(99, new[] { 0 });
            cut.Instance.OnItemsReordered(0, new[] { 99 });
        }

        [Fact]
        public void OnItemsReordered_MismatchedLength_DoesNotReorder()
        {
            // Arrange
            var checklist = CreateChecklist();
            _mockAdmin.Setup(m => m.GetChecklistAsync(1)).ReturnsAsync(checklist);
            _mockAdmin.Setup(m => m.GetAirplanesAsync()).ReturnsAsync(new List<Airplane>());

            var cut = RenderComponent<ChecklistEdit>(parameters => parameters
                .Add(p => p.ChecklistId, 1));

            // Act — wrong length (2 instead of 3)
            cut.Instance.OnItemsReordered(0, new[] { 2, 0 });

            // Assert — original order unchanged
            var model = cut.Instance.GetType()
                .GetField("_model", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                ?.GetValue(cut.Instance) as Checklist;

            Assert.Equal("Item A", model!.Sections[0].ChecklistItems[0].Description);
            Assert.Equal("Item B", model.Sections[0].ChecklistItems[1].Description);
            Assert.Equal("Item C", model.Sections[0].ChecklistItems[2].Description);
        }
    }
}
