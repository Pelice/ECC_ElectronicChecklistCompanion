using System.Text;
using ClosedXML.Excel;
using ECC.Core;
using ECC.Data.Models;
using Moq;

namespace ECC.Tests.Core
{
    public class ChecklistImportManagerTests
    {
        private readonly Mock<IChecklistAdminManager> _admin;
        private readonly ChecklistImportManager _manager;

        public ChecklistImportManagerTests()
        {
            _admin = new Mock<IChecklistAdminManager>();
            _admin.Setup(a => a.SaveChecklistAsync(It.IsAny<Checklist>()))
                .ReturnsAsync((Checklist checklist) =>
                {
                    checklist.ChecklistId = 42;
                    return checklist;
                });
            _manager = new ChecklistImportManager(_admin.Object);
        }

        [Fact]
        public async Task ImportCsv_CreatesOrderedChecklist()
        {
            const string csv = "ChecklistName,SectionName,Description,Value,Notes,TextBold,SimConnect_VarID\r\n" +
                               "Before start,Before start,Parking brake,SET,\"Set, parking brake\",true,PARK_BRAKE\r\n" +
                               "Before start,Before start,Beacon,ON,,false,\r\n" +
                               "Before start,After start,Flaps,UP,,0,\r\n";

            var result = await Import(csv, "checklist.csv");

            Assert.Equal(42, result.ChecklistId);
            Assert.Equal("Before start", result.ChecklistName);
            Assert.Equal(7, result.AirplaneId);
            Assert.Equal(2, result.Sections.Count);
            Assert.Equal(1, result.Sections[0].SectionOrder);
            Assert.Equal(2, result.Sections[1].SectionOrder);
            Assert.Equal(2, result.Sections[0].ChecklistItems.Count);
            Assert.Equal("Set, parking brake", result.Sections[0].ChecklistItems[0].Notes);
            Assert.True(result.Sections[0].ChecklistItems[0].TextBold);
            Assert.Equal("PARK_BRAKE", result.Sections[0].ChecklistItems[0].SimConnect_VarID);
            Assert.False(result.Sections[0].ChecklistItems[1].TextBold);
            Assert.Equal(1, result.Sections[1].ChecklistItems[0].ItemOrder);
            Assert.Equal(string.Empty, result.Sections[0].ChecklistItems[0].Image);
            _admin.Verify(a => a.SaveChecklistAsync(It.IsAny<Checklist>()), Times.Once);
        }

        [Fact]
        public async Task ImportExcel_ReadsWorksheet()
        {
            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("Checklist");
            worksheet.Cell(1, 1).Value = "ChecklistName";
            worksheet.Cell(1, 2).Value = "SectionName";
            worksheet.Cell(1, 3).Value = "Description";
            worksheet.Cell(1, 4).Value = "TextBold";
            worksheet.Cell(2, 1).Value = "Excel checklist";
            worksheet.Cell(2, 2).Value = "Engine";
            worksheet.Cell(2, 3).Value = "Starter";
            worksheet.Cell(2, 4).Value = true;

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            stream.Position = 0;

            var result = await _manager.ImportChecklistAsync(stream, "checklist.xlsx", 7);

            Assert.Equal("Excel checklist", result.ChecklistName);
            var item = Assert.Single(result.Sections).ChecklistItems.Single();
            Assert.Equal("Starter", item.Description);
            Assert.True(item.TextBold);
        }

        [Fact]
        public async Task ImportCsv_MissingRequiredColumn_DoesNotSave()
        {
            const string csv = "ChecklistName,SectionName\r\nBefore start,Before start\r\n";

            var exception = await Assert.ThrowsAsync<InvalidDataException>(
                () => Import(csv, "checklist.csv"));

            Assert.Contains("Description", exception.Message);
            _admin.Verify(a => a.SaveChecklistAsync(It.IsAny<Checklist>()), Times.Never);
        }

        [Fact]
        public async Task ImportCsv_MultipleChecklists_DoesNotSave()
        {
            const string csv = "ChecklistName,SectionName,Description\r\n" +
                               "First,Section,Item one\r\n" +
                               "Second,Section,Item two\r\n";

            var exception = await Assert.ThrowsAsync<InvalidDataException>(
                () => Import(csv, "checklist.csv"));

            Assert.Contains("same checklist", exception.Message);
            _admin.Verify(a => a.SaveChecklistAsync(It.IsAny<Checklist>()), Times.Never);
        }

        [Fact]
        public async Task ImportCsv_InvalidBoolean_DoesNotSave()
        {
            const string csv = "ChecklistName,SectionName,Description,TextBold\r\n" +
                               "Checklist,Section,Item,perhaps\r\n";

            var exception = await Assert.ThrowsAsync<InvalidDataException>(
                () => Import(csv, "checklist.csv"));

            Assert.Contains("TextBold", exception.Message);
            _admin.Verify(a => a.SaveChecklistAsync(It.IsAny<Checklist>()), Times.Never);
        }

        [Theory]
        [InlineData("csv", "checklist.csv")]
        [InlineData("xlsx", "checklist.xlsx")]
        public async Task Templates_CanBeImported(string format, string fileName)
        {
            using var stream = new MemoryStream(_manager.CreateTemplate(format));

            var result = await _manager.ImportChecklistAsync(stream, fileName, 7);

            Assert.Equal("Before start", result.ChecklistName);
            Assert.Equal(2, result.Sections.Count);
            Assert.Equal(3, result.Sections.Sum(s => s.ChecklistItems.Count));
        }

        [Fact]
        public void CreateTemplate_Excel_ContainsHeadersAndExampleRows()
        {
            using var workbook = new XLWorkbook(new MemoryStream(_manager.CreateTemplate("xlsx")));
            var worksheet = workbook.Worksheets.Single();

            Assert.Equal("ChecklistName", worksheet.Cell(1, 1).GetString());
            Assert.Equal("Description", worksheet.Cell(1, 3).GetString());
            Assert.Equal("Parking brake", worksheet.Cell(2, 3).GetString());
            Assert.Equal("Flaps", worksheet.Cell(4, 3).GetString());
        }

        private async Task<Checklist> Import(string csv, string fileName)
        {
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(csv));
            return await _manager.ImportChecklistAsync(stream, fileName, 7);
        }
    }
}
