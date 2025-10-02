namespace Pechkin.Models
{
    public class EmailInfo
    {
        public string Uid {  get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string From { get; set; } = string.Empty;
        public DateTime Date { get; set; }
    }
}
