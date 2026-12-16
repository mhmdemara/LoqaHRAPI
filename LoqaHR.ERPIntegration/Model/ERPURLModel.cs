using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LoqaHR.ERPIntegration.Model
{
    public class ERPURLModel
    {
        public const string SelfServiceAPI = "MZYSelfService/MZYEmployeeSelfService/";
        public const string GetWorkers = $"{SelfServiceAPI}GetWorkers";
        public const string GetLoans = $"{SelfServiceAPI}GetLoans";

        public const string CreateEOSRequest = $"{SelfServiceAPI}CreateEOSRequest";
        public const string CreateLetterRequest = $"{SelfServiceAPI}CreateLetterRequest";

        public const string CreateVacation = $"{SelfServiceAPI}CreateVacation";

        public const string CreateBankInstallation = $"{SelfServiceAPI}CreateBankInstallation";
        

        public const string CreateClearanceRequest = $"{SelfServiceAPI}CreateClearanceRequest";

        public const string CreateSalaryLetterRequest = $"{SelfServiceAPI}CreateSalaryLetterRequest";

        public const string CreateExitVisaRequest = $"{SelfServiceAPI}CreateExitVisaRequest";
        public const string CreateAttendanceHistory = $"{SelfServiceAPI}CreateAttendanceHistory";

        public const string CreateBusinessTrip = $"{SelfServiceAPI}CreateBusinessTrip";

        public const string GetWokflowApprovers = $"{SelfServiceAPI}GetWokflowApprovers";

        public const string GetWorkerDimensionData = $"{SelfServiceAPI}GetWorkerDimensionData";


        public const string GetAttendanceHistory = $"{SelfServiceAPI}GetAttendanceHistory";

        /// <summary>Payroll transactions (MSTPayrollTransactionsHeader + lines) in D365.</summary>
        public const string PayrollTransactionAPI = "MZYSelfService/MZYPayrollTransactionService/";
        public const string CreatePayrollTransaction = $"{PayrollTransactionAPI}CreatePayrollTransaction";

        //   public const string CreateVacation = "MZY_ProductionSRVSGRP/MZY_ProductionSRVC/CreateVacation";


    }
}
