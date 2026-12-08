
using System.Text.Json;

namespace LoqaHR.Dtos.Dtos.Response
{
    public class ErrorResponse
    {
        public bool IsSuccess { get; set; }
    public int StatusCode { get; set; }

        public string Status { get; set; }

        public object? Data { get; set; }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this);
        }
    }
}
