namespace MyBet.Application.Import
{
    public static class ImageExtensions
    {
        public static IReadOnlyList<string> Supported { get; } = [".png", ".jpg", ".jpeg", ".webp"];

        public static bool IsImage(string path) =>
            Supported.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);
    }
}