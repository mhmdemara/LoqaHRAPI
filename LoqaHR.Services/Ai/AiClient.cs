using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using LoqaHR.Services.Settings;

namespace LoqaHR.Services.Ai
{
    /// <summary>The company's AI settings (group "ai").</summary>
    public sealed class AiConfig
    {
        public bool Enabled { get; init; }
        public string Provider { get; init; } = "Anthropic";
        public string? ApiKey { get; init; }
        public string Model { get; init; } = "";
        public string? AzureEndpoint { get; init; }
        public string? AzureDeployment { get; init; }
        public string AzureApiVersion { get; init; } = "2024-10-21";
        public bool MaskContacts { get; init; } = true;
        public int MonthlyLimit { get; init; }

        public const string Anthropic = "Anthropic";
        public const string OpenAI = "OpenAI";
        public const string AzureOpenAI = "AzureOpenAI";

        /// <summary>Model used when the company leaves it empty.</summary>
        public static string DefaultModel(string provider) => provider switch
        {
            Anthropic => "claude-sonnet-5-5",
            OpenAI => "gpt-4.1",
            _ => "",
        };

        public string EffectiveModel => Provider == AzureOpenAI ? (AzureDeployment ?? "") : string.IsNullOrWhiteSpace(Model) ? DefaultModel(Provider) : Model.Trim();

        /// <summary>What is missing before the assistant can work (empty = ready).</summary>
        public List<string> Problems()
        {
            var list = new List<string>();
            if (!Enabled) list.Add("disabled");
            if (string.IsNullOrWhiteSpace(ApiKey)) list.Add("apiKey");
            if (Provider == AzureOpenAI)
            {
                if (string.IsNullOrWhiteSpace(AzureEndpoint)) list.Add("azureEndpoint");
                if (string.IsNullOrWhiteSpace(AzureDeployment)) list.Add("azureDeployment");
            }
            else if (string.IsNullOrWhiteSpace(EffectiveModel)) list.Add("model");
            return list;
        }

        public static AiConfig From(TenantSettingsSnapshot s) => new()
        {
            Enabled = s.Bool(TenantSettingsCatalog.Keys.AiEnabled),
            Provider = s.String(TenantSettingsCatalog.Keys.AiProvider),
            ApiKey = s.OptionalString(TenantSettingsCatalog.Keys.AiApiKey),
            Model = s.String(TenantSettingsCatalog.Keys.AiModel),
            AzureEndpoint = s.OptionalString(TenantSettingsCatalog.Keys.AiAzureEndpoint),
            AzureDeployment = s.OptionalString(TenantSettingsCatalog.Keys.AiAzureDeployment),
            AzureApiVersion = s.OptionalString(TenantSettingsCatalog.Keys.AiAzureApiVersion) ?? "2024-10-21",
            MaskContacts = s.Bool(TenantSettingsCatalog.Keys.AiMaskContacts),
            MonthlyLimit = s.Int(TenantSettingsCatalog.Keys.AiMonthlyLimit),
        };
    }

    public sealed record AiRequest(string System, string User, int MaxTokens = 2500);

    public sealed record AiReply(string Text, int InputTokens, int OutputTokens, int DurationMs);

    /// <summary>A failed call, with a code the screens translate (invalidKey, rateLimited, providerError, timeout, badResponse).</summary>
    public class AiException : Exception
    {
        public string Code { get; }

        public AiException(string code, string message) : base(message) => Code = code;
    }

    public interface IAiClient
    {
        Task<AiReply> CompleteAsync(AiConfig config, AiRequest request, CancellationToken ct = default);
    }

    /// <summary>
    /// Calls Anthropic (Messages API), OpenAI (Chat Completions) or Azure OpenAI with the company's key.
    /// The reply is asked as one JSON object; nothing is cached or logged here except token counts.
    /// </summary>
    public class AiClient : IAiClient
    {
        private readonly HttpClient _http;

        public AiClient(HttpClient http)
        {
            _http = http;
            _http.Timeout = TimeSpan.FromSeconds(120);
        }

        public async Task<AiReply> CompleteAsync(AiConfig c, AiRequest r, CancellationToken ct = default)
        {
            var problems = c.Problems().Where(p => p != "disabled").ToList();
            if (problems.Count > 0) throw new AiException("notConfigured", "AI settings are incomplete: " + string.Join(", ", problems));
            using var msg = Build(c, r);
            var sw = Stopwatch.StartNew();
            HttpResponseMessage res;
            try
            {
                res = await _http.SendAsync(msg, ct);
            }
            catch (TaskCanceledException) when (!ct.IsCancellationRequested)
            {
                throw new AiException("timeout", "The AI provider did not answer in time");
            }
            catch (HttpRequestException e)
            {
                throw new AiException("providerError", "Cannot reach the AI provider: " + e.Message);
            }
            using (res)
            {
                var body = await res.Content.ReadAsStringAsync(ct);
                sw.Stop();
                if (!res.IsSuccessStatusCode)
                {
                    var detail = ErrorMessage(body);
                    var code = res.StatusCode switch
                    {
                        HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => "invalidKey",
                        HttpStatusCode.TooManyRequests => "rateLimited",
                        HttpStatusCode.NotFound => "modelNotFound",
                        _ => "providerError",
                    };
                    throw new AiException(code, $"AI provider error {(int)res.StatusCode}: {detail}");
                }
                return Parse(c.Provider, body, (int)sw.ElapsedMilliseconds);
            }
        }

