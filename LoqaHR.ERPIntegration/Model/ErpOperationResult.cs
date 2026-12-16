using System.Text.Json;

namespace LoqaHR.ERPIntegration.Model
{
    /// <summary>
    /// Result of a D365 self-service operation, read from the raw answer.
    /// The D365 operations return a JSON array with one MZYServiceResponse
    /// (IsPassed / Message / Data / Errors / Warning). The generic ERPClient reports such an array as
    /// "Invalid ERP JSON response" even when it succeeded, so the raw JSON is read here instead.
    /// </summary>
    public class ErpOperationResult
    {
        public bool IsSuccess { get; set; }

        /// <summary>True when the failure is the transport (no answer / HTTP error): worth retrying.</summary>
        public bool IsTransportError { get; set; }

        public string Message { get; set; } = "";
        public List<string> Errors { get; set; } = new();
        public List<string> Warnings { get; set; } = new();

        /// <summary>The "Data" element of the response (may be empty).</summary>
        public JsonElement? Data { get; set; }

        public string? Payload { get; set; }
        public string? RawResponse { get; set; }

        public string Describe()
        {
            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(Message)) parts.Add(Message);
            parts.AddRange(Errors.Where(e => !string.IsNullOrWhiteSpace(e)));
            parts.AddRange(Warnings.Where(w => !string.IsNullOrWhiteSpace(w)));
            return string.Join(" | ", parts.Distinct());
        }
    }

    public static class ErpResponseParser
    {
        /// <summary>
        /// Reads the answer of ERPClient (success: the JSON itself; "failure": text that ends with "Response: {json}").
        /// </summary>
        public static ErpOperationResult Parse(bool clientPassed, string? clientMessage)
        {
            var json = ExtractJson(clientMessage);
            if (json == null)
            {
                return new ErpOperationResult
                {
                    IsSuccess = false,
                    IsTransportError = true,
                    Message = string.IsNullOrWhiteSpace(clientMessage) ? "No answer from D365" : clientMessage!,
                    RawResponse = clientMessage,
                };
            }

            try
            {
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;
                if (root.ValueKind == JsonValueKind.Array)
                {
                    root = root.EnumerateArray().FirstOrDefault();
                }
                if (root.ValueKind != JsonValueKind.Object)
                {
                    return new ErpOperationResult { IsSuccess = clientPassed, Message = json, RawResponse = json };
                }

                var result = new ErpOperationResult { RawResponse = json };
                bool? passed = null;
                foreach (var p in root.EnumerateObject())
                {
                    switch (Key(p.Name))
                    {
                        case "ispassed":
                        case "issuccess":
                        case "success":
                            passed = ReadBool(p.Value);
                            break;
                        case "message":
                        case "resultdescription":
                            result.Message = p.Value.ValueKind == JsonValueKind.String ? p.Value.GetString() ?? "" : p.Value.ToString();
                            break;
                        case "error":
                        case "errors":
                            result.Errors.AddRange(ReadStrings(p.Value));
                            break;
                        case "warning":
                        case "warnings":
                            result.Warnings.AddRange(ReadStrings(p.Value));
                            break;
                        case "data":
                            result.Data = p.Value.Clone();
                            break;
                    }
                }
                result.IsSuccess = passed ?? (clientPassed && result.Errors.Count == 0);
                return result;
            }
            catch (JsonException ex)
            {
                return new ErpOperationResult { IsSuccess = false, Message = $"Unreadable D365 answer: {ex.Message}", RawResponse = json };
            }
        }

        /// <summary>Property names compared without case and without the X++ "Param" prefix / "$" markers.</summary>
        private static string Key(string name)
        {
            var k = name.Trim().TrimStart('$').ToLowerInvariant();
            if (k.StartsWith("param") && k.Length > 5) k = k.Substring(5);
            return k;
        }

        private static bool? ReadBool(JsonElement e) => e.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.String => bool.TryParse(e.GetString(), out var b) ? b : e.GetString() == "1",
            JsonValueKind.Number => e.TryGetInt32(out var i) ? i != 0 : null,
            _ => null
        };

        private static IEnumerable<string> ReadStrings(JsonElement e)
        {
            if (e.ValueKind == JsonValueKind.Array)
                return e.EnumerateArray().Select(x => x.ValueKind == JsonValueKind.String ? x.GetString() ?? "" : x.ToString()).Where(x => x != "");
            if (e.ValueKind == JsonValueKind.String)
                return string.IsNullOrWhiteSpace(e.GetString()) ? Array.Empty<string>() : new[] { e.GetString()! };
            if (e.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                return Array.Empty<string>();
            return new[] { e.ToString() };
        }

        public static string? ExtractJson(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            var t = text.Trim();
            if (t.StartsWith("[") || t.StartsWith("{")) return t;
            const string marker = "Response: ";
            var i = t.LastIndexOf(marker, StringComparison.Ordinal);
            if (i >= 0)
            {
                var rest = t.Substring(i + marker.Length).Trim();
                if (rest.StartsWith("[") || rest.StartsWith("{")) return rest;
            }
            return null;
        }
    }
}
