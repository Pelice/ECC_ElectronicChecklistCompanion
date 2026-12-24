using ECC.Data.Models;

namespace ECC.Tests.Data.Models
{
    public class AirplaneTests
    {
        [Fact]
        public void Airplane_DefaultValues_AreCorrect()
        {
            // Arrange & Act
            var airplane = new Airplane();

            // Assert
            Assert.Equal(0, airplane.AirplaneId);
            Assert.Equal(string.Empty, airplane.AirplaneName);
            Assert.Null(airplane.SimConnectName);
            Assert.NotNull(airplane.Checklist);
            Assert.Empty(airplane.Checklist);
        }

        [Fact]
        public void Airplane_SetProperties_Works()
        {
            // Arrange
            var airplane = new Airplane
            {
                AirplaneId = 1,
                AirplaneName = "Boeing 737",
                SimConnectName = "B737"
            };

            // Act & Assert
            Assert.Equal(1, airplane.AirplaneId);
            Assert.Equal("Boeing 737", airplane.AirplaneName);
            Assert.Equal("B737", airplane.SimConnectName);
        }
    }

    public class ChecklistTests
    {
        [Fact]
        public void Checklist_DefaultValues_AreCorrect()
        {
            // Arrange & Act
            var checklist = new Checklist();

            // Assert
            Assert.Equal(0, checklist.ChecklistId);
            Assert.Equal(string.Empty, checklist.ChecklistName);
            Assert.Equal(0, checklist.AirplaneId);
            Assert.NotNull(checklist.Sections);
            Assert.Empty(checklist.Sections);
        }

        [Fact]
        public void Checklist_SetProperties_Works()
        {
            // Arrange
            var checklist = new Checklist
            {
                ChecklistId = 1,
                ChecklistName = "Normal operation",
                AirplaneId = 1
            };

            // Act & Assert
            Assert.Equal(1, checklist.ChecklistId);
            Assert.Equal("Normal operation", checklist.ChecklistName);
            Assert.Equal(1, checklist.AirplaneId);
        }
    }

    public class ChecklistSectionTests
    {
        [Fact]
        public void ChecklistSection_DefaultValues_AreCorrect()
        {
            // Arrange & Act
            var section = new ChecklistSection();

            // Assert
            Assert.Equal(0, section.SectionId);
            Assert.Equal(0, section.ChecklistId);
            Assert.Null(section.SectionName);
            Assert.Equal(0, section.SectionOrder);
            Assert.NotNull(section.ChecklistItems);
            Assert.Empty(section.ChecklistItems);
        }
    }

    public class ChecklistItemTests
    {
        [Fact]
        public void ChecklistItem_DefaultValues_AreCorrect()
        {
            // Arrange & Act
            var item = new ChecklistItem();

            // Assert
            Assert.Equal(0, item.ChecklistItemId);
            Assert.Equal(0, item.SectionId);
            Assert.Equal(0, item.ItemOrder);
            Assert.Null(item.Description);
            Assert.Null(item.Value);
            Assert.False(item.Checked);
            Assert.Equal(string.Empty, item.TextColor);
            Assert.Equal(string.Empty, item.TextBackgroundColor);
            Assert.False(item.TextBold);
        }

        [Fact]
        public void ChecklistItem_ItemId_GeneratesCorrectly()
        {
            // Arrange
            var item = new ChecklistItem { Description = "Landing Gear" };

            // Act
            var itemId = item.itemId;

            // Assert
            Assert.Equal("landinggear", itemId);
        }

        [Fact]
        public void ChecklistItem_ItemId_NullDescription_ReturnsEmpty()
        {
            // Arrange
            var item = new ChecklistItem { Description = null };

            // Act
            var itemId = item.itemId;

            // Assert
            Assert.Equal(string.Empty, itemId);
        }

        [Fact]
        public void ChecklistItem_SetSimConnectProperties_Works()
        {
            // Arrange
            var item = new ChecklistItem
            {
                SimConnect_VarID = "GEAR HANDLE POSITION",
                SimConnect_ExpectedExactValue = "DOWN",
                SimConnect_ExpectedMinValue = "0",
                SimConnect_ExpectedMaxValue = "1"
            };

            // Act & Assert
            Assert.Equal("GEAR HANDLE POSITION", item.SimConnect_VarID);
            Assert.Equal("DOWN", item.SimConnect_ExpectedExactValue);
            Assert.Equal("0", item.SimConnect_ExpectedMinValue);
            Assert.Equal("1", item.SimConnect_ExpectedMaxValue);
        }

        [Fact]
        public void ChecklistItem_SetFsuipcProperties_Works()
        {
            // Arrange
            var item = new ChecklistItem
            {
                Fsuipc_VarID = "0x0BD0",
                Fsuipc_ExpectedExactValue = "16396"
            };

            // Act & Assert
            Assert.Equal("0x0BD0", item.Fsuipc_VarID);
            Assert.Equal("16396", item.Fsuipc_ExpectedExactValue);
        }
    }
}
