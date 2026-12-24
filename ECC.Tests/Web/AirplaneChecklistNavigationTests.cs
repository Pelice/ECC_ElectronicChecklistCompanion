using Bunit;
using ECC.Core;
using ECC.Data.Models;
using ECC.Web.Components.Index;
using ECC.Web.Components.Pages;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;
using Moq;

namespace ECC.Tests.Web.Admin
{
    public class AirplaneChecklistNavigationTests : TestContext
    {
        private readonly Mock<IChecklistManager> _manager;
        private readonly Mock<ISimConnectReader> _simConnectReader;

        public AirplaneChecklistNavigationTests()
        {
            Services.AddLogging();
            Services.AddMudServices();
            JSInterop.Mode = JSRuntimeMode.Loose;
            _manager = new Mock<IChecklistManager>();
            _simConnectReader = new Mock<ISimConnectReader>();
            Services.AddSingleton(_manager.Object);
            Services.AddSingleton(_simConnectReader.Object);
        }

        [Fact]
        public void ChecklistPage_HasBackLinkForOwningAirplane()
        {
            _manager.Setup(m => m.GetChecklistForAirplane(2)).ReturnsAsync(new Airplane
            {
                AirplaneId = 3,
                AirplaneName = "Beechcraft Baron B60",
                Checklist = new List<Checklist>
                {
                    new Checklist
                    {
                        ChecklistId = 2,
                        ChecklistName = "Normal procedures",
                        AirplaneId = 3,
                        Sections = new List<ChecklistSection>()
                    }
                }
            });

            var cut = RenderComponent<ChecklistPage>(parameters => parameters.Add(p => p.ChecklistId, 2));

            cut.WaitForAssertion(() =>
            {
                var backLink = cut.FindAll("a").FirstOrDefault(a => a.GetAttribute("href") == "/airplane/3/checklists");
                Assert.NotNull(backLink);
                Assert.Contains("Back to checklists", backLink.TextContent);
            });
        }

        [Fact]
        public void AirplaneChecklistList_LinksToChecklistIds()
        {
            _manager.Setup(m => m.GetAvailableAirplaneChecklists()).ReturnsAsync(new List<Airplane>
            {
                new Airplane { AirplaneId = 3, AirplaneName = "Beechcraft Baron B60" }
            });
            _manager.Setup(m => m.GetChecklistsForAirplane(3)).ReturnsAsync(new List<Checklist>
            {
                new Checklist { ChecklistId = 2, ChecklistName = "Normal procedures", AirplaneId = 3 }
            });

            var cut = RenderComponent<AirplaneChecklistList>(parameters => parameters.Add(p => p.AirplaneId, 3));

            cut.WaitForAssertion(() =>
            {
                Assert.Contains("Normal procedures", cut.Markup);
                Assert.Contains("/checklist/2", cut.Markup);
            });
        }

        [Fact]
        public void AircraftChecklistList_LinksToAirplaneChecklistPage()
        {
            var cut = RenderComponent<AircraftChecklistList>(parameters => parameters.Add(p => p.List, new List<Airplane>
            {
                new Airplane { AirplaneId = 3, AirplaneName = "Beechcraft Baron B60" }
            }));

            Assert.Contains("/airplane/3/checklists", cut.Markup);
        }

        [Fact]
        public void ChecklistPage_ReadButtonDisplaysSimConnectValues()
        {
            _manager.Setup(m => m.GetChecklistForAirplane(2)).ReturnsAsync(new Airplane
            {
                AirplaneId = 3,
                AirplaneName = "Beechcraft Baron B60",
                Checklist = new List<Checklist>
                {
                    new Checklist
                    {
                        ChecklistId = 2,
                        ChecklistName = "Normal procedures",
                        AirplaneId = 3,
                        Sections = new List<ChecklistSection>
                        {
                            new ChecklistSection
                            {
                                SectionName = "Engine",
                                ChecklistItems = new List<ChecklistItem>
                                {
                                    new ChecklistItem
                                    {
                                        ChecklistItemId = 10,
                                        Description = "Starter",
                                        SimConnect_VarID = "GENERAL ENG STARTER",
                                        SimConnect_ExpectedExactValue = "ON"
                                    }
                                }
                            }
                        }
                    }
                }
            });
            _simConnectReader.Setup(r => r.ReadAsync(
                    It.IsAny<IEnumerable<ChecklistItem>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<SimConnectReading>
                {
                    new SimConnectReading
                    {
                        ChecklistItemId = 10,
                        Description = "Starter",
                        VariableName = "GENERAL ENG STARTER",
                        ExpectedValue = "ON",
                        Value = "ON"
                    }
                });

            var cut = RenderComponent<ChecklistPage>(parameters => parameters.Add(p => p.ChecklistId, 2));
            var button = cut.FindAll("button").First(b => b.TextContent.Contains("Read SimConnect values"));
            button.Click();

            cut.WaitForAssertion(() =>
            {
                Assert.Contains("SimConnect current values", cut.Markup);
                Assert.Contains("ON", cut.Markup);
            });
            _simConnectReader.Verify(r => r.ReadAsync(
                It.IsAny<IEnumerable<ChecklistItem>>(),
                It.IsAny<CancellationToken>()), Times.Once);
        }
    }
}
