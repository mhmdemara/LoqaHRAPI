namespace LoqaHR.ERPIntegration.Model
{
    /// <summary>
    /// One payroll transaction document for D365 (MSTPayrollTransactionsHeader + lines), sent to
    /// MZYSelfService/MZYPayrollTransactionService/CreatePayrollTransaction.
    /// </summary>
    public class ERPPayrollTransactionRequest
    {
        /// <summary>Makes the call retry-safe: D365 returns the existing document for a reference it already has.</summary>
        public string? ExternalReference { get; set; }

        /// <summary>D365 transaction type (MZYPayTransSetUp.PayCodeId).</summary>
        public string TransactionType { get; set; } = string.Empty;

        public DateTime TransDate { get; set; }
        public int Month { get; set; }
        public int Year { get; set; }
        public string? Notes { get; set; }
        public bool Activate { get; set; }
        public List<ERPPayrollTransactionLine> Lines { get; set; } = new();
    }

    public class ERPPayrollTransactionLine
    {
        /// <summary>D365 personnel number.</summary>
        public string WorkerCode { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string? Notes { get; set; }
        public string? Memo { get; set; }
    }

    /// <summary>D365 MZYPayrollTransResponse.</summary>
    public class ERPPayrollTransactionResult
    {
        public bool IsSuccess { get; set; }
        public bool IsDuplicate { get; set; }
        public string? Message { get; set; }
        public string? TransactionCodeId { get; set; }
        public bool IsActive { get; set; }
        public int LinesCount { get; set; }
        public decimal TotalAmount { get; set; }
        public List<string> Errors { get; set; } = new();

        /// <summary>The message and the errors in one text (for the screen / the line).</summary>
        public string Describe() =>
            string.Join(" | ", new[] { Message }.Concat(Errors).Where(s => !string.IsNullOrWhiteSpace(s)).Distinct());
    }
}
