namespace ECC.Core
{
    public class SimConnectReading
    {
        public int ChecklistItemId { get; set; }
        public string Description { get; set; } = string.Empty;
        public string VariableName { get; set; } = string.Empty;
        public string DataType { get; set; } = "FLOAT64";
        public string? ExpectedValue { get; set; }
        public string? Value { get; set; }
        public string? Error { get; set; }
    }
}
