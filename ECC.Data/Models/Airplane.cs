namespace ECC.Data.Models
{
    public class Airplane
    {
        public string AirplaneName { get; set; } = string.Empty;
        public string? SimConnectName { get; set; }
        public List<Checklist> Checklist { get; set; } = new List<Checklist>();
        public int AirplaneId { get; set; }
    }
}
