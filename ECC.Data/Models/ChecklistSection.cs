namespace ECC.Data.Models
{
    public class ChecklistSection
    {
        public int SectionId { get; set; }
        public int ChecklistId { get; set; }
        public string? SectionName { get; set; }
        public int SectionOrder { get; set; }
        public List<ChecklistItem> ChecklistItems { get; set; } = new List<ChecklistItem>();
    }
}
