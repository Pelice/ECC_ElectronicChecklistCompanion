using ECC.Core;
using ECC.Data;
using ECC.Data.Models;
using ECC.Web.Services;
using Moq;

namespace ECC.Tests.Web.Admin
{
    public class SimConnectAutoMatcherTests
    {
        [Theory]
        [InlineData("airspeed-true", "AIRSPEED TRUE")]
        [InlineData("Check landing gear down", "GEAR HANDLE POSITION")]
        [InlineData("Parking brake", "BRAKE PARKING INDICATOR")]
        [InlineData("Beacon", "LIGHT BEACON ON")]
        [InlineData("Flaps", "FLAPS HANDLE INDEX")]
        [InlineData("Battery master", "ELECTRICAL MASTER BATTERY")]
        [InlineData("Fuel pumps", "GENERAL ENG FUEL PUMP SWITCH")]
        [InlineData("Pitot heat", "PITOT HEAT")]
        public void ApplyAutomaticMatches_MatchesItemNames(string description, string expectedVariable)
        {
            var matcher = CreateMatcher(
                "AIRSPEED TRUE",
                "GEAR HANDLE POSITION",
                "BRAKE PARKING INDICATOR",
                "LIGHT BEACON ON",
                "FLAPS HANDLE INDEX",
                "ELECTRICAL MASTER BATTERY",
                "GENERAL ENG FUEL PUMP SWITCH",
                "PITOT HEAT");
            var item = new ChecklistItem
            {
                Description = description,
                SimConnect_DataType = string.Empty
            };

            matcher.ApplyAutomaticMatches(CreateChecklist(item));

            Assert.Equal(expectedVariable, item.SimConnect_VarID);
            Assert.Equal("FLOAT64", item.SimConnect_DataType);
        }

        [Fact]
        public void ApplyAutomaticMatches_PreservesManualVariableAndDataType()
        {
            var matcher = CreateMatcher("AIRSPEED TRUE");
            var item = new ChecklistItem
            {
                Description = "Airspeed",
                SimConnect_VarID = "MANUAL VARIABLE",
                SimConnect_DataType = "STRING32"
            };

            matcher.ApplyAutomaticMatches(CreateChecklist(item));

            Assert.Equal("MANUAL VARIABLE", item.SimConnect_VarID);
            Assert.Equal("STRING32", item.SimConnect_DataType);
        }

        [Fact]
        public void ApplyAutomaticMatches_LeavesAmbiguousMatchEmpty()
        {
            var matcher = CreateMatcher("ENG FUEL PRESSURE", "GENERAL ENG FUEL PRESSURE");
            var item = new ChecklistItem { Description = "Fuel pressure" };

            matcher.ApplyAutomaticMatches(CreateChecklist(item));

            Assert.True(string.IsNullOrWhiteSpace(item.SimConnect_VarID));
        }

        [Fact]
        public void ApplyAutomaticMatches_UsesDocumentedDataType()
        {
            var catalog = new Mock<ISimConnectCatalog>();
            catalog.SetupGet(c => c.Variables).Returns(new List<string> { "LIGHT BEACON ON" });
            catalog.SetupGet(c => c.DataTypes).Returns(new List<string> { "FLOAT64", "INT32" });
            catalog.Setup(c => c.GetDataType("LIGHT BEACON ON")).Returns("INT32");
            var matcher = new SimConnectAutoMatcher(catalog.Object);
            var item = new ChecklistItem
            {
                Description = "Beacon",
                SimConnect_DataType = "FLOAT64"
            };

            matcher.ApplyAutomaticMatches(CreateChecklist(item));

            Assert.Equal("LIGHT BEACON ON", item.SimConnect_VarID);
            Assert.Equal("INT32", item.SimConnect_DataType);
        }

        [Fact]
        public async Task SaveChecklist_AppliesMatcherBeforeStorage()
        {
            var storage = new Mock<IAdminStorageManager>();
            Checklist? storedChecklist = null;
            storage.Setup(s => s.SaveChecklistAsync(It.IsAny<Checklist>()))
                .Callback<Checklist>(checklist => storedChecklist = checklist)
                .ReturnsAsync((Checklist checklist) => checklist);
            var manager = new ChecklistAdminManager(
                storage.Object,
                CreateMatcher("BRAKE PARKING INDICATOR"));
            var checklist = CreateChecklist(new ChecklistItem { Description = "Parking brake" });
            checklist.ChecklistName = "Test";

            await manager.SaveChecklistAsync(checklist);

            Assert.NotNull(storedChecklist);
            Assert.Equal(
                "BRAKE PARKING INDICATOR",
                storedChecklist.Sections[0].ChecklistItems[0].SimConnect_VarID);
        }

        private static SimConnectAutoMatcher CreateMatcher(params string[] variables)
        {
            var catalog = new Mock<ISimConnectCatalog>();
            catalog.SetupGet(c => c.Variables).Returns(variables);
            catalog.SetupGet(c => c.DataTypes).Returns(new List<string> { "FLOAT64" });
            return new SimConnectAutoMatcher(catalog.Object);
        }

        private static Checklist CreateChecklist(params ChecklistItem[] items)
        {
            return new Checklist
            {
                Sections = new List<ChecklistSection>
                {
                    new ChecklistSection
                    {
                        SectionName = "Section",
                        ChecklistItems = items.ToList()
                    }
                }
            };
        }
    }
}
