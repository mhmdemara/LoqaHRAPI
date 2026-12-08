namespace LoqaHRAPI.Routes;

/// <summary>Routes of the 360 evaluation module (same convention as APIRoutes: api/v1/...).</summary>
public static class Evaluation360Routes
{
    private const string Base = "api/v1/Evaluation360/";

    // ------------------------- Setup (admin, hr) -------------------------
    public const string GetCompetencies = Base + "setup/getCompetencies";
    public const string SaveCompetency = Base + "setup/saveCompetency";
    public const string DeleteCompetency = Base + "setup/deleteCompetency/{id}";
    public const string SaveQuestion = Base + "setup/saveQuestion";
    public const string DeleteQuestion = Base + "setup/deleteQuestion/{id}";
    public const string GetTemplates = Base + "setup/getTemplates";
    public const string GetTemplateById = Base + "setup/getTemplate/{id}";
    public const string SaveTemplate = Base + "setup/saveTemplate";
    public const string DeleteTemplate = Base + "setup/deleteTemplate/{id}";
    public const string GetJobNames = Base + "setup/getJobNames";
    public const string GetEmployeesLookup = Base + "setup/getEmployees";

    // ------------------------- Cycles (admin, hr) -------------------------
    public const string GetCycles = Base + "cycle/getCycles";
    public const string GetCycleById = Base + "cycle/getCycle/{id}";
    public const string SaveCycle = Base + "cycle/saveCycle";
    public const string DeleteCycle = Base + "cycle/deleteCycle/{id}";
    public const string GenerateParticipants = Base + "cycle/generateParticipants";
    public const string GetParticipants = Base + "cycle/getParticipants";
    public const string RemoveParticipant = Base + "cycle/removeParticipant/{id}";
    public const string GetAssignments = Base + "cycle/getAssignments/{participantId}";
    public const string AddAssignment = Base + "cycle/addAssignment";
    public const string RemoveAssignment = Base + "cycle/removeAssignment/{id}";
    public const string Launch = Base + "cycle/launch/{id}";
    public const string Close = Base + "cycle/close/{id}";
    public const string Reopen = Base + "cycle/reopen/{id}";
    public const string Publish = Base + "cycle/publish/{id}";
    public const string Cancel = Base + "cycle/cancel/{id}";
    public const string SendReminders = Base + "cycle/sendReminders/{id}";
    public const string Dashboard = Base + "cycle/dashboard/{id}";
    public const string ExportResults = Base + "cycle/exportResults/{id}";

    // ------------------------- Employee / rater / manager -------------------------
    public const string MyEvaluations = Base + "getMyEvaluations";
    public const string GetForm = Base + "getForm/{assignmentId}";
    public const string SaveEvaluation = Base + "saveEvaluation";
    public const string MyResults = Base + "getMyResults";
    public const string TeamResults = Base + "getTeamResults";
    public const string ParticipantReport = Base + "getReport/{participantId}";
}
