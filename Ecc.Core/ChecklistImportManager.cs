using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using CsvHelper;
using CsvHelper.Configuration;
using ECC.Data.Models;

namespace ECC.Core
{
    public class ChecklistImportManager : IChecklistImportManager
    {
        private static readonly string[] RequiredHeaders = { "ChecklistName", "SectionName", "Description" };

        private static readonly string[] TemplateHeaders =
        {
            "ChecklistName",
            "SectionName",
            "Description",
            "Value",
            "Notes",
            "TextColor",
            "TextBackgroundColor",
            "TextBold",
            "Image",
            "SimConnect_VarID",
            "SimConnect_ExpectedExactValue",
            "SimConnect_ExpectedMinValue",
            "SimConnect_ExpectedMaxValue",
            "Fsuipc_VarID",
            "Fsuipc_ExpectedExactValue",
            "Fsuipc_ExpectedMinValue",
            "Fsuipc_ExpectedMaxValue",
            "SimConnect_Unit",
            "SimConnect_DataType"
        };

        private static readonly string[][] TemplateRows =
        {
            new[]
            {
                "Before start", "Before start", "Parking brake", "SET", "Set the parking brake",
                "", "", "false", "", "", "", "", "", "", "", "", ""
            },
            new[]
            {
                "Before start", "Before start", "Beacon", "ON", "",
                "", "", "false", "", "", "", "", "", "", "", "", ""
            },
            new[]
            {
                "Before start", "After start", "Flaps", "UP", "Retract flaps after takeoff",
                "", "", "false", "", "", "", "", "", "", "", "", ""
            }
        };

        private readonly IChecklistAdminManager _admin;

        public ChecklistImportManager(IChecklistAdminManager admin)
        {
            _admin = admin;
        }

        public async Task<Checklist> ImportChecklistAsync(Stream content, string fileName, int airplaneId)
        {
            ArgumentNullException.ThrowIfNull(content);

            if (string.IsNullOrWhiteSpace(fileName))
                throw new ArgumentException("A file name is required.", nameof(fileName));

            if (airplaneId <= 0)
                throw new ArgumentOutOfRangeException(nameof(airplaneId), "A valid airplane is required.");

            // Blazor upload streams support asynchronous reads only, while the parsers read synchronously.
            using var bufferedContent = new MemoryStream();
            await content.CopyToAsync(bufferedContent);
            bufferedContent.Position = 0;
            content = bufferedContent;

            List<ChecklistImportRow> rows;
            var extension = Path.GetExtension(fileName);

            if (extension.Equals(".csv", StringComparison.OrdinalIgnoreCase))
            {
                rows = ReadCsv(content);
            }
            else if (extension.Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
            {
                rows = ReadExcel(content);
            }
            else
            {
                throw new ArgumentException("Unsupported file format. Upload a CSV or Excel (.xlsx) file.", nameof(fileName));
            }

            var checklist = BuildChecklist(rows, airplaneId);
            return await _admin.SaveChecklistAsync(checklist);
        }

        public byte[] CreateTemplate(string format)
        {
            if (format.Equals("csv", StringComparison.OrdinalIgnoreCase))
                return CreateCsvTemplate();

            if (format.Equals("xlsx", StringComparison.OrdinalIgnoreCase))
                return CreateExcelTemplate();

            throw new ArgumentException("Unsupported template format. Use csv or xlsx.", nameof(format));
        }

        private static List<ChecklistImportRow> ReadCsv(Stream content)
        {
            try
            {
                using var reader = new StreamReader(content, Encoding.UTF8, true, 1024, leaveOpen: true);
                using var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
                {
                    IgnoreBlankLines = true
                });

                if (!csv.Read())
                    throw new InvalidDataException("The CSV file is empty.");

                csv.ReadHeader();
                var headers = csv.HeaderRecord ?? Array.Empty<string>();
                var headerMap = ValidateHeaders(headers);
                var rows = new List<ChecklistImportRow>();

                while (csv.Read())
                {
                    var values = new List<string>(headers.Length);
                    for (var i = 0; i < headers.Length; i++)
                        values.Add(csv.GetField(i) ?? string.Empty);

                    rows.Add(CreateRow(values, headerMap, csv.Context.Parser?.Row ?? rows.Count + 2));
                }

                return rows;
            }
            catch (CsvHelperException ex)
            {
                throw new InvalidDataException($"The CSV file could not be read: {ex.Message}", ex);
            }
        }

