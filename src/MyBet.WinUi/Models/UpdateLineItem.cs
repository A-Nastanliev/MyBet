namespace MyBet.WinUi.Models
{
    public sealed record UpdateLineItem(string FileName, string Glyph, string Outcome, string? Detail)
    {
        public bool HasDetail => !string.IsNullOrEmpty(Detail);
    }
}