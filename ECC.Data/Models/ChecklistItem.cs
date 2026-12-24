namespace ECC.Data.Models
{
    public class ChecklistItem
    {
        public int ChecklistItemId { get; set; }
        public int SectionId { get; set; }
        public int ItemOrder { get; set; }
        public string? Description { get; set; }
        public string? Value { get; set; }
        public string? Notes { get; set; }
        public bool Checked { get; set; } = false;
        public string TextColor { get; set; } = string.Empty;
        public string TextBackgroundColor { get; set; } = string.Empty;
        public string? Image { get; set; }
        public bool TextBold { get; set; }
        public string itemId => $"{Description?.Replace(" ", "").ToLower()}";
        public string? SimConnect_VarID { get; set; }
        public string? SimConnect_Unit { get; set; }
        public string? SimConnect_DataType { get; set; } = "FLOAT64";
        public string? SimConnect_ExpectedExactValue { get; set; }
        public string? SimConnect_ExpectedMinValue { get; set; }
        public string? SimConnect_ExpectedMaxValue { get; set; }
        public string? Fsuipc_VarID { get; set; }
        public string? Fsuipc_ExpectedExactValue { get; set; }
        public string? Fsuipc_ExpectedMinValue { get; set; }
        public string? Fsuipc_ExpectedMaxValue { get; set; }
    }
}
