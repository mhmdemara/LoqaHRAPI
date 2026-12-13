using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using LoqaHR.Dtos.Reports;

namespace LoqaHR.Services.Reports
{
    /// <summary>
    /// Runs a builder configuration on a dataset's rows: filters, then either the chosen columns or a
    /// grouping with aggregates, then sorting and the row limit. Everything happens in memory on the
    /// company's rows, with typed comparisons per field type.
    /// </summary>
    public static class ReportEngine
    {
        public const int MaxRows = 50000;
        private static readonly string[] Fns = { "count", "countDistinct", "sum", "avg", "min", "max" };
        private static readonly string[] Grains = { "day", "month", "quarter", "year" };

        public static List<string> Validate(DatasetDef ds, ReportConfigDto c)
        {
            var errors = new List<string>();
            foreach (var f in c.Fields.Where(f => ds.Field(f) == null)) errors.Add($"Unknown field {f}");
            foreach (var f in c.Filters.Where(f => ds.Field(f.Field) == null)) errors.Add($"Unknown filter field {f.Field}");
            foreach (var g in c.GroupBy)
            {
                var def = ds.Field(g.Field);
                if (def == null) errors.Add($"Unknown group field {g.Field}");
                else if (g.Grain != null && (def.Type != FieldType.Date || !Grains.Contains(g.Grain))) errors.Add($"Invalid grain for {g.Field}");
            }
            foreach (var a in c.Aggregates)
            {
                if (!Fns.Contains(a.Fn)) errors.Add($"Unknown function {a.Fn}");
                else if (a.Fn != "count" && (string.IsNullOrEmpty(a.Field) || ds.Field(a.Field!) == null)) errors.Add($"{a.Fn} needs a field");
                else if (a.Fn is "sum" or "avg" && ds.Field(a.Field!) is { } fd && fd.Type is not (FieldType.Number or FieldType.Money))
                    errors.Add($"{a.Fn} needs a number field");
            }
            if (c.GroupBy.Count == 0 && c.Fields.Count == 0) errors.Add("Choose at least one column");
            if (c.GroupBy.Count > 3) errors.Add("Group by 3 fields at most");
            return errors;
        }

        public static ReportResultDto Run(DatasetDef ds, ReportConfigDto c, List<Dictionary<string, object?>> rows, int? limitOverride = null)
        {
            IEnumerable<Dictionary<string, object?>> q = rows;
            foreach (var f in c.Filters)
            {
                var def = ds.Field(f.Field)!;
                q = q.Where(r => Match(def, r.GetValueOrDefault(f.Field), f)).ToList();
            }
            var result = new ReportResultDto();
            List<object?[]> data;
            if (c.GroupBy.Count > 0)
            {
                foreach (var g in c.GroupBy)
                    result.Columns.Add(new ReportColumnDto { Key = g.Grain == null ? g.Field : $"{g.Field}:{g.Grain}", Field = g.Field, Grain = g.Grain,
                        Type = g.Grain != null ? "Text" : ds.Field(g.Field)!.Type.ToString() });
                var aggs = c.Aggregates.Count > 0 ? c.Aggregates : new List<ReportAggregateDto> { new() { Fn = "count" } };
                foreach (var a in aggs)
                {
                    var type = a.Fn is "count" or "countDistinct" ? "Number" : ds.Field(a.Field!)!.Type.ToString();
                    result.Columns.Add(new ReportColumnDto { Key = string.IsNullOrEmpty(a.Field) ? a.Fn : $"{a.Fn}:{a.Field}", Field = a.Field, Fn = a.Fn, Type = type });
                }
                data = q.GroupBy(r => string.Join("\u001f", c.GroupBy.Select(g => KeyOf(r.GetValueOrDefault(g.Field), g.Grain))))
                    .Select(grp =>
                    {
                        var first = grp.First();
                        var row = new List<object?>();
                        foreach (var g in c.GroupBy)
                        {
                            var v = first.GetValueOrDefault(g.Field);
                            row.Add(g.Grain != null ? KeyOf(v, g.Grain) : v);
                        }
                        foreach (var a in aggs) row.Add(Aggregate(a, grp));
                        return row.ToArray();
                    }).ToList();
            }
            else
            {
                foreach (var f in c.Fields)
                    result.Columns.Add(new ReportColumnDto { Key = f, Field = f, Type = ds.Field(f)!.Type.ToString() });
                data = q.Select(r => c.Fields.Select(f => r.GetValueOrDefault(f)).ToArray()).ToList();
            }

            // sort (default: the first group column, or as loaded)
            var sorts = c.Sort.Where(s => result.Columns.Any(col => col.Key == s.Key)).ToList();
            if (sorts.Count == 0 && c.GroupBy.Count > 0) sorts.Add(new ReportSortDto { Key = result.Columns[0].Key });
            IOrderedEnumerable<object?[]>? ordered = null;
            foreach (var s in sorts)
            {
                var i = result.Columns.FindIndex(col => col.Key == s.Key);
                Func<object?[], object?> key = r => r[i];
                ordered = ordered == null
                    ? (s.Desc ? data.OrderByDescending(key, ValueComparer.Instance) : data.OrderBy(key, ValueComparer.Instance))
                    : (s.Desc ? ordered.ThenByDescending(key, ValueComparer.Instance) : ordered.ThenBy(key, ValueComparer.Instance));
            }
            var list = (ordered ?? (IEnumerable<object?[]>)data).ToList();
            result.Total = list.Count;
            var limit = Math.Clamp(limitOverride ?? (c.Limit <= 0 ? 1000 : c.Limit), 1, MaxRows);
            result.Truncated = list.Count > limit;
            result.Rows = list.Take(limit).Select(r => r.Select(Clean).ToArray()).ToList();
            return result;
        }

