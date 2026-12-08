using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace LoqaHR.Services.Workflow;

/// <summary>
/// Safe evaluator for WorkflowStep.Condition (no dynamic code / no reflection on arbitrary types).
///
/// Syntax
///   fields      : Amount, TotalDays, LeaveTypeId ...   (properties of the request, case-insensitive)
///                 Requester.JobName, Requester.DepartmentCode, Requester.YearsOfService ...
///                 Today                                 (current date)
///   literals    : 5000, 2.5, 'text', "text", true, false, null, '2026-01-31' (compared with dates)
///   compare     : ==  !=  &gt;  &gt;=  &lt;  &lt;=
///   logic       : &amp;&amp;  ||  !     (or: and, or, not)
///   arithmetic  : +  -  *  /          (date - date = number of days)
///   lists       : LeaveTypeId in (1, 3, 7)      Requester.DepartmentCode not in ('IT','HR')
///   text        : Requester.JobName contains 'Manager'     Comments startsWith 'urgent'
///   grouping    : ( ... )
/// Examples
///   Amount &gt; 5000
///   TotalDays &gt;= 5 &amp;&amp; LeaveTypeId in (1, 2)
///   Requester.DepartmentCode == 'SALES' or Amount &gt; 10000
///   (FromDate - Today) &lt; 3
/// </summary>
public static class WorkflowConditionEvaluator
{
    // ------------------------------------------------------------------ public API

    /// <summary>Parses and evaluates. Empty condition = true. Throws <see cref="WorkflowConditionException"/> on invalid syntax / unknown field.</summary>
    public static bool Evaluate(string? condition, Func<string, (bool found, object? value)> resolveField)
    {
        if (string.IsNullOrWhiteSpace(condition)) return true;
        var node = Parse(condition);
        return ToBool(node.Eval(resolveField));
    }

    public static bool Evaluate(string? condition, IDictionary<string, object?> fields)
    {
        var ci = new Dictionary<string, object?>(fields, StringComparer.OrdinalIgnoreCase);
        return Evaluate(condition, name => ci.TryGetValue(name, out var v) ? (true, v) : (false, null));
    }

