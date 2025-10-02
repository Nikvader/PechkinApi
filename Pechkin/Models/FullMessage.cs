namespace Pechkin.Models
{
    public class FullMessage : EmailInfo
    {
        public string TextBody { get; set; } = string.Empty;
        public string HtmlBody { get; set; } = string.Empty;
        public string To { get; set; } = string.Empty;
    }
}