        private static object? Clean(object? v) => v switch
        {
            DateTime d => d.ToString("yyyy-MM-dd"),
            double x => Math.Round(x, 2),
            decimal m => Math.Round(m, 2),
            _ => v,
        };

        private static string KeyOf(object? v, string? grain)
        {
            if (v is DateTime d)
                return grain switch
                {
                    "year" => d.ToString("yyyy"),
                    "quarter" => $"{d:yyyy}-Q{(d.Month - 1) / 3 + 1}",
                    "month" => d.ToString("yyyy-MM"),
                    _ => d.ToString("yyyy-MM-dd"),
                };
            return v switch
            {
                null => "",
                bool b => b ? "true" : "false",
                IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
                _ => v.ToString() ?? "",
            };
        }

        private static object? Aggregate(ReportAggregateDto a, IEnumerable<Dictionary<string, object?>> rows)
        {
            if (a.Fn == "count")
                return string.IsNullOrEmpty(a.Field) ? rows.Count() : rows.Count(r => !IsEmpty(r.GetValueOrDefault(a.Field!)));
            var values = rows.Select(r => r.GetValueOrDefault(a.Field!)).Where(v => !IsEmpty(v)).ToList();
            switch (a.Fn)
            {
                case "countDistinct":
                    return values.Select(v => KeyOf(v, null)).Distinct().Count();
                case "sum":
                    return values.Sum(ToDecimal);
                case "avg":
                    return values.Count == 0 ? null : values.Average(ToDecimal);
                case "min":
                    return values.Count == 0 ? null : values.Min(ValueComparer.Instance);
                case "max":
                    return values.Count == 0 ? null : values.Max(ValueComparer.Instance);
                default:
                    return null;
            }
        }

        private static bool IsEmpty(object? v) => v == null || (v is string s && string.IsNullOrWhiteSpace(s));

        private static decimal ToDecimal(object? v) => v switch
        {
            decimal d => d,
            double x => (decimal)x,
            int i => i,
            long l => l,
            bool b => b ? 1 : 0,
            string s when decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var p) => p,
            _ => 0,
        };

        private static DateTime? ToDate(string? s) =>
            DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d.Date : null;

