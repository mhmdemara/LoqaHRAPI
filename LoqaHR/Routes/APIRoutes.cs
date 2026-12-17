namespace LoqaHRAPI.Routes
{
    public class APIRoutes
    {
        public const string Prefix = "api";

        public const string Version = "v1";

        public const string BaseAPI = Prefix + "/" + Version + "/";
        public partial class Settings
        {
            private const string NewBase = BaseAPI + "settings/";

            public const string GetAppSettings = NewBase + "getAppSettings";
            public const string GetAzureConfig = NewBase + "getAzureConfig";

            public const string GetBasicSettings = NewBase + "getBasicSettings";
            public const string GetMobileAppSettings = NewBase + "getMobileAppSettings";
            public const string GetDashboardSettings = NewBase + "getDashboardSettings";
            public const string GetPaypalSettings = NewBase + "GetPaypalSettings";
        }

        public partial class Chat
        {
            private const string NewBase = BaseAPI + "chat/";

            public const string PostChat = NewBase + "postChat";

            public const string GetChats = NewBase + "getChats";
        }


        public partial class Visit
        {
            private const string NewBase = BaseAPI + "visit/";

            public const string Create = NewBase + "create";

            public const string Delete = NewBase + "delete";

            public const string GetAll = NewBase + "getAll";
        }

        public partial class SignBoard
        {
            private const string NewBase = BaseAPI + "signBoard/";

            public const string CreateRequest = NewBase + "createRequest";

            public const string DeleteRequest = NewBase + "deleteRequest";

            public const string GetRequests = NewBase + "getRequests";
        }

        public partial class LeaveJours
        {
            private const string NewBase = BaseAPI + "leaveJours/";

            public const string GetRecs = NewBase + "getRecs";

            public const string GetRecById = NewBase + "getRecById";

            public const string CreateRec = NewBase + "createRec";

            public const string DeleteRec = NewBase + "deleteRec";

            public const string UpdateRec = NewBase + "updateRec";


            public const string PostRec = NewBase + "postRec";
        }

        public partial class Leave
        {
            private const string NewBase = BaseAPI + "Leave/";
            public const string GetLeaveRequests = NewBase + "getLeaveRequests";
            public const string GetLeaveByManager = NewBase + "getLeaveByManager";

            
            public const string GetAllLeaveRequests = NewBase + "getAllLeaveRequests";

            public const string GetVacationBalance = NewBase + "getVacationBalance";

            public const string GetActiveLeaveERP = NewBase + "getActiveLeaveERP";
            
            public const string GetLeaveTypes = NewBase + "getLeaveTypes";
            public const string CreateLeave = NewBase + "createLeave";
            public const string UpdateDeductedDays = NewBase + "UpdateDeductedDays";

            public const string CreateLeaveWithAttach = NewBase + "CreateLeaveWithAttach";
            
            public const string CreateLeaveRequest = NewBase + "createLeaveRequest";
            public const string LeaveAdjustment = NewBase + "createLeaveAdjustment";
            public const string UploadLeaveDocument = NewBase + "uploadLeaveDocument";
            public const string GetActiveRequests = NewBase + "getActiveRequests";
            public const string GetByID = NewBase + "getbyid";
            public const string GetLeaves = NewBase + "getLeaves";
            public const string DeleteLeaveRequest = NewBase + "deleteLeaveRequest";

            public const string CancelLeaveRequest = NewBase + "CancelLeaveRequest";
        }

        public partial class WorkerSkills
        {

            private const string NewBase = BaseAPI + "WorkerSkills/";
            public const string GetWorkerSkills = NewBase + "getWorkerSkills";
            public const string GetSkills = NewBase + "getSkills";
            public const string GetRatingLevel = NewBase + "getRatingLevel";
            public const string CreateWorkerSkills = NewBase + "createWorkerSkills";
            public const string UpdateWorkerSkills = NewBase + "updateWorkerSkills";
            public const string DeleteWorkerSkills = NewBase + "deleteWorkerSkills";
        }

        public partial class WorkerCourses
        {
            private const string NewBase = BaseAPI + "WorkerCourses/";
            public const string GetCourses = NewBase + "getCourses";
            public const string GetWorkerCourses = NewBase + "getWorkerCourses";
            public const string CreateCourses = NewBase + "createCourses";
            public const string UpdateCourses = NewBase + "updateCourses";
            public const string DeleteCourses = NewBase + "deleteCourses";
        }
        public partial class WorkerEducation
        {
            private const string NewBase = BaseAPI + "WorkerEducation/";
            public const string GetEducationLevel = NewBase + "getEducationLevel";
            public const string GetWorkerEducation = NewBase + "getWorkerEducation";
            public const string CreateWorkerEducation = NewBase + "createWorkerEducation";
            public const string UpdateWorkerEducation = NewBase + "updateWorkerEducation";
            public const string DeleteWorkerEducation = NewBase + "deleteWorkerEducation";
        }

        public partial class WorkerCertificate
        {

            private const string NewBase = BaseAPI + "WorkerCertificate/";
            public const string GetCertificateType = NewBase + "getCertificateType";
            public const string GetWorkerCertificate = NewBase + "getWorkerCertificate";
            public const string CreateWorkerCertificate = NewBase + "createWorkerCertificate";
            public const string UpdateWorkerCertificate = NewBase + "updateWorkerCertificate";
            public const string DeleteWorkerCertificate = NewBase + "deleteWorkerCertificate";
        }

        public partial class WorkerExperience
        {
            private const string NewBase = BaseAPI + "WorkerExperience/";
            public const string GetWorkerExperience = NewBase + "getWorkerExperience";
            public const string CreateWorkerExperience = NewBase + "createWorkerExperience";
            public const string UpdateWorkerExperience = NewBase + "updateWorkerExperience";
            public const string DeleteWorkerExperience = NewBase + "deleteWorkerExperience";
        }

        public partial class Review
        {
            private const string NewBase = BaseAPI + "Review/";
            public const string GetSalaryList = NewBase + "GetSalaryList";
            public const string GetSalaryDetails = NewBase + "GetSalaryDetails";
            public const string GetEOSBalance = NewBase + "GetEOSBalance";
            public const string GetVacationBalance = NewBase + "GetVacationBalance";

            public const string MainDashboard = NewBase + "MainDashboard";

            public const string Announcement = NewBase + "Announcement";
        }

        public partial class Announcement
        {
            private const string NewBase = BaseAPI + "Announcement/";
            public const string ActiveAnnouncement = NewBase + "ActiveAnnouncement";
            public const string CreateNew = NewBase + "create";
        }
        public partial class Loan
        {
            private const string NewBase = BaseAPI + "Loan/";
            public const string GetLoanTypes = NewBase + "getLoanTypes";
            public const string GetRequestById = NewBase + "GetById/{Id}";
            public const string CreateLoanRequest = NewBase + "createLoanRequest";
            public const string GetLoanRequests = NewBase + "getLoanRequests";
            public const string DeleteLoanRequest = NewBase + "deleteLoanRequest";
        }

        public partial class Permission
        {
            private const string NewBase = BaseAPI + "Permission/";
            public const string GetPermissionRequests = NewBase + "getPermissionRequests";
            public const string GetByIdForAdmin = NewBase + "GetByIdForAdmin/{Id}";
            public const string GetRequestById = NewBase + "GetById/{Id}";
            public const string GetAllExcuseRequests = NewBase + "getAllExcuseRequests";
            public const string GetPermissionTypes = NewBase + "getPermissionTypes";
            public const string CreatePermissionRequest = NewBase + "createPermissionRequest";
            public const string UpdatePermissionRequest = NewBase + "UpdatePermissionRequest";
            public const string DeletePermissionRequest = NewBase + "deletePermissionRequest";
        }

        public partial class Resignation
        {
            private const string NewBase = BaseAPI + "Resignation/";

            public const string getAllResignationRequests = NewBase + "getAllResignationRequests";
            public const string GetRequestById = NewBase + "GetById/{Id}";

            public const string GetRequestByUser = NewBase + "GetByUser/{id}";
            public const string GetResignationTypes = NewBase + "getResignationTypes";
            public const string CreateResignationRequest = NewBase + "createResignationRequest";
            public const string UpdateResignationRequest = NewBase + "UpdateResignationRequest";
            public const string GetResignationRequests = NewBase + "getResignationRequests";
            public const string DeleteResignationRequest = NewBase + "deleteResignationRequest";
        }

        public partial class Travel
        {
            private const string NewBase = BaseAPI + "Travel/";
            public const string GetAllTravelRequests = NewBase + "getAllTravelRequests";
            public const string GetERPTravelRequests = NewBase + "GetERPTravelRequests";

            
            public const string GetRequestById = NewBase + "GetById/{Id}";
            public const string GetTravelRequests = NewBase + "getTravelRequests";
            public const string GetTravelTypes = NewBase + "getTravelTypes";
            public const string CreateTravelRequest = NewBase + "createTravelRequest";
            public const string UpdateTravelRequest = NewBase + "UpdateTravelRequest";
            public const string GetById = NewBase + "GetById/{id}";
            public const string DeleteTravelRequest = NewBase + "deleteTravelRequest";
        }
        public partial class Training
        {
            private const string NewBase = BaseAPI + "Training/";
            public const string GetAllTrainingRequests = NewBase + "getAllTrainingRequests";
            public const string GetRequestById = NewBase + "GetById/{Id}";
            public const string GetTrainingTypes = NewBase + "getTrainingTypes";
            public const string CreateTrainingRequest = NewBase + "createTrainingRequest";
            public const string UpdateTrainingRequest = NewBase + "UpdateTrainingRequest";
            public const string GetTrainingRequests = NewBase + "getTrainingRequests";
            public const string DeleteTrainingRequest = NewBase + "deleteTrainingRequest";
        }


        public partial class ExitVisaRoute
        {
            private const string NewBase = BaseAPI + "ExitVisa/";
            public const string GetAllVisaRequests = NewBase + "getAllVisaRequests";

            public const string GetRequestById = NewBase + "GetById/{Id}";
            
            public const string CreateVisaRequest = NewBase + "createVisaRequest";
            public const string UpdateVisaRequest = NewBase + "UpdateVisaRequest";
            public const string GetVisaRequests = NewBase + "getVisaRequests";
            public const string DeleteVisaRequest = NewBase + "deleteVisaRequest";
        }

        public partial class AssetRoute
        {
            private const string NewBase = BaseAPI + "Asset/";
            public const string GetAll = NewBase + "GetAll";

            public const string GetRequestById = NewBase + "GetById/{Id}";

            public const string CreateFromERP = NewBase + "createFromERP";

            /// <summary>POST: correct the asset's values (admin / ITSupport); saved directly, flagged and sent to D365.</summary>
            public const string Update = NewBase + "update";
            public const string Branches = NewBase + "branches";
            /// <summary>GET ?approverEmail= : assets (new / branch changed) waiting for that approver.</summary>
            public const string PendingApproval = NewBase + "pendingApproval";
            public const string Classifications = NewBase + "classifications";
            public const string SyncFromErp = NewBase + "syncFromErp";
        }

        /// <summary>D365 outbox (approved requests / edited assets waiting to be sent).</summary>
        public partial class ErpSyncRoute
        {
            private const string NewBase = BaseAPI + "ErpSync/";
            public const string GetAll = NewBase + "GetAll";
            public const string Summary = NewBase + "summary";
            public const string Retry = NewBase + "retry/{id}";
            public const string Skip = NewBase + "skip/{id}";
            public const string Enqueue = NewBase + "enqueue";
            public const string RunNow = NewBase + "runNow";
        }


        public partial class EmployeeRoute
        {
            private const string NewBase = BaseAPI + "Employee/";

            public const string GetAll = NewBase + "getall";
            public const string GetDropDownList = NewBase + "getDropDownList";
            
            public const string GetMyTeam = NewBase + "GetMyTeam";
            public const string UpdateUserRoles = NewBase + "updateUserRoles";

            public const string GetUserRoles = NewBase + "getUserRoles/{UserId}";

            public const string SendDataEmail = NewBase + "SendDataEmail";
            public const string UpdateProfile = NewBase + "UpdateProfile";

            
            public const string GetByID = NewBase + "getbyid";
            public const string CreateNew = NewBase + "create";
            public const string CreateFromERP = NewBase + "createFromERP";
            public const string Update = NewBase + "Update";
            public const string UpdateUserManager = NewBase + "UpdateUserManager";

            public const string UpdateUserData = NewBase + "UpdateUserData";
            

            public const string Delete = NewBase + "delete";
            public const string Block = NewBase + "block";
            public const string GetLocations = NewBase + "getLocations";
            public const string Details = NewBase + "Details";
            public const string GetManagers = NewBase + "getManagers";
            
        }

        public partial class PermissionTypeRoute
        {
            private const string NewBase = BaseAPI + "PermissionType/";

            public const string GetAll = NewBase + "getall";
            public const string GetByID = NewBase + "getbyid";
            public const string CreateNew = NewBase + "create";
            public const string Update = NewBase + "Update";
            public const string Delete = NewBase + "delete";

        }

        public partial class LeaveTypeRoute
        {
            private const string NewBase = BaseAPI + "LeaveType/";

            public const string GetAll = NewBase + "getall";
            public const string GetByID = NewBase + "getbyid";
            public const string CreateNew = NewBase + "create";
            public const string Update = NewBase + "update";
            public const string Delete = NewBase + "delete";
        }

        public partial class TravelTypeRoute
        {
            private const string NewBase = BaseAPI + "TravelType/";

            public const string GetAll = NewBase + "getall";
            public const string GetByID = NewBase + "getbyid";
            public const string CreateNew = NewBase + "create";
            public const string Update = NewBase + "update";
            public const string Delete = NewBase + "delete";
        }

        public partial class TrainingTypeRoute
        {
            private const string NewBase = BaseAPI + "TrainingType/";

            public const string GetAll = NewBase + "getall";
            public const string GetByID = NewBase + "getbyid";
            public const string CreateNew = NewBase + "create";
            public const string Update = NewBase + "update";
            public const string Delete = NewBase + "delete";
        }

        public partial class ResignationTypeRoute
        {
            private const string NewBase = BaseAPI + "ResignationType/";

            public const string GetAll = NewBase + "getall";
            public const string GetByID = NewBase + "getbyid";
            public const string CreateNew = NewBase + "create";
            public const string Update = NewBase + "update";
            public const string Delete = NewBase + "delete";
        }

        public partial class LoanTypeRoute
        {
            private const string NewBase = BaseAPI + "LoanType/";

            public const string GetAll = NewBase + "getall";
            public const string GetByID = NewBase + "getbyid";
            public const string CreateNew = NewBase + "create";
            public const string Update = NewBase + "update";
            public const string Delete = NewBase + "delete";
        }

        public partial class ExpenseTypeRoute
        {
            private const string NewBase = BaseAPI + "ExpenseType/";

            public const string GetAll = NewBase + "getall";
            public const string GetByID = NewBase + "getbyid";
            public const string CreateNew = NewBase + "create";
            public const string Update = NewBase + "update";
            public const string Delete = NewBase + "delete";
        }

        public partial class TimeKeeperRoute
        {
            private const string NewBase = BaseAPI + "TimeKeeper/";

            public const string GetAll = NewBase + "getall";
            public const string GetByID = NewBase + "getbyid";
            public const string CreateNew = NewBase + "create";
            public const string Update = NewBase + "Update";
            public const string Delete = NewBase + "delete";

        }

        public partial class EmploymentCertificateRoute
        {
            private const string NewBase = BaseAPI + "EmploymentCertificate/";

            public const string GetAll = NewBase + "getall";
            public const string GetAllByAdmin = NewBase + "GetAllByAdmin";
            
            public const string GetPendding= NewBase + "getPendding";
            

            public const string SendToERP = NewBase + "sendToERP";
            
            public const string GetLetterType = NewBase + "getlettertype";
            public const string GetByID = NewBase + "getbyid";
            public const string CreateNew = NewBase + "create";
            public const string Update = NewBase + "Update";
            public const string Delete = NewBase + "delete";

        }
        public partial class MobileAppSetupRoute
        {
            private const string NewBase = BaseAPI + "MobileAppSetup/";

            public const string GetAll = NewBase + "getall";
            public const string GetByID = NewBase + "getbyid";
            public const string CreateNew = NewBase + "create";
            public const string Update = NewBase + "Update";
            public const string Delete = NewBase + "delete";

        }
        public partial class TeamsRoute
        {
            private const string NewBase = BaseAPI + "Teams/";

            public const string GetAll = NewBase + "getall";
            public const string GetByID = NewBase + "getbyid";
            public const string CreateNew = NewBase + "create";
            public const string Update = NewBase + "Update";
            public const string Delete = NewBase + "delete";
            public const string GetChat = NewBase + "getChat";
            public const string SendMessage = NewBase + "sendMessage";
            public const string GetUsersAjax = NewBase + "getUsersAjax";
            public const string GetChatDataAjax = NewBase + "getChatDataAjax";

        }

        public partial class Clearance
        {
            private const string NewBase = BaseAPI + "Clearance/";
            public const string GetAllClearanceRequests = NewBase + "getAllClearanceRequests";
            public const string GetAllRequestsERP = NewBase + "getAllRequestsERP";
            
            public const string GetRequestById = NewBase + "GetById/{Id}";
            public const string CreateClearanceRequest = NewBase + "createClearanceRequest";
            public const string UpdateClearanceRequest = NewBase + "UpdateClearanceRequest";
            public const string GetClearanceRequests = NewBase + "getClearanceRequests";
            public const string DeleteClearanceRequest = NewBase + "deleteClearanceRequest";
        }

        public partial class Todo
        {
            private const string NewBase = BaseAPI + "Todo/";
            public const string CreateRequest = NewBase + "create";
            public const string UpdateRequest = NewBase + "Update";
            public const string UpdateStatus = NewBase + "UpdateStatus";
            public const string GetRequests = NewBase + "get";
            public const string DeleteRequest = NewBase + "delete";
        }

        public partial class Calendar
        {
            private const string NewBase = BaseAPI + "Calendar/";
            public const string GetRequests = NewBase + "get";
            public const string GetTeamSchedule = NewBase + "GetTeamSchedule";
            public const string GetByTeamManager = NewBase + "GetByTeamManager";

            public const string GetRequestByID = NewBase + "getByID";
            public const string CreateRequest = NewBase + "create";
            public const string UpdateRequest = NewBase + "Update";
            public const string DeleteRequest = NewBase + "delete";
        }
        public partial class BankInstallation
        {
            private const string NewBase = BaseAPI + "BankInstallation/";
            public const string GetRequests = NewBase + "get";
            public const string GetRequestById = NewBase + "GetById/{Id}";
            public const string GetAllRequests = NewBase + "getAll";
            public const string GetERPBankInstallation = NewBase + "GetERPBankInstallation";

            
            public const string CreateRequest = NewBase + "create";
            public const string UpdateRequest = NewBase + "Update";
            public const string DeleteRequest = NewBase + "delete";
        }
        public partial class WorkerBank
        {
            private const string NewBase = BaseAPI + "WorkerBank/";
            public const string CreateRequest = NewBase + "create";
            public const string CreateBankFromERP = NewBase + "createFromERP";
            
            public const string UpdateRequest = NewBase + "Update";
            public const string GetRequests = NewBase + "get";
            public const string DeleteRequest = NewBase + "delete";
        }

        public partial class TransferWorker
        {
            private const string NewBase = BaseAPI + "TransferWorker/";
            public const string GetRequests = NewBase + "get";
            public const string GetAll = NewBase + "getAll";
            public const string CreateRequest = NewBase + "create";

            public const string GetRequestById = NewBase + "GetById/{Id}";
            public const string GetCurrentUser = NewBase + "getCurrentUser/{UserID}";
            public const string UpdateRequest = NewBase + "Update";
            public const string DeleteRequest = NewBase + "delete";
        }

        public partial class Salary
        {
            private const string NewBase = BaseAPI + "Salary/";

            public const string GetAll = NewBase + "get";
            public const string GetById = NewBase + "GetById/{id}";
            public const string GetUserSalaries = NewBase + "GetUserSalaries";
            public const string CreateRequest = NewBase + "create";

            public const string SalaryCertificate = NewBase + "salaryCertificate";

            public const string GetSalaryReport = NewBase + "getSalaryReport";
            

            public const string UpdateRequest = NewBase + "Update";
            
            public const string DeleteRequest = NewBase + "delete";
        }

        public partial class Tenant
        {
            private const string NewBase = BaseAPI + "Tenant/";

            public const string Get = NewBase + "get";

            public const string CreateDefualtData = NewBase + "createDefualtData";

            
        }
        public partial class Relatives
        {
            private const string NewBase = BaseAPI + "Relatives/";
            public const string CreateRequest = NewBase + "createRequest";
            public const string UpdateRequest = NewBase + "UpdateRequest";
            public const string GetRequests = NewBase + "getRequests";
            public const string DeleteRequest = NewBase + "deleteRequest";
        }

        public partial class Expense
        {
            private const string NewBase = BaseAPI + "expense/";

            public const string GetExpenseTypes = NewBase + "getExpenseTypes";
            public const string GetExpenseRequests = NewBase + "getExpenseRequests";
            public const string GetAll = NewBase + "GetAll";
            public const string GetRequestById = NewBase + "GetById/{Id}";
            public const string CreateExpenseRequest = NewBase + "createExpenseRequest";
            public const string UploadExpenseDocument = NewBase + "uploadExpenseDocument";
            public const string DeleteExpenseRequest = NewBase + "deleteExpenseRequest";
        }

        public partial class Client
        {
            public const string NewBase = BaseAPI + "client/";

            public const string GetAll = NewBase + "getAllClients";
            public const string GetById = NewBase + "getClientById";
            public const string Create = NewBase + "create";
            public const string Update = NewBase + "update";
            public const string Delete = NewBase + "delete";
        }

        public partial class Import
        {
            public const string NewBase = BaseAPI + "Import/";

            public const string ImportData = NewBase + "importData";
        }

        public class Blogs
        {
            public const string NewBase = BaseAPI + "blogs/";
            public const string GetAll = NewBase + "GetAll";
            public const string GetAllActive = NewBase + "getAllActive";
            public const string CreateNew = NewBase + "CreateNew";
            public const string GetByID = NewBase + "GetByID";
            public const string UpdateRec = NewBase + "UpdateRec";
            public const string DeleteRec = NewBase + "DeleteRec";


        }
        public class Auth
        {
            public const string NewBase = BaseAPI + "auth/";
            public const string Login = NewBase + "login";
            public const string ForgotPassword = NewBase + "forgotPassword";
            public const string CheckUsername = NewBase + "checkUsername";
            public const string CheckEmail = NewBase + "checkEmail";
            public const string Receive = NewBase + "receive";
            public const string CheckPhoneNumber = NewBase + "checkPhoneNumber";
            public const string VerifyOtp = NewBase + "verifyOtp";
            public const string ResetPassword = NewBase + "resetPassword";
            public const string ChangePassword = NewBase + "changePassword";
            public const string UploadUserProfile = NewBase + "uploadUserProfile";

            public const string DisableAccount = NewBase + "DisableAccount";
            public const string DeleteAccount = NewBase + "DeleteAccount";
            
            public const string RefreshToken = NewBase + "refreshToken";
            public const string LogOut = NewBase + "logout";


        }

        public static class Attendance
        {
            private const string NewBase = BaseAPI + "attendance/";

            public const string StatusCheckingForDevice = NewBase + "checkStatus/{DeviceId}";

            public const string StatusChecking = NewBase + "checkStatus";
            public const string AttendanceReport = NewBase + "AttendanceReport";
            
            public const string GetLocationName = NewBase + "getLocationName";

            public const string StatusUpdate = NewBase + "statusUpdate";

            public const string ExportToExcel = NewBase + "ExportToExcel";
            public const string AbsenceNotification = NewBase + "AbsenceNotification";
            public const string GetMyTeamHistory = NewBase + "GetMyTeamHistory";

            
            public const string GetAttendanceHistory = NewBase + "getAttendanceHistory";

            public const string GetAllAttendanceHistory = NewBase + "getAllAttendanceHistory";
            public const string GetAllAttendanceTracker = NewBase + "GetAllAttendanceTracker";

            public const string AttendanceDailyReport = NewBase + "AttendanceDailyReport";

            public const string MyTeamAttendanceReport = NewBase + "MyTeamAttendanceReport";
            /// <summary>Same as MyTeamAttendanceReport (the name the mobile app calls).</summary>
            public const string MyTeamAttendance = NewBase + "MyTeamAttendance";

            public const string AttendanceDailyManagerReport = NewBase + "AttendanceDailyManagerReport";
            



            public const string GetTrackerHistory = NewBase + "getTrackerHistory";

            public const string CheckInOut = NewBase + "checkInOut";

            public const string GetSchedule = NewBase + "getSchedule";

            public const string PostProof = NewBase + "postProof";
        }

        public static class Dashboard
        {
            private const string NewBase = BaseAPI + "Dashboard/";
            public const string GetHomeAPI = NewBase + "GetHomeAPI";
            /// <summary>GET ?directOnly= : the manager's team today and its leaves of the next 7 days.</summary>
            public const string MyTeamToday = NewBase + "myTeamToday";
        }
        public static class User
        {
            private const string NewBase = BaseAPI + "Users/";
            public const string GetDashboardData = BaseAPI + "getDashboardData";
            public const string ChangeAppColor = NewBase + "ChangeAppColor";
            public const string GetAllDDL = NewBase + "GetAllUsersDDL";
        }
        public static class Device
        {
            private const string NewBase = BaseAPI + "Device/";
            public const string RegisterDevice = NewBase + "registerDevice";
            public const string checkDevice = NewBase + "checkDevice";
            public const string UpdateDeviceStatus = NewBase + "updateDeviceStatus";
            public const string DeleteByUserID = NewBase + "DeleteByUserID";
            
            public const string MessagingToken = NewBase + "messagingToken";
        }
        public class Seeder
        {
            private const string NewBase = BaseAPI + "Seeder/";
            public const string AddCustomData = NewBase + "addData";
            public const string RemoveCustomData = NewBase + "removeData";

        }
        public class Notification
        {
            private const string NewBase = BaseAPI + "Notification/";
            public const string GetAdminNotifications = NewBase + "GetAdminNotifications";
            public const string AddNotification = NewBase + "addNotification";
            public const string SetasRead = NewBase + "setasRead";
            public const string GetNotifications = NewBase + "getNotifications";
            /// <summary>GET ?pageIndex&pageSize&unreadOnly : newest first; Message = unread count.</summary>
            public const string Inbox = NewBase + "inbox";
            public const string UnreadCount = NewBase + "unreadCount";
            /// <summary>POST { ids: [..] } or { all: true }: only the user's own notifications.</summary>
            public const string MarkRead = NewBase + "markRead";
            public const string GetNotificationDetails = NewBase + "getNotificationDetails";
            public const string CreateRequest = NewBase + "Create";
        }

        public partial class Branch
        {
            private const string NewBase = BaseAPI + "Branch/";
            public const string GetAll = NewBase + "getAllBranches";
            public const string GetAllDDl = NewBase + "getAllBranchesDDL";


            public const string GetBranchUsers = NewBase + "GetBranchUsers/{BranchId}";

            public const string GetUserBranches = NewBase + "GetUserBranches/{UserId}";
            
            public const string GetById = NewBase + "getClientById";
            public const string Create = NewBase + "create";

            public const string UpdateUserBranch = NewBase + "UpdateUserBranch";
            public const string UpdateBranchUsers = NewBase + "UpdateBranchUsers";

            public const string Update = NewBase + "update/{id}";
            public const string Delete = NewBase + "delete";
        }

        

            public partial class BusinessUnit
        {
            private const string NewBase = BaseAPI + "BusinessUnit/";
            public const string GetAll = NewBase + "getAll";
            public const string GetById = NewBase + "getById";
            public const string Create = NewBase + "create";
            public const string Update = NewBase + "update";
            public const string Delete = NewBase + "delete";
        }

        public partial class JobPositionRoute
        {
            private const string NewBase = BaseAPI + "JobPosition/";
            public const string GetAll = NewBase + "getAll";
            public const string Create = NewBase + "create";
            public const string Update = NewBase + "update";
            public const string Delete = NewBase + "delete";
        }

        public partial class HolidayRoute
        {
            private const string NewBase = BaseAPI + "Holiday/";
            public const string GetAll = NewBase + "getAll";
            public const string Create = NewBase + "create";
            public const string Update = NewBase + "update";
            public const string Delete = NewBase + "delete";
        }

        public partial class AttendanceCorrectionRoute
        {
            private const string NewBase = BaseAPI + "AttendanceCorrection/";
            public const string GetMine = NewBase + "getMine";
            public const string GetAll = NewBase + "getAll";
            public const string GetById = NewBase + "getById";
            public const string Create = NewBase + "create";
            public const string Delete = NewBase + "delete";
        }

        public partial class OvertimeRoute
        {
            private const string NewBase = BaseAPI + "Overtime/";
            public const string GetMine = NewBase + "getMine";
            public const string GetAll = NewBase + "getAll";
            public const string GetById = NewBase + "getById";
            public const string Create = NewBase + "create";
            public const string Delete = NewBase + "delete";
        }

        public partial class EmployeeDocumentTypeRoute
        {
            private const string NewBase = BaseAPI + "EmployeeDocumentType/";
            public const string GetAll = NewBase + "getall";
            public const string GetByID = NewBase + "getbyid";
            public const string CreateNew = NewBase + "create";
            public const string Update = NewBase + "update";
            public const string Delete = NewBase + "delete";
        }

        public partial class SalaryCodeRoute
        {
            private const string NewBase = BaseAPI + "SalaryCode/";
            public const string GetAll = NewBase + "getall";
            public const string GetByID = NewBase + "getbyid";
            public const string CreateNew = NewBase + "create";
            public const string Update = NewBase + "update";
            public const string Delete = NewBase + "delete";
        }

        public partial class ProbationCriterionRoute
        {
            private const string NewBase = BaseAPI + "ProbationCriterion/";
            public const string GetAll = NewBase + "getall";
            public const string GetByID = NewBase + "getbyid";
            public const string CreateNew = NewBase + "create";
            public const string Update = NewBase + "update";
            public const string Delete = NewBase + "delete";
        }

        public partial class EmployeeRecordsRoute
        {
            private const string NewBase = BaseAPI + "EmployeeRecords/";
            public const string Documents = NewBase + "documents";
            public const string MyDocuments = NewBase + "myDocuments";
            public const string MissingDocuments = NewBase + "missingDocuments";
            public const string DocumentsSummary = NewBase + "documentsSummary";
            public const string SaveDocument = NewBase + "saveDocument";
            public const string DeleteDocument = NewBase + "deleteDocument";
            public const string UploadDocumentFile = NewBase + "uploadDocumentFile";
            public const string Contracts = NewBase + "contracts";
            public const string MyContracts = NewBase + "myContracts";
            public const string SaveContract = NewBase + "saveContract";
            public const string RenewContract = NewBase + "renewContract";
            public const string ContractsTemplate = NewBase + "contractsTemplate";
            public const string ImportContracts = NewBase + "importContracts";
            public const string EndContract = NewBase + "endContract";
            public const string DeleteContract = NewBase + "deleteContract";
            public const string UploadContractFile = NewBase + "uploadContractFile";
            public const string DownloadFile = NewBase + "file/{fileId}";
        }

        public partial class EmployeeActionRoute
        {
            private const string NewBase = BaseAPI + "EmployeeAction/";
            public const string List = NewBase + "list";
            public const string EmployeeJob = NewBase + "employeeJob";
            public const string Create = NewBase + "create";
            public const string Cancel = NewBase + "cancel";
        }

        public partial class ExitRoute
        {
            private const string NewBase = BaseAPI + "Exit/";
            public const string Leavers = NewBase + "leavers";
            public const string Interviews = NewBase + "interviews";
            public const string MyInterview = NewBase + "myInterview";
            public const string SubmitInterview = NewBase + "submitInterview";
            public const string SkipInterview = NewBase + "skipInterview";
            public const string Handover = NewBase + "handover";
            public const string MyHandover = NewBase + "myHandover";
            public const string SaveHandover = NewBase + "saveHandover";
            public const string SetHandoverStatus = NewBase + "setHandoverStatus";
            public const string DeleteHandover = NewBase + "deleteHandover";
        }

        public partial class ProvisioningRoute
        {
            private const string NewBase = BaseAPI + "Provisioning/";
            public const string Requests = NewBase + "requests";
            public const string MyItems = NewBase + "myItems";
            public const string Create = NewBase + "create";
            public const string Cancel = NewBase + "cancel";
            public const string UpdateItem = NewBase + "updateItem";
        }

        /// <summary>Phase 2 / performance: competency framework, goals, check-ins, PIP, IDP.</summary>
        public partial class PerformanceRoute
        {
            private const string NewBase = BaseAPI + "Performance/";
            public const string People = NewBase + "people";
            // competency framework
            public const string Competencies = NewBase + "competencies";
            public const string SaveCompetencyLevels = NewBase + "saveCompetencyLevels";
            public const string JobProfiles = NewBase + "jobProfiles";
            public const string SaveJobProfile = NewBase + "saveJobProfile";
            public const string EmployeeCompetencies = NewBase + "employeeCompetencies";
            public const string AssessCompetency = NewBase + "assessCompetency";
            // goal cycles and company / department goals
            public const string GoalCycles = NewBase + "goalCycles";
            public const string SaveGoalCycle = NewBase + "saveGoalCycle";
            public const string GoalCycleStatus = NewBase + "goalCycleStatus";
            public const string DeleteGoalCycle = NewBase + "deleteGoalCycle";
            public const string OrgGoals = NewBase + "orgGoals";
            public const string SaveGoal = NewBase + "saveGoal";
            public const string DeleteGoal = NewBase + "deleteGoal";
            // plans
            public const string MyPlan = NewBase + "myPlan";
            public const string Plan = NewBase + "plan";
            public const string PlanOf = NewBase + "planOf";
            public const string TeamPlans = NewBase + "teamPlans";
            public const string SubmitPlan = NewBase + "submitPlan";
            public const string DecidePlan = NewBase + "decidePlan";
            public const string GoalProgress = NewBase + "goalProgress";
            public const string MidReview = NewBase + "midReview";
            public const string SelfRate = NewBase + "selfRate";
            public const string RatePlan = NewBase + "ratePlan";
            public const string Summary = NewBase + "summary";
            // check-ins
            public const string CheckIns = NewBase + "checkIns";
            public const string SaveCheckIn = NewBase + "saveCheckIn";
            public const string DeleteCheckIn = NewBase + "deleteCheckIn";
            public const string AcknowledgeCheckIn = NewBase + "acknowledgeCheckIn";
            // PIP
            public const string Pips = NewBase + "pips";
            public const string MyPips = NewBase + "myPips";
            public const string Pip = NewBase + "pip";
            public const string SavePip = NewBase + "savePip";
            public const string StartPip = NewBase + "startPip";
            public const string AcknowledgePip = NewBase + "acknowledgePip";
            public const string PipReview = NewBase + "pipReview";
            public const string ClosePip = NewBase + "closePip";
            public const string DeletePip = NewBase + "deletePip";
            public const string PipCandidates = NewBase + "pipCandidates";
            // IDP
            public const string MyIdps = NewBase + "myIdps";
            public const string TeamIdps = NewBase + "teamIdps";
            public const string Idp = NewBase + "idp";
            public const string SaveIdp = NewBase + "saveIdp";
            public const string SubmitIdp = NewBase + "submitIdp";
            public const string DecideIdp = NewBase + "decideIdp";
            public const string IdpItemProgress = NewBase + "idpItemProgress";
            public const string CancelIdp = NewBase + "cancelIdp";
            public const string DeleteIdp = NewBase + "deleteIdp";
        }

        /// <summary>Phase 2 / learning &amp; development.</summary>
        public partial class LearningRoute
        {
            private const string NewBase = BaseAPI + "Learning/";
            public const string Categories = NewBase + "categories";
            public const string Courses = NewBase + "courses";
            public const string Course = NewBase + "course";
            public const string SaveCourse = NewBase + "saveCourse";
            public const string DeleteCourse = NewBase + "deleteCourse";
            public const string Sessions = NewBase + "sessions";
            public const string SaveSession = NewBase + "saveSession";
            public const string CancelSession = NewBase + "cancelSession";
            public const string Roster = NewBase + "roster";
            public const string SaveAttendance = NewBase + "saveAttendance";
            public const string RequestEnrollment = NewBase + "requestEnrollment";
            public const string Enroll = NewBase + "enroll";
            public const string CancelEnrollment = NewBase + "cancelEnrollment";
            public const string CompleteSelfPaced = NewBase + "completeSelfPaced";
            public const string Feedback = NewBase + "feedback";
            public const string Enrollments = NewBase + "enrollments";
            public const string MyLearning = NewBase + "myLearning";
            public const string Records = NewBase + "records";
            public const string SaveRecord = NewBase + "saveRecord";
            public const string DeleteRecord = NewBase + "deleteRecord";
            public const string ImportTemplate = NewBase + "importTemplate";
            public const string ImportCompletions = NewBase + "importCompletions";
            public const string ApiCompletions = NewBase + "completions";
            public const string Licenses = NewBase + "licenses";
            public const string Plans = NewBase + "plans";
            public const string SavePlan = NewBase + "savePlan";
            public const string DeletePlan = NewBase + "deletePlan";
            public const string Compliance = NewBase + "compliance";
            public const string TeamMandatory = NewBase + "teamMandatory";
            public const string Summary = NewBase + "summary";
            public const string TrainingNeeds = NewBase + "trainingNeeds";
        }

        /// <summary>Phase 2 / talent management.</summary>
        public partial class TalentRoute
        {
            private const string NewBase = BaseAPI + "Talent/";
            public const string Reviews = NewBase + "reviews";
            public const string SaveReview = NewBase + "saveReview";
            public const string ReviewStatus = NewBase + "reviewStatus";
            public const string DeleteReview = NewBase + "deleteReview";
            public const string Grid = NewBase + "grid";
            public const string ManagerInput = NewBase + "managerInput";
            public const string Calibrate = NewBase + "calibrate";
            public const string KeyTalent = NewBase + "keyTalent";
            public const string Succession = NewBase + "succession";
            public const string SavePosition = NewBase + "savePosition";
            public const string DeletePosition = NewBase + "deletePosition";
            public const string Nominate = NewBase + "nominate";
            public const string ApproveSuccessor = NewBase + "approveSuccessor";
            public const string RemoveSuccessor = NewBase + "removeSuccessor";
            public const string Suggestions = NewBase + "suggestions";
            public const string Paths = NewBase + "paths";
            public const string SavePath = NewBase + "savePath";
            public const string DeletePath = NewBase + "deletePath";
            public const string Career = NewBase + "career";
            public const string Opportunities = NewBase + "opportunities";
            public const string Apply = NewBase + "apply";
            public const string MyApplications = NewBase + "myApplications";
            public const string Withdraw = NewBase + "withdraw";
        }

        /// <summary>Phase 2 / employee relations.</summary>
        public partial class EmployeeRelationsRoute
        {
            private const string NewBase = BaseAPI + "EmployeeRelations/";
            public const string Summary = NewBase + "summary";
            public const string Violations = NewBase + "violations";
            public const string SaveViolation = NewBase + "saveViolation";
            public const string DeleteViolation = NewBase + "deleteViolation";
            public const string LoadDefaults = NewBase + "loadDefaults";
            public const string Templates = NewBase + "templates";
            public const string SaveTemplate = NewBase + "saveTemplate";
            public const string DeleteTemplate = NewBase + "deleteTemplate";
            public const string Cases = NewBase + "cases";
            public const string Case = NewBase + "case";
            public const string Report = NewBase + "report";
            public const string StartInvestigation = NewBase + "startInvestigation";
            public const string SaveSession = NewBase + "saveSession";
            public const string DeleteSession = NewBase + "deleteSession";
            public const string Statement = NewBase + "statement";
            public const string Suggest = NewBase + "suggest";
            public const string Decide = NewBase + "decide";
            public const string Dismiss = NewBase + "dismiss";
            public const string UploadCaseFile = NewBase + "uploadCaseFile";
            public const string DownloadFile = NewBase + "downloadFile";
            public const string Penalties = NewBase + "penalties";
            public const string CancelPenalty = NewBase + "cancelPenalty";
            public const string Appeal = NewBase + "appeal";
            public const string WithdrawAppeal = NewBase + "withdrawAppeal";
            public const string Appeals = NewBase + "appeals";
            public const string DecideAppeal = NewBase + "decideAppeal";
            public const string Payroll = NewBase + "payroll";
            public const string PayrollExcel = NewBase + "payrollExcel";
            public const string MarkPayrollSent = NewBase + "markPayrollSent";
            public const string Complaint = NewBase + "complaint";
            public const string WithdrawComplaint = NewBase + "withdrawComplaint";
            public const string Complaints = NewBase + "complaints";
            public const string HandleComplaint = NewBase + "handleComplaint";
            public const string EscalateComplaint = NewBase + "escalateComplaint";
            public const string Policies = NewBase + "policies";
            public const string SavePolicy = NewBase + "savePolicy";
            public const string PublishPolicy = NewBase + "publishPolicy";
            public const string ArchivePolicy = NewBase + "archivePolicy";
            public const string DeletePolicy = NewBase + "deletePolicy";
            public const string UploadPolicyFile = NewBase + "uploadPolicyFile";
            public const string PolicyAcks = NewBase + "policyAcks";
            public const string RemindPolicy = NewBase + "remindPolicy";
            public const string AcknowledgePolicy = NewBase + "acknowledgePolicy";
            public const string Letters = NewBase + "letters";
            public const string RenderLetter = NewBase + "renderLetter";
            public const string IssueLetter = NewBase + "issueLetter";
            public const string Refusal = NewBase + "refusal";
            public const string ReadLetter = NewBase + "readLetter";
            public const string SignCode = NewBase + "signCode";
            public const string Sign = NewBase + "sign";
            public const string Mine = NewBase + "mine";
        }

        public partial class ProbationRoute
        {
            private const string NewBase = BaseAPI + "Probation/";
            public const string List = NewBase + "list";
            public const string GetById = NewBase + "getById";
            public const string Mine = NewBase + "mine";
            public const string Start = NewBase + "start";
            public const string Evaluate = NewBase + "evaluate";
            public const string CancelEvaluation = NewBase + "cancelEvaluation";
            public const string Delete = NewBase + "delete";
        }

        public partial class ShiftRotationRoute
        {
            private const string NewBase = BaseAPI + "ShiftRotation/";
            public const string Templates = NewBase + "templates";
            public const string SaveTemplate = NewBase + "saveTemplate";
            public const string DeleteTemplate = NewBase + "deleteTemplate";
            public const string Rotations = NewBase + "rotations";
            public const string SaveRotation = NewBase + "saveRotation";
            public const string DeleteRotation = NewBase + "deleteRotation";
            public const string Assignments = NewBase + "assignments";
            public const string SaveAssignment = NewBase + "saveAssignment";
            public const string EndAssignment = NewBase + "endAssignment";
            public const string DeleteAssignment = NewBase + "deleteAssignment";
            public const string Roster = NewBase + "roster";
        }

        public partial class AttendancePayrollRoute
        {
            private const string NewBase = BaseAPI + "AttendancePayroll/";
            public const string PayCodes = NewBase + "payCodes";
            public const string SavePayCode = NewBase + "savePayCode";
            public const string DeletePayCode = NewBase + "deletePayCode";
            public const string Rules = NewBase + "rules";
            public const string SaveRule = NewBase + "saveRule";
            public const string DeleteRule = NewBase + "deleteRule";
            public const string Runs = NewBase + "runs";
            public const string Run = NewBase + "run";
            public const string LineEvents = NewBase + "lineEvents";
            public const string Generate = NewBase + "generate";
            public const string UpdateLine = NewBase + "updateLine";
            public const string Approve = NewBase + "approve";
            public const string Reopen = NewBase + "reopen";
            public const string DeleteRun = NewBase + "deleteRun";
            public const string Send = NewBase + "send";
        }

        public partial class CompanySettingsRoute
        {
            private const string NewBase = BaseAPI + "CompanySettings/";
            public const string Get = NewBase + "get";
            public const string Save = NewBase + "save";
            public const string TestErp = NewBase + "testErp";
            /// <summary>GET: what a new company still has to set up.</summary>
            public const string SetupChecklist = NewBase + "setupChecklist";
            /// <summary>GET / POST: the company's e-mail server (SMTP); the password is write only.</summary>
            public const string EmailServer = NewBase + "emailServer";
            public const string TestEmail = NewBase + "testEmail";
        }

        public partial class WorkflowAnalyticsRoute
        {
            private const string NewBase = BaseAPI + "WorkflowAnalytics/";
            public const string Summary = NewBase + "summary";
        }

        public partial class TimesheetRoute
        {
            private const string NewBase = BaseAPI + "Timesheet/";
            public const string Mine = NewBase + "mine";
            public const string Team = NewBase + "team";
            public const string Employee = NewBase + "employee";
            public const string Approve = NewBase + "approve";
            public const string Reject = NewBase + "reject";
            public const string Reopen = NewBase + "reopen";
        }

        public partial class OrganizationRoute
        {
            private const string NewBase = BaseAPI + "Organization/";
            public const string Chart = NewBase + "chart";
        }

        public partial class AuditLogRoute
        {
            private const string NewBase = BaseAPI + "AuditLog/";
            public const string GetAll = NewBase + "getAll";
            public const string GetById = NewBase + "getById";
            public const string EntityNames = NewBase + "entityNames";
        }

        public partial class BackgroundJobsRoute
        {
            private const string NewBase = BaseAPI + "BackgroundJobs/";
            public const string GetAll = NewBase + "getAll";
            public const string GetById = NewBase + "getById";
            public const string Stats = NewBase + "stats";
            public const string Create = NewBase + "create";
            public const string Retry = NewBase + "retry";
            public const string RetryDeadLetters = NewBase + "retryDeadLetters";
            public const string Cancel = NewBase + "cancel";
            public const string Delete = NewBase + "delete";
            public const string Recurring = NewBase + "recurring";
            public const string CreateRecurring = NewBase + "recurring/create";
            public const string UpdateRecurring = NewBase + "recurring/update";
            public const string DeleteRecurring = NewBase + "recurring/delete";
            public const string TriggerRecurring = NewBase + "recurring/trigger";
        }

        public partial class Department
        {
            private const string NewBase = BaseAPI + "Department/";
            public const string GetAll = NewBase + "getAll";
            public const string GetById = NewBase + "getById";
            public const string Create = NewBase + "create";
            public const string Update = NewBase + "update";
            public const string Delete = NewBase + "delete";
        }
        public class Account
        {
            private const string NewBase = BaseAPI + "Account/";

            // users
            public const string GetAllUsers = NewBase + "getAllUsers";
            public const string GetUserById = NewBase + "getUserById";
            public const string CreateUser = NewBase + "createUser";
            public const string UpdateUser = NewBase + "updateUser";
            public const string DeleteUser = NewBase + "deleteUser";
            public const string ResetPasswordByAdmin = NewBase + "resetPasswordByAdmin";

            // roles
            public const string GetAllRoles = NewBase + "getAllRoles";
            public const string GetRoleById = NewBase + "getRoleById";
            public const string Profile = NewBase + "profile";

            public const string UsersList = NewBase + "usersList";
            public const string ChangePassword = NewBase + "changePassword";
            public const string Details = NewBase + "details";

            public const string CreateRole = NewBase + "createRole";
            public const string UpdateRole = NewBase + "updateRole";
            public const string DeleteRole = NewBase + "deleteRole";
        }
        public class WorkflowType
        {
            private const string NewBase = BaseAPI + "WorkflowType/";

            public const string GetDDL = NewBase + "getDDL";
            public const string GetAll = NewBase + "getAll";
            public const string GetById = NewBase + "getById";
            public const string Create = NewBase + "create";
            public const string Update = NewBase + "update";
            public const string Delete = NewBase + "delete";
            public const string GetTargetEntities = NewBase + "getTargetEntities";
            public const string GetConditionFields = NewBase + "getConditionFields";
            public const string ValidateCondition = NewBase + "validateCondition";

            //steps
            public const string AddSteps = NewBase + "addSteps";
        }
        public class WorkflowApproval
        {
            private const string NewBase = BaseAPI + "WorkflowApproval/";

            public const string PendingForApprove = NewBase + "pendingForApprove";
            public const string AllPendingRequests = NewBase + "allPendingRequests";
            public const string InactivePendingRequests = NewBase + "inactivePendingApproval";

            public const string GetApprovedTrans = NewBase + "getApprovedTrans";
            public const string ApproveStep = NewBase + "approveStep";
            public const string RejectStep = NewBase + "rejectStep";
            public const string ReassignStep = NewBase + "reassignStep";
            public const string ReassignSteps = NewBase + "reassignSteps";
            /// <summary>POST: the approver forwards his own waiting step (any user; reason required).</summary>
            public const string ForwardStep = NewBase + "forwardStep";
            public const string RequestSteps = NewBase + "requestSteps";
            public const string BulkAction = NewBase + "bulkAction";
            public const string FilterOptions = NewBase + "filterOptions";

        }

        public partial class RecruitmentRoutes
        {
            private const string NewBase = BaseAPI + "Recruitment/";
            private const string Portal = BaseAPI + "Careers/";

            // ------------------------- shared -------------------------
            public const string Lookups = NewBase + "lookups";
            public const string SearchUsers = NewBase + "users";
            public const string Access = NewBase + "access";

            // ------------------------- manpower plans (admin, superadmin, hr) -------------------------
            public const string GetPlans = NewBase + "plans/getPlans";
            public const string GetPlan = NewBase + "plans/getPlan/{id}";
            public const string SavePlan = NewBase + "plans/savePlan";
            public const string ActivatePlan = NewBase + "plans/activate/{id}";
            public const string ClosePlan = NewBase + "plans/close/{id}";
            public const string DeletePlan = NewBase + "plans/delete/{id}";

            // ------------------------- requisitions -------------------------
            public const string GetRequisitions = NewBase + "requisitions/getRequisitions";
            public const string GetRequisition = NewBase + "requisitions/getRequisition/{id}";
            public const string CheckRequisitionBudget = NewBase + "requisitions/checkBudget";
            public const string SaveRequisition = NewBase + "requisitions/save";
            public const string SubmitRequisition = NewBase + "requisitions/submit/{id}";
            public const string CancelRequisition = NewBase + "requisitions/cancel/{id}";
            public const string CloseRequisition = NewBase + "requisitions/close/{id}";
            public const string DeleteRequisition = NewBase + "requisitions/delete/{id}";

            // ------------------------- job openings -------------------------
            public const string GetOpenings = NewBase + "openings/getOpenings";
            public const string GetOpening = NewBase + "openings/getOpening/{id}";
            public const string OpeningFromRequisition = NewBase + "openings/fromRequisition/{requisitionId}";
            public const string SaveOpening = NewBase + "openings/save";
            public const string ApproveOpening = NewBase + "openings/approve/{id}";
            public const string PublishOpening = NewBase + "openings/publish/{id}";
            public const string HoldOpening = NewBase + "openings/hold/{id}";
            public const string ResumeOpening = NewBase + "openings/resume/{id}";
            public const string ExtendOpening = NewBase + "openings/extend/{id}";
            public const string CloseOpening = NewBase + "openings/close/{id}";
            public const string CancelOpening = NewBase + "openings/cancel/{id}";
            public const string SaveOpeningChannel = NewBase + "openings/{id}/channels/save";
            public const string RemoveOpeningChannel = NewBase + "openings/{id}/channels/remove/{channelId}";

            // ------------------------- candidates -------------------------
            public const string GetCandidates = NewBase + "candidates/getCandidates";
            public const string GetCandidate = NewBase + "candidates/getCandidate/{id}";
            public const string SaveCandidate = NewBase + "candidates/save";
            public const string AddApplication = NewBase + "candidates/addApplication";

            // ------------------------- applications -------------------------
            public const string GetApplications = NewBase + "applications/getApplications";
            public const string GetApplication = NewBase + "applications/getApplication/{id}";
            public const string StageCounts = NewBase + "applications/stageCounts/{jobOpeningId}";
            public const string ChangeStage = NewBase + "applications/changeStage";
            public const string AddNote = NewBase + "applications/{id}/notes/add";

            // ------------------------- files (authorised download only) -------------------------
            public const string UploadFile = NewBase + "files/upload";
            public const string DownloadFile = NewBase + "files/download/{id}";
            public const string DeleteFile = NewBase + "files/delete/{id}";

            




            // ------------------------- batch 2: setup (HR) -------------------------
            public const string ScreeningTemplates = NewBase + "setup/screeningTemplates";
            public const string SaveScreeningTemplate = NewBase + "setup/screeningTemplates/save";
            public const string DeleteScreeningTemplate = NewBase + "setup/screeningTemplates/delete/{id}";
            public const string OfferTemplates = NewBase + "setup/offerTemplates";
            public const string SaveOfferTemplate = NewBase + "setup/offerTemplates/save";
            public const string DeleteOfferTemplate = NewBase + "setup/offerTemplates/delete/{id}";
            public const string OfferPlaceholders = NewBase + "setup/offerPlaceholders";

            // ------------------------- batch 2: screening -------------------------
            public const string GetScreening = NewBase + "screening/{applicationId:int}";
            public const string SaveScreening = NewBase + "screening/save";

            // ------------------------- batch 2: interviews -------------------------
            public const string ApplicationInterviews = NewBase + "interviews/application/{applicationId}";
            public const string MyInterviews = NewBase + "interviews/mine";
            public const string GetInterview = NewBase + "interviews/{id:int}";
            public const string ScheduleInterview = NewBase + "interviews/schedule";
            public const string InterviewStatus = NewBase + "interviews/{id}/status";
            public const string RemindEvaluators = NewBase + "interviews/{id}/remind";
            public const string GetEvaluation = NewBase + "interviews/{id}/evaluation";
            public const string SaveEvaluation = NewBase + "interviews/evaluation/save";

            // ------------------------- batch 2: assessments -------------------------
            public const string ApplicationAssessments = NewBase + "assessments/application/{applicationId}";
            public const string SaveAssessment = NewBase + "assessments/save";
            public const string DeleteAssessment = NewBase + "assessments/delete/{id}";

            // ------------------------- batch 2: final selection -------------------------
            public const string SelectionBoard = NewBase + "selection/board/{jobOpeningId}";
            public const string GetRecommendation = NewBase + "selection/{id:int}";
            public const string SaveRecommendation = NewBase + "selection/save";
            public const string SubmitRecommendation = NewBase + "selection/submit/{id}";
            public const string CancelRecommendation = NewBase + "selection/cancel/{id}";

            // ------------------------- batch 2: offers -------------------------
            public const string GetOffers = NewBase + "offers/getOffers";
            public const string GetOffer = NewBase + "offers/{id:int}";
            public const string CreateOffer = NewBase + "offers/create";
            public const string SaveOffer = NewBase + "offers/save";
            public const string SubmitOffer = NewBase + "offers/{id}/submit";
            public const string SendOffer = NewBase + "offers/{id}/send";
            public const string ReviseOffer = NewBase + "offers/{id}/revise";
            public const string WithdrawOffer = NewBase + "offers/{id}/withdraw";
            public const string OfferLetter = NewBase + "offers/{id}/letter";



            // ------------------------- batch 3: pre-employment -------------------------
            public const string PreEmploymentTemplates = NewBase + "setup/preEmploymentTemplates";
            public const string SavePreEmploymentTemplate = NewBase + "setup/preEmploymentTemplates/save";
            public const string DeletePreEmploymentTemplate = NewBase + "setup/preEmploymentTemplates/delete/{id}";
            public const string PreEmployment = NewBase + "preEmployment/{applicationId:int}";
            public const string StartPreEmployment = NewBase + "preEmployment/{applicationId:int}/start";
            public const string AddPreEmploymentItem = NewBase + "preEmployment/items/add";
            public const string DeletePreEmploymentItem = NewBase + "preEmployment/items/{id}/delete";
            public const string ReviewPreEmploymentItem = NewBase + "preEmployment/items/{id}/review";

            // ------------------------- batch 3: hiring + ERP -------------------------
            public const string GetHires = NewBase + "hiring/getHires";
            public const string HiringForApplication = NewBase + "hiring/application/{applicationId:int}";
            public const string SaveHiring = NewBase + "hiring/save";
            public const string SubmitHiring = NewBase + "hiring/{id}/submit";
            public const string RetryHiring = NewBase + "hiring/{id}/retry";
            public const string CancelHiring = NewBase + "hiring/{id}/cancel";
            public const string CompleteHiring = NewBase + "hiring/{id}/complete";

            // ------------------------- batch 3: onboarding -------------------------
            public const string OnboardingTemplates = NewBase + "setup/onboardingTemplates";
            public const string SaveOnboardingTemplate = NewBase + "setup/onboardingTemplates/save";
            public const string DeleteOnboardingTemplate = NewBase + "setup/onboardingTemplates/delete/{id}";
            public const string OnboardingAssignees = NewBase + "setup/onboardingAssignees";
            public const string SaveOnboardingAssignees = NewBase + "setup/onboardingAssignees/save";
            public const string OnboardingPlans = NewBase + "onboarding/getPlans";
            public const string OnboardingPlan = NewBase + "onboarding/{id:int}";
            public const string MyOnboardingTasks = NewBase + "onboarding/myTasks";
            public const string UpdateOnboardingTask = NewBase + "onboarding/tasks/{id}/update";
            public const string ReassignOnboardingTask = NewBase + "onboarding/tasks/{id}/reassign/{assigneeId}";
            public const string AddOnboardingTask = NewBase + "onboarding/tasks/add";
            public const string ConfirmJoining = NewBase + "onboarding/{id}/confirmJoining";
            public const string ManagerConfirm = NewBase + "onboarding/{id}/managerConfirm";
            public const string CancelOnboarding = NewBase + "onboarding/{id}/cancel";

            // ------------------------- batch 3: talent pool, messages, reports -------------------------
            public const string TalentSearch = NewBase + "talent/search";
            public const string TalentTags = NewBase + "talent/tags";
            public const string TalentProfile = NewBase + "talent/{candidateId:int}";
            public const string TalentSetTags = NewBase + "talent/{candidateId:int}/tags";
            public const string TalentAddContact = NewBase + "talent/{candidateId:int}/contacts/add";
            public const string TalentAnonymize = NewBase + "talent/{candidateId:int}/anonymize";
            public const string MessageTemplates = NewBase + "setup/messageTemplates";
            public const string SaveMessageTemplate = NewBase + "setup/messageTemplates/save";
            public const string ResetMessageTemplate = NewBase + "setup/messageTemplates/{key}/reset";
            public const string PreviewMessageTemplate = NewBase + "setup/messageTemplates/preview";
            public const string Dashboard = NewBase + "reports/dashboard";
            public const string ReportRows = NewBase + "reports/rows/{kind}";

            // ------------------------- batch 3: ERP integration (API key, no user) -------------------------
            public const string ErpHires = NewBase + "Integration/erp/hires";
            public const string ErpAck = NewBase + "Integration/erp/hires/{key}/ack";


            public const string PortalCompany = Portal + "{company}";
            public const string PortalFilters = Portal + "{company}/filters";
            public const string PortalJobs = Portal + "{company}/jobs";
            public const string PortalJob = Portal + "{company}/jobs/{reference}";
            public const string PortalRequestCode = Portal + "{company}/auth/requestCode";
            public const string PortalVerifyCode = Portal + "{company}/auth/verifyCode";
            public const string PortalProfile = Portal + "me/profile";
            public const string PortalUploadFile = Portal + "me/files/upload";
            public const string PortalDownloadFile = Portal + "me/files/download/{id}";
            public const string PortalDeleteFile = Portal + "me/files/delete/{id}";
            public const string PortalApply = Portal + "me/apply";
            public const string PortalApplications = Portal + "me/applications";
            public const string PortalWithdraw = Portal + "me/applications/{id}/withdraw";

            public const string PortalOffer = Portal + "me/offers/{id}";
            public const string PortalOfferRespond = Portal + "me/offers/{id}/respond";
            /// <summary>Public signed link (?s=...) of the calendar file of an interview.</summary>
            public const string InterviewCalendar = Portal + "interviews/{id}/calendar.ics";

           

            // ------------------------- careers portal (public + candidate token) -------------------------
           

            public const string PortalPreEmployment = Portal + "me/preEmployment";
            public const string PortalPreEmploymentUpload = Portal + "me/preEmployment/{itemId}/upload";
            public const string PortalOnboarding = Portal + "me/onboarding";
            public const string PortalOnboardingConfirm = Portal + "me/onboarding/{id}/confirm";
        }

        // ------------------------- phase 3: reports, report builder, Power BI feed -------------------------
        public partial class ReportsRoute
        {
            private const string NewBase = BaseAPI + "Reports/";
            public const string Headcount = NewBase + "headcount";
            public const string Turnover = NewBase + "turnover";
            public const string Nitaqat = NewBase + "nitaqat";
            public const string Payroll = NewBase + "payroll";
            public const string LearningTalent = NewBase + "learningTalent";
            public const string Workforce = NewBase + "workforce";
            public const string SaveWorkforce = NewBase + "saveWorkforce";
            public const string WorkforceTemplate = NewBase + "workforceTemplate";
            public const string ImportWorkforce = NewBase + "importWorkforce";
            public const string Datasets = NewBase + "datasets";
            public const string Preview = NewBase + "preview";
            public const string Saved = NewBase + "saved";
            public const string Get = NewBase + "get";
            public const string Save = NewBase + "save";
            public const string Delete = NewBase + "delete";
            public const string Run = NewBase + "run";
            public const string Export = NewBase + "export";
            public const string ExportConfig = NewBase + "exportConfig";
            public const string BiKeys = NewBase + "biKeys";
            public const string CreateBiKey = NewBase + "createBiKey";
            public const string RevokeBiKey = NewBase + "revokeBiKey";
        }

        /// <summary>AI recruitment assistant (phase 3).</summary>
        public partial class AiRoute
        {
            private const string NewBase = BaseAPI + "Ai/";
            public const string Status = NewBase + "status";
            public const string Test = NewBase + "test";
            public const string Usage = NewBase + "usage";
            public const string Screen = NewBase + "screen";
            public const string ScreenOpening = NewBase + "screenOpening";
            public const string OpeningScreenings = NewBase + "openingScreenings";
            public const string ApplicationScreening = NewBase + "applicationScreening";
            public const string JobDescription = NewBase + "jobDescription";
            public const string ApplyJobDescription = NewBase + "applyJobDescription";
            public const string InterviewQuestions = NewBase + "interviewQuestions";
            public const string ManagerSummary = NewBase + "managerSummary";
            public const string Outputs = NewBase + "outputs";
        }

        /// <summary>Power BI data feed: no user token, the company key in "X-Api-Key".</summary>
        public partial class BiRoute
        {
            private const string NewBase = BaseAPI + "bi/";
            public const string Datasets = NewBase + "datasets";
            public const string Dataset = NewBase + "data/{dataset}";
            public const string Report = NewBase + "report/{id}";
        }
    }
}