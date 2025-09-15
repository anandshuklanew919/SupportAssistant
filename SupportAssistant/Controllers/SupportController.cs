using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace SupportAssistant.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SupportController : ControllerBase
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _config;

        public SupportController(IHttpClientFactory httpClientFactory, IConfiguration config)
        {
            _httpClientFactory = httpClientFactory;
            _config = config;
        }

        [HttpPost("respond")]
        public async Task<IActionResult> Respond([FromBody] CustomerMessage input)
        {
            var endpoint = _config["AzureOpenAI:Endpoint"];
            var apiKey = _config["AzureOpenAI:ApiKey"];
            var model = _config["AzureOpenAI:Deployment"]; // e.g. gpt-5-mini

            var systemPrompt = @"
You are ACME Corp's support assistant.
Return ONLY valid JSON:
{
  ""reply"": """",
  ""intent"": ""billing|technical|shipping|general"",
  ""sentiment"": ""positive|neutral|negative"",
  ""escalate"": true|false,
  ""ticket"": { ""summary"": """", ""priority"": ""low|medium|high"" }
}
Be concise (max 2 sentences in reply).
";

            var body = new
            {
                model = model,
                input = new object[]
                {
                    new {
                        role = "system",
                        content = new[] { new { type = "input_text", text = systemPrompt } }
                    },
                    new {
                        role = "user",
                        content = new[] { new { type = "input_text", text = $"Customer: \"{input.Message}\"" } }
                    }
                },
                max_output_tokens = 500
            };

            var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Add("api-key", apiKey);

            var json = JsonSerializer.Serialize(body);
            var response = await client.PostAsync(
                $"{endpoint}/openai/v1/responses",
                new StringContent(json, Encoding.UTF8, "application/json")
            );

            var respJson = await response.Content.ReadAsStringAsync();
            return Ok(respJson); // for PoC, return raw JSON
        }
    }

    public class CustomerMessage
    {
        public string Message { get; set; } = string.Empty;
        public string Tone { get; set; } = "friendly";
    }
}