        private static HttpRequestMessage Build(AiConfig c, AiRequest r)
        {
            switch (c.Provider)
            {
                case AiConfig.Anthropic:
                {
                    var body = new JsonObject
                    {
                        ["model"] = c.EffectiveModel,
                        ["max_tokens"] = r.MaxTokens,
                        ["system"] = r.System,
                        ["messages"] = new JsonArray { new JsonObject { ["role"] = "user", ["content"] = r.User } },
                    };
                    var m = new HttpRequestMessage(HttpMethod.Post, "https://api.anthropic.com/v1/messages")
                    {
                        Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json"),
                    };
                    m.Headers.Add("x-api-key", c.ApiKey);
                    m.Headers.Add("anthropic-version", "2023-06-01");
                    return m;
                }
                default:
                {
                    var body = new JsonObject
                    {
                        ["messages"] = new JsonArray
                        {
                            new JsonObject { ["role"] = "system", ["content"] = r.System },
                            new JsonObject { ["role"] = "user", ["content"] = r.User },
                        },
                        ["max_completion_tokens"] = r.MaxTokens,
                        ["response_format"] = new JsonObject { ["type"] = "json_object" },
                    };
                    HttpRequestMessage m;
                    if (c.Provider == AiConfig.AzureOpenAI)
                    {
                        var endpoint = c.AzureEndpoint!.TrimEnd('/');
                        var url = $"{endpoint}/openai/deployments/{Uri.EscapeDataString(c.AzureDeployment!)}/chat/completions?api-version={Uri.EscapeDataString(c.AzureApiVersion)}";
                        m = new HttpRequestMessage(HttpMethod.Post, url);
                        m.Headers.Add("api-key", c.ApiKey);
                    }
                    else
                    {
                        body["model"] = c.EffectiveModel;
                        m = new HttpRequestMessage(HttpMethod.Post, "https://api.openai.com/v1/chat/completions");
                        m.Headers.Authorization = new AuthenticationHeaderValue("Bearer", c.ApiKey);
                    }
                    m.Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");
                    return m;
                }
            }
        }

        private static AiReply Parse(string provider, string body, int ms)
        {
            try
            {
                var root = JsonNode.Parse(body)!;
                if (provider == AiConfig.Anthropic)
                {
                    var text = string.Concat((root["content"] as JsonArray ?? new JsonArray())
                        .Where(b => b?["type"]?.GetValue<string>() == "text")
                        .Select(b => b!["text"]!.GetValue<string>()));
                    return new AiReply(text, root["usage"]?["input_tokens"]?.GetValue<int>() ?? 0, root["usage"]?["output_tokens"]?.GetValue<int>() ?? 0, ms);
                }
                var content = root["choices"]?[0]?["message"]?["content"]?.GetValue<string>() ?? "";
                return new AiReply(content, root["usage"]?["prompt_tokens"]?.GetValue<int>() ?? 0, root["usage"]?["completion_tokens"]?.GetValue<int>() ?? 0, ms);
            }
            catch (Exception e) when (e is JsonException or InvalidOperationException or NullReferenceException)
            {
                throw new AiException("badResponse", "Unexpected answer from the AI provider");
            }
        }

        private static string ErrorMessage(string body)
        {
            try
            {
                var n = JsonNode.Parse(body);
                var m = n?["error"]?["message"]?.GetValue<string>() ?? n?["message"]?.GetValue<string>();
                if (!string.IsNullOrWhiteSpace(m)) return m.Length > 300 ? m[..300] : m;
            }
            catch (JsonException)
            {
                // not JSON
            }
            return body.Length > 200 ? body[..200] : body;
        }

        /// <summary>The JSON object in a reply (models sometimes wrap it in text or a code fence).</summary>
        public static JsonObject ParseJson(string text)
        {
            var start = text.IndexOf('{');
            var end = text.LastIndexOf('}');
            if (start < 0 || end <= start) throw new AiException("badResponse", "The AI answer was not JSON");
            try
            {
                return JsonNode.Parse(text[start..(end + 1)]) as JsonObject ?? throw new AiException("badResponse", "The AI answer was not a JSON object");
            }
            catch (JsonException)
            {
                throw new AiException("badResponse", "The AI answer was not valid JSON");
            }
        }
    }
}