    /// <summary>Validates syntax and that every field exists in <paramref name="knownFields"/>. Returns null when valid, otherwise the error.</summary>
    public static string? Validate(string? condition, IEnumerable<string> knownFields)
    {
        if (string.IsNullOrWhiteSpace(condition)) return null;
        try
        {
            var node = Parse(condition);
            var known = new HashSet<string>(knownFields, StringComparer.OrdinalIgnoreCase);
            var unknown = node.Fields().Where(f => !known.Contains(f)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            return unknown.Count == 0 ? null : "Unknown field(s): " + string.Join(", ", unknown);
        }
        catch (WorkflowConditionException ex)
        {
            return ex.Message;
        }
    }

    public static List<string> FieldsOf(string? condition) =>
        string.IsNullOrWhiteSpace(condition) ? new List<string>() : Parse(condition).Fields().Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    // ------------------------------------------------------------------ tokenizer

    private enum T { Num, Str, Ident, Op, LParen, RParen, Comma, End }

    private readonly record struct Token(T Type, string Text, int Pos);

    private static List<Token> Tokenize(string s)
    {
        var list = new List<Token>();
        int i = 0;
        while (i < s.Length)
        {
            char c = s[i];
            if (char.IsWhiteSpace(c)) { i++; continue; }
            int start = i;

            if (char.IsDigit(c) || (c == '.' && i + 1 < s.Length && char.IsDigit(s[i + 1])))
            {
                while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '.')) i++;
                list.Add(new Token(T.Num, s[start..i], start));
                continue;
            }
            if (c == '\'' || c == '"')
            {
                i++;
                var sb = new StringBuilder();
                while (i < s.Length && s[i] != c)
                {
                    if (s[i] == '\\' && i + 1 < s.Length) i++;
                    sb.Append(s[i++]);
                }
                if (i >= s.Length) throw new WorkflowConditionException($"Unterminated text at position {start + 1}");
                i++;
                list.Add(new Token(T.Str, sb.ToString(), start));
                continue;
            }
            if (char.IsLetter(c) || c == '_')
            {
                while (i < s.Length && (char.IsLetterOrDigit(s[i]) || s[i] == '_' || s[i] == '.')) i++;
                list.Add(new Token(T.Ident, s[start..i], start));
                continue;
            }
            if (c == '(') { list.Add(new Token(T.LParen, "(", i++)); continue; }
            if (c == ')') { list.Add(new Token(T.RParen, ")", i++)); continue; }
            if (c == ',') { list.Add(new Token(T.Comma, ",", i++)); continue; }

            string two = i + 1 < s.Length ? s.Substring(i, 2) : "";
            if (two is "==" or "!=" or ">=" or "<=" or "&&" or "||" or "<>")
            {
                list.Add(new Token(T.Op, two == "<>" ? "!=" : two, i));
                i += 2;
                continue;
            }
            if ("<>!+-*/=".IndexOf(c) >= 0)
            {
                list.Add(new Token(T.Op, c == '=' ? "==" : c.ToString(), i++));
                continue;
            }
            throw new WorkflowConditionException($"Unexpected character '{c}' at position {i + 1}");
        }
        list.Add(new Token(T.End, "", s.Length));
        return list;
    }

    // ------------------------------------------------------------------ parser (recursive descent)

    private static Node Parse(string condition)
    {
        if (condition.Length > 2000) throw new WorkflowConditionException("Condition is too long");
        var p = new Parser(Tokenize(condition));
        var node = p.ParseOr();
        if (p.Current.Type != T.End) throw new WorkflowConditionException($"Unexpected '{p.Current.Text}' at position {p.Current.Pos + 1}");
        return node;
    }

    private sealed class Parser
    {
        private readonly List<Token> _t;
        private int _i;
        public Parser(List<Token> t) { _t = t; }
        public Token Current => _t[_i];
        private Token Next() => _t[_i++];
        private bool IsWord(string w) => Current.Type == T.Ident && string.Equals(Current.Text, w, StringComparison.OrdinalIgnoreCase);
        private bool IsOp(string o) => Current.Type == T.Op && Current.Text == o;

        public Node ParseOr()
        {
            var left = ParseAnd();
            while (IsOp("||") || IsWord("or")) { Next(); left = new Logic(left, ParseAnd(), and: false); }
            return left;
        }

        private Node ParseAnd()
        {
            var left = ParseNot();
            while (IsOp("&&") || IsWord("and")) { Next(); left = new Logic(left, ParseNot(), and: true); }
            return left;
        }

        private Node ParseNot()
        {
            if (IsOp("!") || IsWord("not")) { Next(); return new Not(ParseNot()); }
            return ParseComparison();
        }

        private Node ParseComparison()
        {
            var left = ParseAdditive();

            if (Current.Type == T.Op && Current.Text is "==" or "!=" or ">" or ">=" or "<" or "<=")
            {
                var op = Next().Text;
                return new Compare(left, ParseAdditive(), op);
            }

            bool negate = false;
            if (IsWord("not") && _i + 1 < _t.Count && _t[_i + 1].Type == T.Ident
                && (string.Equals(_t[_i + 1].Text, "in", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(_t[_i + 1].Text, "contains", StringComparison.OrdinalIgnoreCase)))
            {
                Next();
                negate = true;
            }

            if (IsWord("in"))
            {
                Next();
                if (Current.Type != T.LParen) throw new WorkflowConditionException("Expected '(' after 'in'");
                Next();
                var items = new List<Node> { ParseAdditive() };
                while (Current.Type == T.Comma) { Next(); items.Add(ParseAdditive()); }
                if (Current.Type != T.RParen) throw new WorkflowConditionException("Expected ')' to close the 'in' list");
                Next();
                Node n = new InList(left, items);
                return negate ? new Not(n) : n;
            }

            if (IsWord("contains") || IsWord("startsWith") || IsWord("endsWith"))
            {
                var op = Next().Text.ToLowerInvariant();
                Node n = new TextOp(left, ParseAdditive(), op);
                return negate ? new Not(n) : n;
            }

            if (negate) throw new WorkflowConditionException("Expected 'in' or 'contains' after 'not'");
            return left;
        }

        private Node ParseAdditive()
        {
            var left = ParseTerm();
            while (IsOp("+") || IsOp("-")) { var op = Next().Text; left = new Arith(left, ParseTerm(), op); }
            return left;
        }

        private Node ParseTerm()
        {
            var left = ParseUnary();
            while (IsOp("*") || IsOp("/")) { var op = Next().Text; left = new Arith(left, ParseUnary(), op); }
            return left;
        }

        private Node ParseUnary()
        {
            if (IsOp("-")) { Next(); return new Arith(new Literal(0m), ParseUnary(), "-"); }
            return ParsePrimary();
        }

        private Node ParsePrimary()
        {
            var t = Next();
            switch (t.Type)
            {
                case T.Num:
                    if (!decimal.TryParse(t.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out var d))
                        throw new WorkflowConditionException($"Invalid number '{t.Text}'");
                    return new Literal(d);
                case T.Str:
                    return new Literal(t.Text);
                case T.LParen:
                    var inner = ParseOr();
                    if (Current.Type != T.RParen) throw new WorkflowConditionException("Missing ')'");
                    Next();
                    return inner;
                case T.Ident:
                    var w = t.Text.ToLowerInvariant();
                    if (w == "true") return new Literal(true);
                    if (w == "false") return new Literal(false);
                    if (w == "null") return new Literal(null);
                    if (w == "today") return new Today();
                    if (w is "and" or "or" or "not" or "in" or "contains" or "startswith" or "endswith")
                        throw new WorkflowConditionException($"Unexpected keyword '{t.Text}' at position {t.Pos + 1}");
                    return new Field(t.Text);
                default:
                    throw new WorkflowConditionException(t.Type == T.End
                        ? "Condition is incomplete"
                        : $"Unexpected '{t.Text}' at position {t.Pos + 1}");
            }
        }
    }

    // ------------------------------------------------------------------ AST

    private abstract class Node
    {
        public abstract object? Eval(Func<string, (bool, object?)> f);
        public virtual IEnumerable<string> Fields() => Enumerable.Empty<string>();
    }

    private sealed class Literal : Node
    {
        private readonly object? _v;
        public Literal(object? v) { _v = v; }
        public override object? Eval(Func<string, (bool, object?)> f) => _v;
    }

    private sealed class Today : Node
    {
        public override object? Eval(Func<string, (bool, object?)> f) => DateTime.Today;
    }

    private sealed class Field : Node
    {
        private readonly string _name;
        public Field(string name) { _name = name; }
        public override object? Eval(Func<string, (bool, object?)> f)
        {
            var (found, value) = f(_name);
            if (!found) throw new WorkflowConditionException($"Unknown field '{_name}'");
            return value;
        }
        public override IEnumerable<string> Fields() => new[] { _name };
    }

    private sealed class Not : Node
    {
        private readonly Node _n;
        public Not(Node n) { _n = n; }
        public override object? Eval(Func<string, (bool, object?)> f) => !ToBool(_n.Eval(f));
        public override IEnumerable<string> Fields() => _n.Fields();
    }

    private sealed class Logic : Node
    {
        private readonly Node _l, _r;
        private readonly bool _and;
        public Logic(Node l, Node r, bool and) { _l = l; _r = r; _and = and; }
        public override object? Eval(Func<string, (bool, object?)> f)
        {
            bool l = ToBool(_l.Eval(f));
            if (_and && !l) return false;
            if (!_and && l) return true;
            return ToBool(_r.Eval(f));
        }
        public override IEnumerable<string> Fields() => _l.Fields().Concat(_r.Fields());
    }

    private sealed class Compare : Node
    {
        private readonly Node _l, _r;
        private readonly string _op;
        public Compare(Node l, Node r, string op) { _l = l; _r = r; _op = op; }
        public override object? Eval(Func<string, (bool, object?)> f)
        {
            var a = Normalize(_l.Eval(f));
            var b = Normalize(_r.Eval(f));

            if (_op is "==" or "!=")
            {
                bool eq = AreEqual(a, b);
                return _op == "==" ? eq : !eq;
            }
            if (a == null || b == null) return false;   // null is not comparable with < >
            int c = CompareValues(a, b);
            return _op switch { ">" => c > 0, ">=" => c >= 0, "<" => c < 0, _ => c <= 0 };
        }
        public override IEnumerable<string> Fields() => _l.Fields().Concat(_r.Fields());
    }

    private sealed class InList : Node
    {
        private readonly Node _v;
        private readonly List<Node> _items;
        public InList(Node v, List<Node> items) { _v = v; _items = items; }
        public override object? Eval(Func<string, (bool, object?)> f)
        {
            var v = Normalize(_v.Eval(f));
            return _items.Any(i => AreEqual(v, Normalize(i.Eval(f))));
        }
        public override IEnumerable<string> Fields() => _v.Fields().Concat(_items.SelectMany(i => i.Fields()));
    }

    private sealed class TextOp : Node
    {
        private readonly Node _l, _r;
        private readonly string _op;
        public TextOp(Node l, Node r, string op) { _l = l; _r = r; _op = op; }
        public override object? Eval(Func<string, (bool, object?)> f)
        {
            var a = _l.Eval(f)?.ToString();
            var b = _r.Eval(f)?.ToString();
            if (a == null || b == null) return false;
            return _op switch
            {
                "contains" => a.Contains(b, StringComparison.OrdinalIgnoreCase),
                "startswith" => a.StartsWith(b, StringComparison.OrdinalIgnoreCase),
                _ => a.EndsWith(b, StringComparison.OrdinalIgnoreCase)
            };
        }
        public override IEnumerable<string> Fields() => _l.Fields().Concat(_r.Fields());
    }

    private sealed class Arith : Node
    {
        private readonly Node _l, _r;
        private readonly string _op;
        public Arith(Node l, Node r, string op) { _l = l; _r = r; _op = op; }
        public override object? Eval(Func<string, (bool, object?)> f)
        {
            var a = Normalize(_l.Eval(f));
            var b = Normalize(_r.Eval(f));
            if (a == null || b == null) return null;

            if (a is DateTime da && b is DateTime db && _op == "-") return (decimal)(da.Date - db.Date).TotalDays;
            if (a is DateTime d1 && b is decimal n1 && _op is "+" or "-") return d1.AddDays((double)(_op == "+" ? n1 : -n1));
            if (a is string s1 && _op == "+") return s1 + b;

            if (a is not decimal x || b is not decimal y)
                throw new WorkflowConditionException($"Operator '{_op}' needs numbers");
            return _op switch
            {
                "+" => x + y,
                "-" => x - y,
                "*" => x * y,
                _ => y == 0 ? throw new WorkflowConditionException("Division by zero") : x / y
            };
        }
        public override IEnumerable<string> Fields() => _l.Fields().Concat(_r.Fields());
    }

    // ------------------------------------------------------------------ value helpers

    /// <summary>numbers -> decimal, TimeSpan -> hours, DateOnly -> DateTime, enums stay enums.</summary>
    private static object? Normalize(object? v) => v switch
    {
        null => null,
        decimal d => d,
        int i => (decimal)i,
        long l => (decimal)l,
        short s => (decimal)s,
        byte b => (decimal)b,
        double db => (decimal)db,
        float fl => (decimal)fl,
        TimeSpan ts => (decimal)ts.TotalHours,
        DateOnly d0 => d0.ToDateTime(TimeOnly.MinValue),
        DateTimeOffset dto => dto.DateTime,
        _ => v
    };

    private static bool AreEqual(object? a, object? b)
    {
        if (a == null || b == null) return a == null && b == null || IsEmptyText(a) && b == null || a == null && IsEmptyText(b);
        if (a is Enum || b is Enum) return EnumEquals(a, b);
        if (a is decimal || b is decimal)
            return TryNumber(a, out var x) && TryNumber(b, out var y) && x == y;
        if (a is DateTime || b is DateTime)
            return TryDate(a, out var x) && TryDate(b, out var y) && x.Date == y.Date;
        if (a is bool || b is bool)
            return TryBool(a, out var x) && TryBool(b, out var y) && x == y;
        return string.Equals(a.ToString()?.Trim(), b.ToString()?.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    private static int CompareValues(object a, object b)
    {
        if (a is Enum ea) a = Convert.ToDecimal(ea);
        if (b is Enum eb) b = Convert.ToDecimal(eb);
        if (a is decimal || b is decimal)
        {
            if (TryNumber(a, out var x) && TryNumber(b, out var y)) return x.CompareTo(y);
            throw new WorkflowConditionException($"Can not compare '{a}' with '{b}'");
        }
        if (a is DateTime || b is DateTime)
        {
            if (TryDate(a, out var x) && TryDate(b, out var y)) return x.CompareTo(y);
            throw new WorkflowConditionException($"Can not compare '{a}' with '{b}' as dates");
        }
        return string.Compare(a.ToString(), b.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    private static bool EnumEquals(object a, object b)
    {
        var e = (a as Enum) ?? (Enum)b;
        var other = ReferenceEquals(e, a) ? b : a;
        if (other is Enum oe) return Convert.ToInt64(e) == Convert.ToInt64(oe);
        if (TryNumber(other, out var n)) return Convert.ToDecimal(e) == n;
        return string.Equals(e.ToString(), other.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsEmptyText(object? v) => v is string s && s.Length == 0;

    private static bool TryNumber(object v, out decimal n)
    {
        if (v is decimal d) { n = d; return true; }
        if (v is Enum e) { n = Convert.ToDecimal(e); return true; }
        return decimal.TryParse(v.ToString(), NumberStyles.Number, CultureInfo.InvariantCulture, out n);
    }

    private static bool TryDate(object v, out DateTime d)
    {
        if (v is DateTime dt) { d = dt; return true; }
        return DateTime.TryParse(v.ToString(), CultureInfo.InvariantCulture, DateTimeStyles.None, out d)
               || DateTime.TryParseExact(v.ToString(), new[] { "dd/MM/yyyy", "d/M/yyyy" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out d);
    }

    private static bool TryBool(object v, out bool b)
    {
        if (v is bool x) { b = x; return true; }
        return bool.TryParse(v.ToString(), out b);
    }

    private static bool ToBool(object? v) => v switch
    {
        bool b => b,
        null => false,
        decimal d => d != 0,
        string s => s.Length > 0 && !string.Equals(s, "false", StringComparison.OrdinalIgnoreCase),
        _ => true
    };
}

public class WorkflowConditionException : Exception
{
    public WorkflowConditionException(string message) : base(message) { }
}