        private static List<ChecklistImportRow> ReadExcel(Stream content)
        {
            try
            {
                using var workbook = new XLWorkbook(content);
                var worksheet = workbook.Worksheets.FirstOrDefault()
                    ?? throw new InvalidDataException("The Excel workbook does not contain a worksheet.");
                var usedRange = worksheet.RangeUsed()
                    ?? throw new InvalidDataException("The Excel worksheet is empty.");

                var firstRow = usedRange.FirstRow().RowNumber();
                var lastRow = usedRange.LastRow().RowNumber();
                var firstColumn = usedRange.FirstColumn().ColumnNumber();
                var lastColumn = usedRange.LastColumn().ColumnNumber();
                var headers = new List<string>();

                for (var column = firstColumn; column <= lastColumn; column++)
                    headers.Add(worksheet.Cell(firstRow, column).GetString().Trim());

                var headerMap = ValidateHeaders(headers);
                var rows = new List<ChecklistImportRow>();

                for (var row = firstRow + 1; row <= lastRow; row++)
                {
                    var values = new List<string>();
                    for (var column = firstColumn; column <= lastColumn; column++)
                        values.Add(worksheet.Cell(row, column).GetString().Trim());

                    if (values.All(string.IsNullOrWhiteSpace))
                        continue;

                    rows.Add(CreateRow(values, headerMap, row));
                }

                return rows;
            }
            catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or IOException or FormatException or System.Xml.XmlException)
            {
                throw new InvalidDataException("The Excel file could not be read. Download a template and check its format.", ex);
            }
        }

        private static Dictionary<string, int> ValidateHeaders(IReadOnlyList<string> headers)
        {
            var headerMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            for (var i = 0; i < headers.Count; i++)
            {
                var header = headers[i].Trim();
                if (header.Length == 0)
                    continue;

                if (!headerMap.TryAdd(header, i))
                    throw new InvalidDataException($"The column '{header}' is duplicated.");
            }

            foreach (var requiredHeader in RequiredHeaders)
            {
                if (!headerMap.ContainsKey(requiredHeader))
                    throw new InvalidDataException($"Missing required column '{requiredHeader}'.");
            }

            return headerMap;
        }

        private static ChecklistImportRow CreateRow(
            IReadOnlyList<string> values,
            IReadOnlyDictionary<string, int> headerMap,
            int rowNumber)
        {
            var rowValues = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (var header in headerMap.Keys)
            {
                var index = headerMap[header];
                rowValues[header] = index < values.Count ? values[index].Trim() : string.Empty;
            }

            return new ChecklistImportRow(rowNumber, rowValues);
        }

        private static Checklist BuildChecklist(IReadOnlyList<ChecklistImportRow> rows, int airplaneId)
        {
            if (rows.Count == 0)
                throw new InvalidDataException("The file does not contain any checklist items.");

            string? checklistName = null;
            var sections = new List<ChecklistSection>();
            var sectionsByName = new Dictionary<string, ChecklistSection>(StringComparer.OrdinalIgnoreCase);

            foreach (var row in rows)
            {
                var currentChecklistName = row.Get("ChecklistName");
                var sectionName = row.Get("SectionName");
                var description = row.Get("Description");

                if (string.IsNullOrWhiteSpace(currentChecklistName))
                    throw RowError(row.RowNumber, "ChecklistName is required.");

                if (string.IsNullOrWhiteSpace(sectionName))
                    throw RowError(row.RowNumber, "SectionName is required.");

                if (string.IsNullOrWhiteSpace(description))
                    throw RowError(row.RowNumber, "Description is required.");

                if (checklistName == null)
                {
                    checklistName = currentChecklistName;
                }
                else if (!checklistName.Equals(currentChecklistName, StringComparison.OrdinalIgnoreCase))
                {
                    throw RowError(row.RowNumber, "All rows must belong to the same checklist.");
                }

                if (!sectionsByName.TryGetValue(sectionName, out var section))
                {
                    section = new ChecklistSection
                    {
                        SectionName = sectionName,
                        SectionOrder = sections.Count + 1,
                        ChecklistItems = new List<ChecklistItem>()
                    };
                    sections.Add(section);
                    sectionsByName.Add(sectionName, section);
                }

                section.ChecklistItems.Add(new ChecklistItem
                {
                    Description = description,
                    Value = row.Get("Value"),
                    Notes = row.Get("Notes"),
                    Checked = false,
                    TextColor = row.Get("TextColor"),
                    TextBackgroundColor = row.Get("TextBackgroundColor"),
                    TextBold = ParseBoolean(row.Get("TextBold"), row.RowNumber),
                    Image = row.Get("Image"),
                    SimConnect_VarID = row.Get("SimConnect_VarID"),
                    SimConnect_Unit = row.Get("SimConnect_Unit"),
                    SimConnect_DataType = string.IsNullOrWhiteSpace(row.Get("SimConnect_DataType")) ? "FLOAT64" : row.Get("SimConnect_DataType"),
                    SimConnect_ExpectedExactValue = row.Get("SimConnect_ExpectedExactValue"),
                    SimConnect_ExpectedMinValue = row.Get("SimConnect_ExpectedMinValue"),
                    SimConnect_ExpectedMaxValue = row.Get("SimConnect_ExpectedMaxValue"),
                    Fsuipc_VarID = row.Get("Fsuipc_VarID"),
                    Fsuipc_ExpectedExactValue = row.Get("Fsuipc_ExpectedExactValue"),
                    Fsuipc_ExpectedMinValue = row.Get("Fsuipc_ExpectedMinValue"),
                    Fsuipc_ExpectedMaxValue = row.Get("Fsuipc_ExpectedMaxValue"),
                    ItemOrder = section.ChecklistItems.Count + 1
                });
            }

            return new Checklist
            {
                ChecklistName = checklistName!,
                AirplaneId = airplaneId,
                Sections = sections
            };
        }

