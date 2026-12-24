using Bunit;
using ECC.Core;
using ECC.Data.Models;
using ECC.Web.Components.Pages.Admin;
using ECC.Web.Services;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using Moq;

namespace ECC.Tests.Web.Admin
{
    public class ChecklistEditDeleteTests : TestContext
    {
        private readonly Mock<IChecklistAdminManager> _mockAdmin;
        private readonly Mock<IDialogService> _mockDialog;

        public ChecklistEditDeleteTests()
        {
            Services.AddLogging();
            Services.AddMudServices();
            JSInterop.Mode = JSRuntimeMode.Loose;
            _mockAdmin = new Mock<IChecklistAdminManager>();
            Services.AddSingleton(_mockAdmin.Object);
            var catalog = new Mock<ISimConnectCatalog>();
            catalog.SetupGet(c => c.Variables).Returns(new List<string> { "AIRSPEED TRUE", "GEAR HANDLE POSITION" });
            catalog.SetupGet(c => c.DataTypes).Returns(new List<string> { "FLOAT64", "INT32" });
            catalog.Setup(c => c.GetDataType("GEAR HANDLE POSITION")).Returns("INT32");
            Services.AddSingleton(catalog.Object);
            _mockDialog = new Mock<IDialogService>();
            Services.AddSingleton(_mockDialog.Object);
        }

        private static Checklist CreateChecklist()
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
                    },
                    new ChecklistSection
                    {
                        SectionId = 2,
                        SectionName = "Sec 2",
                        SectionOrder = 2,
                        ChecklistItems = new List<ChecklistItem>()
                    }
                }
            };
        }

        private IRenderedComponent<ChecklistEdit> RenderEdit()
        {
            _mockAdmin.Setup(m => m.GetChecklistAsync(1)).ReturnsAsync(CreateChecklist());
            _mockAdmin.Setup(m => m.GetAirplanesAsync()).ReturnsAsync(new List<Airplane>());
            return RenderComponent<ChecklistEdit>(parameters => parameters.Add(p => p.ChecklistId, 1));
        }

        private static Checklist GetModel(IRenderedComponent<ChecklistEdit> cut)
        {
            return (Checklist)cut.Instance.GetType()
                .GetField("_model", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
                .GetValue(cut.Instance)!;
        }

        private static Task InvokePrivate(IRenderedComponent<ChecklistEdit> cut, string methodName, params object[] args)
        {
            var method = typeof(ChecklistEdit).GetMethod(methodName,
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
            return (Task)method.Invoke(cut.Instance, args)!;
        }

        private void SetupDialog(bool? result)
        {
            _mockDialog.Setup(d => d.ShowMessageBox(
                    It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
                    It.IsAny<string>(), It.IsAny<string>(), It.IsAny<DialogOptions>()))
                .ReturnsAsync(result);
        }

        [Fact]
        public async Task RemoveItem_Confirmed_RemovesItem()
        {
            SetupDialog(true);
            var cut = RenderEdit();

            await cut.InvokeAsync(() => InvokePrivate(cut, "RemoveItem", 0, 0));

            _mockDialog.Verify(d => d.ShowMessageBox(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<DialogOptions>()), Times.Once);
            Assert.Equal(2, GetModel(cut).Sections[0].ChecklistItems.Count);
            Assert.Equal("Item B", GetModel(cut).Sections[0].ChecklistItems[0].Description);
        }

        [Fact]
        public async Task RemoveItem_NotConfirmed_KeepsItem()
        {
            SetupDialog(false);
            var cut = RenderEdit();

            await cut.InvokeAsync(() => InvokePrivate(cut, "RemoveItem", 0, 0));

            Assert.Equal(3, GetModel(cut).Sections[0].ChecklistItems.Count);
        }

        [Fact]
        public async Task RemoveSection_Confirmed_RemovesSection()
        {
            SetupDialog(true);
            var cut = RenderEdit();

            await cut.InvokeAsync(() => InvokePrivate(cut, "RemoveSection", 1));

            Assert.Single(GetModel(cut).Sections);
            Assert.Equal("Sec 1", GetModel(cut).Sections[0].SectionName);
        }

        [Fact]
        public async Task RemoveSection_NotConfirmed_KeepsSection()
        {
            SetupDialog(false);
            var cut = RenderEdit();

            await cut.InvokeAsync(() => InvokePrivate(cut, "RemoveSection", 0));

            Assert.Equal(2, GetModel(cut).Sections.Count);
        }

        [Fact]
        public void SimConnectVariableSelection_UsesDocumentedDataType()
        {
            var cut = RenderEdit();
            var item = GetModel(cut).Sections[0].ChecklistItems[0];
            var method = typeof(ChecklistEdit).GetMethod(
                "OnSimConnectVariableChanged",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;

            method.Invoke(cut.Instance, new object[] { item, "GEAR HANDLE POSITION" });

            Assert.Equal("GEAR HANDLE POSITION", item.SimConnect_VarID);
            Assert.Equal("INT32", item.SimConnect_DataType);
        }

        [Fact]
        public void AdvancedSettings_ShowSimConnectSelectors()
        {
            RenderComponent<MudPopoverProvider>();
            var cut = RenderEdit();

            cut.FindAll("button[title='Advanced settings']")[0].Click();

            cut.WaitForAssertion(() =>
            {
                Assert.Single(cut.FindComponents<MudAutocomplete<string>>());
                Assert.Single(cut.FindComponents<MudSelect<string>>());
            });
        }
    }
}
