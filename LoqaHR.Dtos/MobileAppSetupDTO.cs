namespace LoqaHR.Dtos.Visit
{
    public class MobileAppSetupDTO
    {
        public int? ClientId { get; set; }

        public bool ShowLeave { get; set; }

        public bool ShowReentryVisa { get; set; }
        public bool ShowClearance { get; set; }
        public bool ShowLoan { get; set; }
        public bool ShowResign { get; set; }
        public bool ShowTraining { get; set; }
        public bool ShowTravel { get; set; }
        public bool ShowPermission { get; set; }
        public bool ShowClients { get; set; }
        public bool ShowExpenses { get; set; }
        public bool ShowTransfer { get; set; }

        
        public bool ShowRecipt { get; set; }
        public bool ShowPendingWorkflow { get; set; }

        public bool ShowBankInstallation { get; set; }
        public bool ShowAttendanceHistory { get; set; }
        public bool ShowTodoList { get; set; }

    }
}
