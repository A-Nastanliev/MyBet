using MyBet.Infrastructure.Ollama;

namespace MyBet.Tests.Infrastructure
{
    public class OllamaModelInfoTests
    {
        [Theory]
        [InlineData("qwen2.5vl:7b", "qwen2.5vl:7b", true)]
        [InlineData("llava:latest", "llava", true)]
        [InlineData("llava:latest", "llava:latest", true)]
        [InlineData("qwen2.5vl:3b", "qwen2.5vl:7b", false)]
        [InlineData("llava:13b", "llava", false)]
        public void Matches_the_way_ollama_names_models(string installed, string wanted, bool expected) =>
            Assert.Equal(expected, new OllamaModelInfo { Name = installed }.Matches(wanted));
    }
}