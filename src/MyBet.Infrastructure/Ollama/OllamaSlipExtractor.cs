using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using MyBet.Application.Abstractions;
using MyBet.Domain.Entities;
using MyBet.Infrastructure.Ollama.Dtos;
using MyBet.Infrastructure.Ollama.Mapping;

namespace MyBet.Infrastructure.Ollama
{
    public class OllamaSlipExtractor : ISlipExtractor
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
        {
            NumberHandling = JsonNumberHandling.AllowReadingFromString
        };

        private readonly HttpClient _http;
        private readonly IOptionsMonitor<OllamaOptions> _options;
        private readonly OllamaLifecycle _lifecycle;

        public OllamaSlipExtractor(HttpClient http, IOptionsMonitor<OllamaOptions> options, OllamaLifecycle lifecycle)
        {
            _http = http;
            _options = options;
            _lifecycle = lifecycle;
        }

        public async Task<ExtractedSlip?> ExtractAsync(byte[] imageBytes, CancellationToken ct = default)
        {
            await _lifecycle.EnsureStartedAsync(ct);

            var options = _options.CurrentValue;

            var request = new
            {
                model = options.Model,
                stream = false,
                keep_alive = options.KeepAlive,
                format = OllamaSlipSchema.Value,
                options = new { num_ctx = options.NumCtx, temperature = 0 },
                messages = new[]
                {
                    new
                    {
                        role = "user",
                        content = OllamaPrompt.Text,
                        images = new[] { Convert.ToBase64String(imageBytes) }
                    }
                }
            };

            using var response = await _http.PostAsJsonAsync("/api/chat", request, ct);
            response.EnsureSuccessStatusCode();

            var envelope = await response.Content.ReadFromJsonAsync<OllamaChatResponse>(JsonOptions, ct);
            if (envelope?.DoneReason == "length")
                throw new InvalidOperationException("Model output was cut off. Increase NumCtx.");

            var content = envelope?.Message?.Content;
            if (string.IsNullOrWhiteSpace(content)) return null;

            var dto = JsonSerializer.Deserialize<SlipDto>(content, JsonOptions);
            return dto is null ? null : SlipMapper.ToDomain(dto);
        }
    }
}