        private static bool ParseBoolean(string value, int rowNumber)
        {
            if (string.IsNullOrWhiteSpace(value))
                return false;

            if (bool.TryParse(value, out var result))
                return result;

            if (value == "1" || value.Equals("yes", StringComparison.OrdinalIgnoreCase))
                return true;

            if (value == "0" || value.Equals("no", StringComparison.OrdinalIgnoreCase))
                return false;

            throw RowError(rowNumber, "TextBold must be true or false.");
        }

        private static InvalidDataException RowError(int rowNumber, string message)
        {
            return new InvalidDataException($"Row {rowNumber}: {message}");
        }

        private static byte[] CreateCsvTemplate()
        {
            using var stream = new MemoryStream();
            using (var writer = new StreamWriter(stream, new UTF8Encoding(true), 1024, leaveOpen: true))
            using (var csv = new CsvWriter(writer, CultureInfo.InvariantCulture))
            {
                WriteRecord(csv, TemplateHeaders);
                foreach (var row in TemplateRows)
                    WriteRecord(csv, row);
            }

            return stream.ToArray();
        }

        private static string GetTemplateValue(IReadOnlyList<string> row, int index)
        {
            if (index < row.Count && !string.IsNullOrWhiteSpace(row[index]))
                return row[index];

            return TemplateHeaders[index] == "SimConnect_DataType" ? "FLOAT64" : string.Empty;
        }

        private static void WriteRecord(CsvWriter csv, IReadOnlyList<string> values)
        {
            for (var i = 0; i < TemplateHeaders.Length; i++)
                csv.WriteField(GetTemplateValue(values, i));

            csv.NextRecord();
        }

        private static byte[] CreateExcelTemplate()
        {
            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("Checklist");

            for (var i = 0; i < TemplateHeaders.Length; i++)
                worksheet.Cell(1, i + 1).Value = TemplateHeaders[i];

            for (var row = 0; row < TemplateRows.Length; row++)
            {
                for (var column = 0; column < TemplateHeaders.Length; column++)
                    worksheet.Cell(row + 2, column + 1).Value = GetTemplateValue(TemplateRows[row], column);
            }

            var headerRange = worksheet.Range(1, 1, 1, TemplateHeaders.Length);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;
            worksheet.SheetView.FreezeRows(1);
            worksheet.Columns(1, TemplateHeaders.Length).AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        private sealed class ChecklistImportRow
        {
            private readonly IReadOnlyDictionary<string, string> _values;

            public ChecklistImportRow(int rowNumber, IReadOnlyDictionary<string, string> values)
            {
                RowNumber = rowNumber;
                _values = values;
            }

            public int RowNumber { get; }

            public string Get(string name)
            {
                return _values.TryGetValue(name, out var value) ? value : string.Empty;
            }
        }
    }
}
