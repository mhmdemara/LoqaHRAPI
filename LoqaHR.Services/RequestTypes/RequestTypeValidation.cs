using LoqaHR.Access.Dtos;

namespace LoqaHR.Services.RequestTypes
{
    /// <summary>
    /// Shared checks for the request-type lookups (leave, travel, training, ...).
    /// Errors are collected so the client gets all of them at once:
    /// <c>ResponseDTO.ErrorData("Validation failed", ["Name is required", ...])</c>.
    /// </summary>
    public class RequestTypeValidation
    {
        private readonly List<string> _errors = new();

        public bool IsValid => _errors.Count == 0;

        public IReadOnlyList<string> Errors => _errors;

        public void Add(string error) => _errors.Add(error);

        /// <summary>Required text, trimmed, with a maximum length. Returns the trimmed value.</summary>
        public string Required(string? value, string field, int maxLength)
        {
            var trimmed = (value ?? "").Trim();
            if (trimmed.Length == 0)
                _errors.Add($"{field} is required");
            else if (trimmed.Length > maxLength)
                _errors.Add($"{field} can't be longer than {maxLength} characters");
            return trimmed;
        }

        /// <summary>Optional text, trimmed, with a maximum length. Returns the trimmed value or "".</summary>
        public string Optional(string? value, string field, int maxLength)
        {
            var trimmed = (value ?? "").Trim();
            if (trimmed.Length > maxLength)
                _errors.Add($"{field} can't be longer than {maxLength} characters");
            return trimmed;
        }

        public void Range(int value, string field, int min, int max)
        {
            if (value < min || value > max)
                _errors.Add($"{field} must be between {min} and {max}");
        }

        public void Defined<TEnum>(TEnum? value, string field) where TEnum : struct, Enum
        {
            if (value.HasValue && !Enum.IsDefined(value.Value))
                _errors.Add($"{field} is not valid");
        }

        public ResponseDTO ToResponse() =>
            ResponseDTO.ErrorData(_errors.Count == 1 ? _errors[0] : "Validation failed", _errors.ToList());
    }
}
