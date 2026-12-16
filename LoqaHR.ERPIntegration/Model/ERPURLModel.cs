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

        /// <summary>Approved loan requests (idempotent by RequestID).</summary>
        public const string CreateLoanRequest = $"{SelfServiceAPI}CreateLoanRequest";

        /// <summary>Fixed assets: apply approved edits, read assets / major types.</summary>
        public const string AssetAPI = "MZYSelfService/MZYAssetIntegrationService/";
        public const string UpdateAsset = $"{AssetAPI}UpdateAsset";
        public const string GetAssetsInfo = $"{AssetAPI}GetAssetsInfo";
        public const string GetAssetMajorTypes = $"{AssetAPI}GetAssetMajorTypes";

        //   public const string CreateVacation = "MZY_ProductionSRVSGRP/MZY_ProductionSRVC/CreateVacation";


    }
}