        private static bool Match(DatasetField def, object? v, ReportFilterDto f)
        {
            switch (f.Op)
            {
                case "empty": return IsEmpty(v);
                case "notEmpty": return !IsEmpty(v);
                case "true": return v is true;
                case "false": return v is false or null;
            }
            if (IsEmpty(v)) return f.Op is "neq" or "notContains";
            switch (def.Type)
            {
                case FieldType.Number or FieldType.Money:
                {
                    var x = ToDecimal(v);
                    decimal.TryParse(f.Value, NumberStyles.Any, CultureInfo.InvariantCulture, out var a);
                    decimal.TryParse(f.Value2, NumberStyles.Any, CultureInfo.InvariantCulture, out var b);
                    return f.Op switch
                    {
                        "eq" => x == a, "neq" => x != a, "gt" => x > a, "gte" => x >= a, "lt" => x < a, "lte" => x <= a,
                        "between" => x >= a && x <= b,
                        "in" => (f.Values ?? new()).Any(s => decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var y) && y == x),
                        _ => true,
                    };
                }
                case FieldType.Date:
                {
                    var d = ((DateTime)v!).Date;
                    var a = ToDate(f.Value);
                    var b = ToDate(f.Value2);
                    return f.Op switch
                    {
                        "eq" => d == a, "neq" => d != a, "gt" => d > a, "gte" => d >= a, "lt" => d < a, "lte" => d <= a,
                        "between" => (a == null || d >= a) && (b == null || d <= b),
                        "lastDays" => int.TryParse(f.Value, out var n) && d >= DateTime.Today.AddDays(-n) && d <= DateTime.Today,
                        _ => true,
                    };
                }
                case FieldType.Bool:
                    return f.Op switch { "eq" => KeyOf(v, null) == (f.Value ?? "").ToLowerInvariant(), "neq" => KeyOf(v, null) != (f.Value ?? "").ToLowerInvariant(), _ => true };
                default:
                {
                    var s = v!.ToString() ?? "";
                    var a = f.Value ?? "";
                    return f.Op switch
                    {
                        "eq" => string.Equals(s, a, StringComparison.OrdinalIgnoreCase),
                        "neq" => !string.Equals(s, a, StringComparison.OrdinalIgnoreCase),
                        "contains" => s.Contains(a, StringComparison.OrdinalIgnoreCase),
                        "notContains" => !s.Contains(a, StringComparison.OrdinalIgnoreCase),
                        "in" => (f.Values ?? new()).Any(x => string.Equals(x, s, StringComparison.OrdinalIgnoreCase)),
                        _ => true,
                    };
                }
            }
        }

        /// <summary>Orders mixed values: numbers, dates, text; nulls first.</summary>
        private sealed class ValueComparer : IComparer<object?>
        {
            public static readonly ValueComparer Instance = new();

            public int Compare(object? x, object? y)
            {
                if (x == null) return y == null ? 0 : -1;
                if (y == null) return 1;
                if (x is DateTime dx && y is DateTime dy) return dx.CompareTo(dy);
                if (IsNumber(x) && IsNumber(y)) return ToDecimal(x).CompareTo(ToDecimal(y));
                return string.Compare(x.ToString(), y.ToString(), StringComparison.CurrentCultureIgnoreCase);
            }

            private static bool IsNumber(object v) => v is int or long or decimal or double or float;
        }

        // ------------------------------------------------------------------ export

        public static byte[] ToExcel(string title, ReportResultDto r, Func<ReportColumnDto, string> header)
        {
            using var wb = new XLWorkbook();
            var name = new string(title.Where(ch => !"[]:*?/\\".Contains(ch)).ToArray());
            var ws = wb.Worksheets.Add(string.IsNullOrWhiteSpace(name) ? "Report" : name.Length > 30 ? name[..30] : name);
            for (var i = 0; i < r.Columns.Count; i++) ws.Cell(1, i + 1).Value = header(r.Columns[i]);
            var head = ws.Range(1, 1, 1, Math.Max(1, r.Columns.Count));
            head.Style.Font.Bold = true;
            head.Style.Fill.BackgroundColor = XLColor.FromHtml("#E8F3F1");
            for (var row = 0; row < r.Rows.Count; row++)
                for (var col = 0; col < r.Columns.Count; col++)
                {
                    var cell = ws.Cell(row + 2, col + 1);
                    var v = r.Rows[row][col];
                    switch (v)
                    {
                        case null: break;
                        case decimal d: cell.Value = d; break;
                        case double x: cell.Value = x; break;
                        case int n: cell.Value = n; break;
                        case bool b: cell.Value = b ? "✓" : ""; break;
                        default:
                            var s = v.ToString() ?? "";
                            if (r.Columns[col].Type == "Date" && DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
                            {
                                cell.Value = dt;
                                cell.Style.DateFormat.Format = "yyyy-mm-dd";
                            }
                            else cell.Value = s;
                            break;
                    }
                    if (r.Columns[col].Type == "Money") cell.Style.NumberFormat.Format = "#,##0.00";
                }
            ws.SheetView.FreezeRows(1);
            ws.Columns().AdjustToContents(1, Math.Min(200, r.Rows.Count + 1));
            using var ms = new MemoryStream();
            wb.SaveAs(ms);
            return ms.ToArray();
        }

        public static byte[] ToCsv(ReportResultDto r, Func<ReportColumnDto, string> header)
        {
            var sb = new StringBuilder();
            static string Esc(object? v)
            {
                var s = v switch { null => "", bool b => b ? "true" : "false", IFormattable f => f.ToString(null, CultureInfo.InvariantCulture), _ => v.ToString() ?? "" };
                // neutralize spreadsheet formulas
                if (s.Length > 0 && "=+-@".Contains(s[0])) s = "'" + s;
                return s.Contains(',') || s.Contains('"') || s.Contains('\n') ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
            }
            sb.AppendLine(string.Join(",", r.Columns.Select(c => Esc(header(c)))));
            foreach (var row in r.Rows) sb.AppendLine(string.Join(",", row.Select(Esc)));
            return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        }
    }
}
