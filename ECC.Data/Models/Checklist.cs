namespace ECC.Data.Models
{
    public class Checklist
    {
        public int ChecklistId { get; set; }
        public string ChecklistName { get; set; } = string.Empty;
        public int AirplaneId { get; set; }
        public List<ChecklistSection> Sections { get; set; } = new List<ChecklistSection>();
    }
}
