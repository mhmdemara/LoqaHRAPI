using LoqaHR.Access.Models.Attendance;
using LoqaHR.Dtos.Attendance;

namespace LoqaHR.Services.Attendance
{
    /// <summary>
    /// Turns an employee's month (the timesheet days) into payroll lines, by the HR rules. No database access.
    ///
    ///   1. Each day gives events: late / early leave (their minutes), absence, missing punch, overtime / on-call (approved minutes).
    ///   2. An event takes the rule of its type whose minute range contains it (highest FromMinutes when several match).
    ///   3. The rule's occurrences are counted in date order within the month; the step of that occurrence (or the last step) applies:
    ///        DayPercent  → Value % of the day value
    ///        Days        → Value days of the day value
    ///        ActualMinutes → the event's minutes × Value, priced on the day's scheduled length
    ///        None        → counted, no amount (e.g. first time = warning)
    ///   4. Day value of a pay code = Σ (salary item × its % in the pay code) / MonthDays — like D365 MZYPayTransSetUpLines.
    ///   5. Amounts × the pay code's Rate, grouped per pay code, capped at MaxDaysPerMonth day values.
    /// </summary>
    public static class AttendancePayrollEngine
    {
        /// <summary>Used to price minutes on a day without a schedule length.</summary>
        public const int DefaultDayMinutes = 480;

        public sealed record Step(int Occurrence, AttendanceRuleAction Action, decimal Value);

        public sealed record Rule(int Id, string Name, AttendanceEventType EventType, int FromMinutes, int? ToMinutes, int PayCodeId, IReadOnlyList<Step> Steps);

        public sealed record PayCode(int Id, string Code, AttendancePayType Type, decimal Rate, int MonthDays, decimal? MaxDaysPerMonth,
            IReadOnlyDictionary<int, decimal> PercentBySalaryCode);

        public sealed record SalaryItem(int SalaryCodeId, decimal Amount);

        public sealed record DayEvent(DateTime Date, AttendanceEventType Type, int Minutes, int ScheduledMinutes);

        public sealed class Charge
        {
            public DateTime Date { get; init; }
            public AttendanceEventType EventType { get; init; }
            public int RuleId { get; init; }
            public string RuleName { get; init; } = "";
            public int EventMinutes { get; init; }
            public int ScheduledMinutes { get; init; }
            public int Occurrence { get; init; }
            public AttendanceRuleAction Action { get; init; }
            public decimal Value { get; init; }
            public decimal Days { get; init; }
            public int Minutes { get; init; }
            public decimal Amount { get; init; }
        }

        public sealed class Line
        {
            public int PayCodeId { get; init; }
            public AttendancePayType Type { get; init; }
            public decimal DayValue { get; init; }
            public decimal Days { get; set; }
            public int Minutes { get; set; }
            public decimal Amount { get; set; }
            public bool Capped { get; set; }
            public List<Charge> Charges { get; } = new();
        }

        /// <summary>Events of the days, in date order.</summary>
        public static List<DayEvent> EventsOf(IEnumerable<TimesheetDayDto> days)
        {
            var list = new List<DayEvent>();
            foreach (var d in days.OrderBy(d => d.Date))
            {
                var date = d.Date.Date;
                if (d.Status == TimesheetDayStatus.Absent)
                    list.Add(new DayEvent(date, AttendanceEventType.Absence, d.ScheduledMinutes, d.ScheduledMinutes));
                if (d.Status == TimesheetDayStatus.MissingPunch)
                    list.Add(new DayEvent(date, AttendanceEventType.MissingPunch, 0, d.ScheduledMinutes));
                if (d.LateMinutes > 0)
                    list.Add(new DayEvent(date, AttendanceEventType.Late, d.LateMinutes, d.ScheduledMinutes));
                if (d.EarlyLeaveMinutes > 0)
                    list.Add(new DayEvent(date, AttendanceEventType.EarlyLeave, d.EarlyLeaveMinutes, d.ScheduledMinutes));
                if (d.OvertimeMinutes > 0)
                    list.Add(new DayEvent(date, AttendanceEventType.Overtime, d.OvertimeMinutes, d.ScheduledMinutes));
                if (d.OnCallMinutes > 0)
                    list.Add(new DayEvent(date, AttendanceEventType.OnCall, d.OnCallMinutes, d.ScheduledMinutes));
            }
            return list;
        }

        /// <summary>Absence and missing punch have no minute range.</summary>
        public static bool UsesMinutes(AttendanceEventType type) =>
            type is not (AttendanceEventType.Absence or AttendanceEventType.MissingPunch);

