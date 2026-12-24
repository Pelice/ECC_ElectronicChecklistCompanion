using Bunit;
using ECC.Core;
using ECC.Data.Models;
using ECC.Web.Components.Checklist;
using ECC.Web.Components.Index;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;
using Moq;

namespace ECC.Tests.Web.Components
{
    public class AircraftChecklistListTests : TestContext
    {
        public AircraftChecklistListTests()
        {
            // Configura i servizi MudBlazor necessari per il rendering
            Services.AddMudServices();
        }

        [Fact]
        public void RendersListOfAirplanes()
        {
            // Arrange
            var airplanes = new List<Airplane>
            {
                new Airplane { AirplaneId = 1, AirplaneName = "Boeing 737" },
                new Airplane { AirplaneId = 2, AirplaneName = "Airbus A320" }
            };

            // Act
            var cut = RenderComponent<AircraftChecklistList>(parameters =>
                parameters.Add(p => p.List, airplanes));

            // Assert
            Assert.NotNull(cut);
            Assert.Contains("Boeing 737", cut.Markup);
            Assert.Contains("Airbus A320", cut.Markup);
        }

        [Fact]
        public void RendersEmptyList_WhenNoAirplanes()
        {
            // Act
            var cut = RenderComponent<AircraftChecklistList>(parameters =>
                parameters.Add(p => p.List, new List<Airplane>()));

            // Assert
            Assert.NotNull(cut);
            Assert.DoesNotContain("btn", cut.Markup);
        }
    }

    public class SectionViewTests : TestContext
    {
        public SectionViewTests()
        {
            Services.AddMudServices();
        }

        [Fact]
        public void RendersSectionNameAndItems()
        {
            // Arrange
            var items = new List<ChecklistItem>
            {
                new ChecklistItem { Description = "Item 1", Value = "VALUE1" },
                new ChecklistItem { Description = "Item 2", Value = "VALUE2" }
            };

            // Act
            var cut = RenderComponent<SectionView>(parameters => parameters
                .Add(p => p.SectionName, "Test Section")
                .Add(p => p.ChecklistItems, items));

            // Assert
            Assert.NotNull(cut);
            Assert.Contains("Test Section", cut.Markup);
            Assert.Contains("Item 1", cut.Markup);
            Assert.Contains("Item 2", cut.Markup);
        }

        [Fact]
        public void RendersEmptySection_WhenNoItems()
        {
            // Act
            var cut = RenderComponent<SectionView>(parameters => parameters
                .Add(p => p.SectionName, "Empty Section")
                .Add(p => p.ChecklistItems, new List<ChecklistItem>()));

            // Assert
            Assert.NotNull(cut);
            Assert.Contains("Empty Section", cut.Markup);
        }

        [Fact]
        public void ShowsStartGuidedButton_WhenItemsExist()
        {
            // Arrange
            var items = new List<ChecklistItem>
            {
                new ChecklistItem { Description = "Item 1", Value = "V1" }
            };

            // Act
            var cut = RenderComponent<SectionView>(parameters => parameters
                .Add(p => p.SectionName, "Test Section")
                .Add(p => p.ChecklistItems, items));

            // Assert
            Assert.Contains("Start guided check", cut.Markup);
        }

        [Fact]
        public void GuidedMode_ShowsFirstItemAndProgress()
        {
            // Arrange
            var items = new List<ChecklistItem>
            {
                new ChecklistItem { Description = "Item 1", Value = "V1" },
                new ChecklistItem { Description = "Item 2", Value = "V2" },
                new ChecklistItem { Description = "Item 3", Value = "V3" }
            };

            var cut = RenderComponent<SectionView>(parameters => parameters
                .Add(p => p.SectionName, "Test Section")
                .Add(p => p.ChecklistItems, items));

            // Act - click start guided
            var startButton = cut.FindAll("button").First(b => b.TextContent.Contains("Start guided check"));
            startButton.Click();

            // Assert
            Assert.Contains("Item 1 of 3", cut.Markup);
            Assert.Contains("Confirm", cut.Markup);
        }

        [Fact]
        public void GuidedMode_ConfirmAndNext_AdvancesToNextItem()
        {
            // Arrange
            var items = new List<ChecklistItem>
            {
                new ChecklistItem { Description = "Item 1", Value = "V1" },
                new ChecklistItem { Description = "Item 2", Value = "V2" }
            };

            var cut = RenderComponent<SectionView>(parameters => parameters
                .Add(p => p.SectionName, "Test Section")
                .Add(p => p.ChecklistItems, items));

            // Start guided mode
            var startButton = cut.FindAll("button").First(b => b.TextContent.Contains("Start guided check"));
            startButton.Click();

            // Act - confirm first item
            var confirmButton = cut.FindAll("button").First(b => b.TextContent.Contains("Confirm"));
            confirmButton.Click();

            // Assert
            Assert.Contains("Item 2 of 2", cut.Markup);
            Assert.True(items[0].Checked);
            Assert.False(items[1].Checked);
        }

