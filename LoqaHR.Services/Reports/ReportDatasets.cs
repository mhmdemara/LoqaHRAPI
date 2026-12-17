using LoqaHR.Access.Models.EmployeeRelations;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Reports
{
    public enum FieldType
    {
        Text,
        Number,
        Money,
        Date,
        Bool,
        /// <summary>A fixed list of values (options).</summary>
        Enum,
    }

    public sealed record DatasetField(string Key, FieldType Type, string[]? Options = null);

    public sealed class DatasetDef
    {
        public string Key { get; init; } = "";
        public List<DatasetField> Fields { get; init; } = new();

        /// <summary>Date field the from / to window applies to (null: none).</summary>
        public string? DateField { get; init; }

        public Func<WorkforceData, DateTime?, DateTime?, Task<List<Dictionary<string, object?>>>> Load { get; init; } = null!;

        public DatasetField? Field(string key) => Fields.FirstOrDefault(f => f.Key == key);
    }

    /// <summary>
    /// The datasets of the report builder and of the Power BI feed. Each one is a flat table built from
    /// the company's data (the tenant filters apply); labels are translated by the screens.
    /// </summary>
    public static class ReportDatasets
    {
        private static readonly string[] Genders = { "Male", "Female" };
        private static readonly string[] ExitKinds = { "Voluntary", "Involuntary", "Other" };
        private static readonly string[] ExitReasons =
            { "EndOfContract", "ByEmployer", "MutualAgreement", "ProbationNotPassed", "Resignation", "Retirement", "Death", "Other", "Suspended" };

        private static bool InWindow(DateTime? d, DateTime? from, DateTime? to) =>
            d.HasValue && (from == null || d.Value.Date >= from.Value.Date) && (to == null || d.Value.Date <= to.Value.Date);

        public static readonly List<DatasetDef> All = new()
        {
            new DatasetDef
            {
                Key = "employees",
                Fields = new()
                {
                    new("code", FieldType.Text), new("name", FieldType.Text), new("jobTitle", FieldType.Text), new("department", FieldType.Text),
                    new("team", FieldType.Text), new("businessUnit", FieldType.Text), new("manager", FieldType.Text), new("gender", FieldType.Enum, Genders),
                    new("nationality", FieldType.Text), new("saudi", FieldType.Bool), new("disabled", FieldType.Bool), new("startDate", FieldType.Date),
                    new("exitDate", FieldType.Date), new("exitReason", FieldType.Enum, ExitReasons), new("active", FieldType.Bool),
                    new("yearsOfService", FieldType.Number), new("age", FieldType.Number), new("contractKind", FieldType.Enum, new[] { "Unlimited", "Limited" }),
                    new("contractEnd", FieldType.Date), new("basicSalary", FieldType.Money), new("totalSalary", FieldType.Money),
                },
                DateField = "startDate",
                Load = async (w, from, to) =>
                {
                    var today = DateTime.Today;
                    return (await w.FactsAsync()).Where(f => (from == null && to == null) || InWindow(f.Start, from, to))
                        .Select(f => new Dictionary<string, object?>
                        {
                            ["code"] = f.Code, ["name"] = f.Name, ["jobTitle"] = f.JobTitle, ["department"] = f.DepartmentName, ["team"] = f.TeamName, ["businessUnit"] = f.BusinessUnitCode,
                            ["manager"] = f.ManagerName, ["gender"] = f.Gender.ToString(), ["nationality"] = f.Nationality, ["saudi"] = f.IsSaudi,
                            ["disabled"] = f.IsDisabled, ["startDate"] = f.Start, ["exitDate"] = f.ExitDate, ["exitReason"] = f.ExitReason,
                            ["active"] = f.ActiveOn(today), ["yearsOfService"] = Math.Round(f.YearsOfService(today), 1), ["age"] = f.Age(today),
                            ["contractKind"] = f.ContractKind?.ToString(), ["contractEnd"] = f.ContractEnd, ["basicSalary"] = f.Basic, ["totalSalary"] = f.TotalSalary,
                        }).ToList();
                },
            },
            new DatasetDef
            {
                Key = "separations",
                Fields = new()
                {
                    new("code", FieldType.Text), new("name", FieldType.Text), new("jobTitle", FieldType.Text), new("department", FieldType.Text),
                    new("gender", FieldType.Enum, Genders), new("nationality", FieldType.Text), new("saudi", FieldType.Bool), new("startDate", FieldType.Date),
                    new("exitDate", FieldType.Date), new("exitReason", FieldType.Enum, ExitReasons), new("exitKind", FieldType.Enum, ExitKinds),
                    new("yearsOfService", FieldType.Number),
                },
                DateField = "exitDate",
                Load = async (w, from, to) => (await w.FactsAsync()).Where(f => f.ExitDate != null && ((from == null && to == null) || InWindow(f.ExitDate, from, to)))
                    .Select(f => new Dictionary<string, object?>
                    {
                        ["code"] = f.Code, ["name"] = f.Name, ["jobTitle"] = f.JobTitle, ["department"] = f.DepartmentName, ["gender"] = f.Gender.ToString(),
                        ["nationality"] = f.Nationality, ["saudi"] = f.IsSaudi, ["startDate"] = f.Start, ["exitDate"] = f.ExitDate, ["exitReason"] = f.ExitReason,
                        ["exitKind"] = f.ExitKind?.ToString(), ["yearsOfService"] = Math.Round(f.YearsOfService(f.ExitDate!.Value), 1),
                    }).ToList(),
            },
            new DatasetDef
            {
                Key = "contracts",
                Fields = new()
                {
                    new("code", FieldType.Text), new("name", FieldType.Text), new("department", FieldType.Text), new("contractNumber", FieldType.Text),
                    new("kind", FieldType.Enum, new[] { "Unlimited", "Limited" }), new("startDate", FieldType.Date), new("endDate", FieldType.Date),
                    new("status", FieldType.Enum, new[] { "Active", "Renewed", "Ended" }), new("jobTitle", FieldType.Text), new("basicSalary", FieldType.Money),
                    new("totalSalary", FieldType.Money),
                },
                DateField = "startDate",
                Load = async (w, from, to) =>
                {
                    var facts = (await w.FactsAsync()).ToDictionary(f => f.UserId);
                    var rows = await w.Db.EmployeeContracts.AsNoTracking().Include(c => c.SalaryLines).ThenInclude(l => l.SalaryCode).ToListAsync();
                    return rows.Where(c => (from == null && to == null) || InWindow(c.StartDate, from, to)).Select(c =>
                    {
                        facts.TryGetValue(c.UserId, out var f);
                        var total = c.SalaryLines.Count > 0
                            ? c.SalaryLines.Sum(l => l.Amount)
                            : (c.BasicSalary ?? 0) + (c.HousingAllowance ?? 0) + (c.TransportAllowance ?? 0) + (c.OtherAllowances ?? 0);
                        var basic = c.SalaryLines.Count > 0 ? c.SalaryLines.Where(l => l.SalaryCode?.IsBasic == true).Sum(l => l.Amount) : c.BasicSalary ?? 0;
                        return new Dictionary<string, object?>
                        {
                            ["code"] = f?.Code, ["name"] = f?.Name, ["department"] = f?.DepartmentName, ["contractNumber"] = c.ContractNumber,
                            ["kind"] = c.Kind.ToString(), ["startDate"] = c.StartDate, ["endDate"] = c.EndDate, ["status"] = c.Status.ToString(),
                            ["jobTitle"] = c.JobTitle, ["basicSalary"] = basic, ["totalSalary"] = total,
                        };
                    }).ToList();
                },
            },
            new DatasetDef
            {
                Key = "leaves",
                Fields = new()
                {
                    new("code", FieldType.Text), new("name", FieldType.Text), new("department", FieldType.Text), new("leaveType", FieldType.Text),
                    new("fromDate", FieldType.Date), new("toDate", FieldType.Date), new("days", FieldType.Number),
                    new("status", FieldType.Enum, new[] { "Pending", "Approved", "Rejected", "Cancelled" }), new("requestedAt", FieldType.Date),
                },
                DateField = "fromDate",
                Load = async (w, from, to) =>
                {
                    var facts = (await w.FactsAsync()).ToDictionary(f => f.UserId);
                    var q = w.Db.LeaveRequests!.AsNoTracking();
                    if (from != null) q = q.Where(l => l.ToDate >= from);
                    if (to != null) q = q.Where(l => l.FromDate <= to);
                    var rows = await q.Select(l => new
                    {
                        l.UserId, Type = l.LeaveType.Name, l.FromDate, l.ToDate, l.DeductedDays, l.Status, l.CreatedAt, l.IsCanceled,
                    }).ToListAsync();
                    return rows.Select(l =>
                    {
                        facts.TryGetValue(l.UserId, out var f);
                        return new Dictionary<string, object?>
                        {
                            ["code"] = f?.Code, ["name"] = f?.Name, ["department"] = f?.DepartmentName, ["leaveType"] = l.Type, ["fromDate"] = l.FromDate,
                            ["toDate"] = l.ToDate, ["days"] = l.DeductedDays > 0 ? l.DeductedDays : (int)(l.ToDate.Date - l.FromDate.Date).TotalDays + 1,
                            ["status"] = l.IsCanceled == true ? "Cancelled" : l.Status.ToString(), ["requestedAt"] = l.CreatedAt,
                        };
                    }).ToList();
                },
            },
            new DatasetDef
            {
                Key = "training",
                Fields = new()
                {
                    new("code", FieldType.Text), new("name", FieldType.Text), new("department", FieldType.Text), new("title", FieldType.Text),
                    new("provider", FieldType.Text), new("completedOn", FieldType.Date), new("hours", FieldType.Number), new("score", FieldType.Number),
                    new("expiresOn", FieldType.Date),
                },
                DateField = "completedOn",
                Load = async (w, from, to) =>
                {
                    var facts = (await w.FactsAsync()).ToDictionary(f => f.UserId);
                    var q = w.Db.LearningRecords.AsNoTracking();
                    if (from != null) q = q.Where(r => r.CompletedOn >= from);
                    if (to != null) q = q.Where(r => r.CompletedOn <= to);
                    var rows = await q.ToListAsync();
                    return rows.Select(r =>
                    {
                        facts.TryGetValue(r.UserId, out var f);
                        return new Dictionary<string, object?>
                        {
                            ["code"] = f?.Code, ["name"] = f?.Name, ["department"] = f?.DepartmentName, ["title"] = r.Title, ["provider"] = r.Provider,
                            ["completedOn"] = r.CompletedOn, ["hours"] = r.Hours, ["score"] = r.Score, ["expiresOn"] = r.ExpiresOn,
                        };
                    }).ToList();
                },
            },
            new DatasetDef
            {
                Key = "penalties",
                Fields = new()
                {
                    new("code", FieldType.Text), new("name", FieldType.Text), new("department", FieldType.Text), new("penaltyNumber", FieldType.Text),
                    new("violation", FieldType.Text), new("penaltyType", FieldType.Enum, Enum.GetNames<PenaltyType>()), new("occurrence", FieldType.Number),
                    new("amount", FieldType.Money), new("effectiveDate", FieldType.Date), new("status", FieldType.Enum, Enum.GetNames<PenaltyStatus>()),
                },
                DateField = "effectiveDate",
                Load = async (w, from, to) =>
                {
                    var facts = (await w.FactsAsync()).ToDictionary(f => f.UserId);
                    var q = w.Db.ErPenalties.AsNoTracking();
                    if (from != null) q = q.Where(p => p.EffectiveDate >= from);
                    if (to != null) q = q.Where(p => p.EffectiveDate <= to);
                    var rows = await q.Select(p => new
                    {
                        p.UserId, p.PenaltyNumber, Violation = p.Violation != null ? p.Violation.Name : null, p.PenaltyType, p.Occurrence,
                        p.DeductionAmount, p.EffectiveDate, p.Status,
                    }).ToListAsync();
                    return rows.Select(p =>
                    {
                        facts.TryGetValue(p.UserId, out var f);
                        return new Dictionary<string, object?>
                        {
                            ["code"] = f?.Code, ["name"] = f?.Name, ["department"] = f?.DepartmentName, ["penaltyNumber"] = p.PenaltyNumber,
                            ["violation"] = p.Violation, ["penaltyType"] = p.PenaltyType.ToString(), ["occurrence"] = p.Occurrence, ["amount"] = p.DeductionAmount,
                            ["effectiveDate"] = p.EffectiveDate, ["status"] = p.Status.ToString(),
                        };
                    }).ToList();
                },
            },
            new DatasetDef
            {
                Key = "applications",
                Fields = new()
                {
                    new("applicationNumber", FieldType.Text), new("candidate", FieldType.Text), new("opening", FieldType.Text), new("department", FieldType.Text),
                    new("source", FieldType.Enum, Enum.GetNames<LoqaHR.Access.Enum.CandidateSource>()), new("stage", FieldType.Enum, Enum.GetNames<LoqaHR.Access.Enum.ApplicationStage>()), new("appliedAt", FieldType.Date), new("stageChangedAt", FieldType.Date),
                },
                DateField = "appliedAt",
                Load = async (w, from, to) =>
                {
                    var depts = await w.Db.Departments.AsNoTracking().ToDictionaryAsync(d => d.Code, d => d.Name);
                    var q = w.Db.JobApplications.AsNoTracking();
                    if (from != null) q = q.Where(a => a.AppliedAt >= from);
                    if (to != null) q = q.Where(a => a.AppliedAt <= to);
                    var rows = await q.Select(a => new
                    {
                        a.ApplicationNumber, Candidate = a.Candidate!.FullName, Opening = a.JobOpening!.Title, Dept = a.JobOpening.DepartmentCode,
                        a.Source, a.Stage, a.AppliedAt, a.StageChangedAt,
                    }).ToListAsync();
                    return rows.Select(a => new Dictionary<string, object?>
                    {
                        ["applicationNumber"] = a.ApplicationNumber, ["candidate"] = a.Candidate, ["opening"] = a.Opening,
                        ["department"] = a.Dept != null && depts.TryGetValue(a.Dept, out var dn) ? dn : a.Dept, ["source"] = a.Source.ToString(), ["stage"] = a.Stage.ToString(),
                        ["appliedAt"] = a.AppliedAt, ["stageChangedAt"] = a.StageChangedAt,
                    }).ToList();
                },
            },
        };

        public static DatasetDef? Get(string? key) => All.FirstOrDefault(d => string.Equals(d.Key, key, StringComparison.OrdinalIgnoreCase));
    }
}