        public static Rule? Match(IEnumerable<Rule> rules, DayEvent e) =>
            rules.Where(r => r.EventType == e.Type && r.Steps.Count > 0
                             && (!UsesMinutes(e.Type) || (e.Minutes >= r.FromMinutes && (r.ToMinutes == null || e.Minutes <= r.ToMinutes))))
                 .OrderByDescending(r => UsesMinutes(e.Type) ? r.FromMinutes : 0)
                 .ThenBy(r => r.Id)
                 .FirstOrDefault();

        /// <summary>The step of the n-th occurrence: the exact one, else the highest step below it.</summary>
        public static Step StepFor(Rule rule, int occurrence) =>
            rule.Steps.Where(s => s.Occurrence <= occurrence).OrderByDescending(s => s.Occurrence).FirstOrDefault()
            ?? rule.Steps.OrderBy(s => s.Occurrence).First();

        public static decimal DayValue(PayCode code, IEnumerable<SalaryItem> salary)
        {
            var monthly = salary.Sum(s => code.PercentBySalaryCode.TryGetValue(s.SalaryCodeId, out var pct) ? s.Amount * pct / 100m : 0m);
            return code.MonthDays > 0 ? monthly / code.MonthDays : 0m;
        }

        /// <summary>Lines (one per pay code) of one employee's month.</summary>
        public static List<Line> Calculate(IEnumerable<DayEvent> events, IReadOnlyList<Rule> rules,
            IReadOnlyDictionary<int, PayCode> payCodes, IReadOnlyList<SalaryItem> salary)
        {
            var lines = new Dictionary<int, Line>();
            var occurrences = new Dictionary<int, int>();

            foreach (var e in events.OrderBy(e => e.Date))
            {
                var rule = Match(rules, e);
                if (rule == null || !payCodes.TryGetValue(rule.PayCodeId, out var code)) continue;

                occurrences[rule.Id] = occurrences.TryGetValue(rule.Id, out var n) ? n + 1 : 1;
                var occurrence = occurrences[rule.Id];
                var step = StepFor(rule, occurrence);

                if (!lines.TryGetValue(code.Id, out var line))
                {
                    line = new Line { PayCodeId = code.Id, Type = code.Type, DayValue = decimal.Round(DayValue(code, salary), 2) };
                    lines[code.Id] = line;
                }

                decimal days = 0, amount = 0;
                var minutes = 0;
                switch (step.Action)
                {
                    case AttendanceRuleAction.DayPercent:
                        days = step.Value / 100m;
                        amount = line.DayValue * days;
                        break;
                    case AttendanceRuleAction.Days:
                        days = step.Value;
                        amount = line.DayValue * days;
                        break;
                    case AttendanceRuleAction.ActualMinutes:
                        minutes = (int)Math.Round(e.Minutes * step.Value, MidpointRounding.AwayFromZero);
                        var dayMinutes = e.ScheduledMinutes > 0 ? e.ScheduledMinutes : DefaultDayMinutes;
                        amount = line.DayValue / dayMinutes * minutes;
                        break;
                }
                amount = decimal.Round(amount * code.Rate, 2);

                line.Days += days;
                line.Minutes += minutes;
                line.Amount += amount;
                line.Charges.Add(new Charge
                {
                    Date = e.Date, EventType = e.Type, RuleId = rule.Id, RuleName = rule.Name,
                    EventMinutes = e.Minutes, ScheduledMinutes = e.ScheduledMinutes, Occurrence = occurrence,
                    Action = step.Action, Value = step.Value, Days = days, Minutes = minutes, Amount = amount,
                });
            }

            foreach (var line in lines.Values)
            {
                var code = payCodes[line.PayCodeId];
                if (code.MaxDaysPerMonth is > 0)
                {
                    var cap = decimal.Round(line.DayValue * code.MaxDaysPerMonth.Value * code.Rate, 2);
                    if (line.Amount > cap)
                    {
                        line.Amount = cap;
                        line.Capped = true;
                    }
                }
                line.Amount = decimal.Round(line.Amount, 2);
            }
            return lines.Values.OrderBy(l => l.PayCodeId).ToList();
        }

        /// <summary>"Late ×3, Absence ×1" — the note that goes with the line to payroll.</summary>
        public static string Summary(IEnumerable<(AttendanceEventType Type, int Count)> counts) =>
            string.Join(", ", counts.Where(c => c.Count > 0).Select(c => $"{c.Type} x{c.Count}"));
    }
}
