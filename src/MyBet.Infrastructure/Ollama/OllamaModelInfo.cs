namespace MyBet.Infrastructure.Ollama
{
    public class OllamaModelInfo
    {
        public string Name { get; set; } = "";
        public long Size { get; set; }

        public string Display => $"{Name}  ({Size / 1_000_000_000.0:0.0} GB)";

        public bool Matches(string wanted) =>
          Name == wanted || Name == (wanted.Contains(':') ? wanted : wanted + ":latest");
    }
}