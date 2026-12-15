using System.Text;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml.Packaging;
using UglyToad.PdfPig;

namespace LoqaHR.Services.Ai
{
    /// <summary>
    /// Text of a CV (PDF, DOCX or TXT) for the AI screening, and masking of personal contact data
    /// (e-mails, phone numbers, the candidate's name) before it leaves the system.
    /// </summary>
    public static class CvText
    {
        public const int MaxChars = 24000;

        public static string? Extract(Stream content, string fileName, string? contentType)
        {
            var ext = Path.GetExtension(fileName).ToLowerInvariant();
            using var ms = new MemoryStream();
            content.CopyTo(ms);
            ms.Position = 0;
            try
            {
                string text = ext switch
                {
                    ".pdf" => Pdf(ms),
                    ".docx" => Docx(ms),
                    ".txt" => Encoding.UTF8.GetString(ms.ToArray()),
                    _ when contentType == "application/pdf" => Pdf(ms),
                    _ => "",
                };
                text = Normalize(text);
                return text.Length < 40 ? null : text.Length > MaxChars ? text[..MaxChars] : text;
            }
            catch (Exception)
            {
                return null;   // damaged / encrypted file: the screening uses the profile only
            }
        }

        private static string Pdf(Stream s)
        {
            var sb = new StringBuilder();
            using var doc = PdfDocument.Open(s);
            foreach (var page in doc.GetPages())
            {
                sb.AppendLine(string.Join(" ", page.GetWords().Select(w => w.Text)));
                if (sb.Length > MaxChars * 2) break;
            }
            return sb.ToString();
        }

        private static string Docx(Stream s)
        {
            using var doc = WordprocessingDocument.Open(s, false);
            var body = doc.MainDocumentPart?.Document?.Body;
            if (body == null) return "";
            var sb = new StringBuilder();
            foreach (var p in body.Descendants<DocumentFormat.OpenXml.Wordprocessing.Paragraph>())
            {
                sb.AppendLine(p.InnerText);
                if (sb.Length > MaxChars * 2) break;
            }
            return sb.ToString();
        }

        private static string Normalize(string text)
        {
            text = Regex.Replace(text, @"[ \t ]+", " ");
            text = Regex.Replace(text, @"(\r?\n\s*){3,}", "\n\n");
            return text.Trim();
        }

        private static readonly Regex Email = new(@"[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}", RegexOptions.Compiled);
        private static readonly Regex Phone = new(@"(?<!\w)(\+?\d[\d\s\-().]{7,}\d)(?!\w)", RegexOptions.Compiled);
        private static readonly Regex NationalId = new(@"(?<!\d)[12]\d{9}(?!\d)", RegexOptions.Compiled);

        /// <summary>Removes contact data and the candidate's name.</summary>
        public static string Mask(string text, string? fullName)
        {
            text = Email.Replace(text, "[email]");
            text = NationalId.Replace(text, "[id]");
            // phone numbers start with +, 00, 0 or "(" (so year ranges such as 2015 - 2019 stay)
            text = Phone.Replace(text, m => m.Value.Count(char.IsDigit) >= 9 && (m.Value[0] is '+' or '0' or '(') ? "[phone]" : m.Value);
            if (!string.IsNullOrWhiteSpace(fullName))
            {
                text = text.Replace(fullName.Trim(), "[candidate]", StringComparison.OrdinalIgnoreCase);
                foreach (var part in fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(p => p.Length >= 3).Take(4))
                    text = Regex.Replace(text, $@"(?<!\w){Regex.Escape(part)}(?!\w)", "[name]", RegexOptions.IgnoreCase);
            }
            return text;
        }
    }
}