        [Fact]
        public void GuidedMode_CompletesSection_AfterAllItemsConfirmed()
        {
            // Arrange
            var items = new List<ChecklistItem>
            {
                new ChecklistItem { Description = "Item 1", Value = "V1" }
            };

            var cut = RenderComponent<SectionView>(parameters => parameters
                .Add(p => p.SectionName, "Test Section")
                .Add(p => p.ChecklistItems, items));

            // Start guided mode
            var startButton = cut.FindAll("button").First(b => b.TextContent.Contains("Start guided check"));
            startButton.Click();

            // Act - confirm the only item
            var confirmButton = cut.FindAll("button").First(b => b.TextContent.Contains("Confirm"));
            confirmButton.Click();

            // Assert
            Assert.Contains("completed", cut.Markup.ToLower());
            Assert.True(items[0].Checked);
        }

        [Fact]
        public void GuidedMode_ExitReturnsToNormalView()
        {
            // Arrange
            var items = new List<ChecklistItem>
            {
                new ChecklistItem { Description = "Item 1", Value = "V1" }
            };

            var cut = RenderComponent<SectionView>(parameters => parameters
                .Add(p => p.SectionName, "Test Section")
                .Add(p => p.ChecklistItems, items));

            // Start guided mode
            var startButton = cut.FindAll("button").First(b => b.TextContent.Contains("Start guided check"));
            startButton.Click();

            // Act - exit guided mode
            var exitButton = cut.FindAll("button").First(b => b.TextContent.Contains("Exit guided"));
            exitButton.Click();

            // Assert
            Assert.Contains("Start guided check", cut.Markup);
        }

        [Fact]
        public void GuidedMode_ViewportShowsAllItemsWithIds()
        {
            // Arrange
            var items = new List<ChecklistItem>
            {
                new ChecklistItem { Description = "Item 1", Value = "V1" },
                new ChecklistItem { Description = "Item 2", Value = "V2" },
                new ChecklistItem { Description = "Item 3", Value = "V3" }
            };

            var cut = RenderComponent<SectionView>(parameters => parameters
                .Add(p => p.SectionName, "Test Section")
                .Add(p => p.ChecklistItems, items));

            // Start guided mode
            var startButton = cut.FindAll("button").First(b => b.TextContent.Contains("Start guided check"));
            startButton.Click();

            // Assert - all items are rendered with guided-item ids
            Assert.Contains("guided-item-0", cut.Markup);
            Assert.Contains("guided-item-1", cut.Markup);
            Assert.Contains("guided-item-2", cut.Markup);
            Assert.Contains("Item 1", cut.Markup);
            Assert.Contains("Item 2", cut.Markup);
            Assert.Contains("Item 3", cut.Markup);
            Assert.Contains("guided-viewport", cut.Markup);
        }

        [Fact]
        public void GuidedMode_AfterConfirm_ShowsCompletedAndCurrentStates()
        {
            // Arrange
            var items = new List<ChecklistItem>
            {
                new ChecklistItem { Description = "Item 1", Value = "V1" },
                new ChecklistItem { Description = "Item 2", Value = "V2" }
            };

            var cut = RenderComponent<SectionView>(parameters => parameters
                .Add(p => p.SectionName, "Test Section")
                .Add(p => p.ChecklistItems, items));

            // Start guided mode
            var startButton = cut.FindAll("button").First(b => b.TextContent.Contains("Start guided check"));
            startButton.Click();

            // Act - confirm first item
            var confirmButton = cut.FindAll("button").First(b => b.TextContent.Contains("Confirm"));
            confirmButton.Click();

            // Assert - first item is checked, we're on item 2
            Assert.True(items[0].Checked);
            Assert.False(items[1].Checked);
            Assert.Contains("Item 2 of 2", cut.Markup);
        }
    }

    public class ChecklistItemViewTests : TestContext
    {
        public ChecklistItemViewTests()
        {
            Services.AddMudServices();
        }

        [Fact]
        public void RendersItemDescriptionAndValue()
        {
            // Arrange
            var item = new ChecklistItem
            {
                Description = "Landing gear",
                Value = "DOWN",
                Notes = "Check gear down"
            };

            // Act
            var cut = RenderComponent<ChecklistItemView>(parameters =>
                parameters.Add(p => p.Item, item));

            // Assert
            Assert.NotNull(cut);
            Assert.Contains("Landing gear", cut.Markup);
            Assert.Contains("DOWN", cut.Markup);
            Assert.Contains("Check gear down", cut.Markup);
        }

        [Fact]
        public void ToggleChecked_ChangesCheckedState()
        {
            // Arrange
            var item = new ChecklistItem
            {
                Description = "Test item",
                Checked = false
            };

            var cut = RenderComponent<ChecklistItemView>(parameters =>
                parameters.Add(p => p.Item, item));

            // Act - trova l'elemento cliccabile e simula il click
            var paper = cut.Find(".mud-paper");
            paper.Click();

            // Assert
            Assert.True(item.Checked);
        }

        [Fact]
        public void ShowsCheckIcon_WhenItemIsChecked()
        {
            // Arrange
            var item = new ChecklistItem
            {
                Description = "Test item",
                Checked = true
            };

            // Act
            var cut = RenderComponent<ChecklistItemView>(parameters =>
                parameters.Add(p => p.Item, item));

            // Assert
            Assert.NotNull(cut);
            Assert.Contains("svg", cut.Markup);
        }

        [Fact]
        public void HandlesNullItem_Gracefully()
        {
            // Act
            var cut = RenderComponent<ChecklistItemView>(parameters =>
                parameters.Add(p => p.Item, (ChecklistItem?)null));

            // Assert
            Assert.NotNull(cut);
        }
    }
}
