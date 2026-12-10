namespace LoqaHR.Access.Enum;

// =====================================================================================
//  Recruitment module enums. Stored as int; the API sends them as names
//  (JsonStringEnumConverter is already registered in Program.cs).
// =====================================================================================

public enum ManpowerPlanStatus
{
    Draft = 0,
    Active = 1,
    Closed = 2
}

public enum HiringNeedReason
{
    Expansion = 0,
    Replacement = 1,
    NewPosition = 2,
    Temporary = 3
}

public enum RequisitionStatus
{
    Draft = 0,
    PendingApproval = 1,
    Approved = 2,
    Rejected = 3,
    Cancelled = 4,
    /// <summary>All vacancies hired.</summary>
    Filled = 5,
    /// <summary>Closed by HR before being filled.</summary>
    Closed = 6
}

public enum RequisitionType
{
    NewPosition = 0,
    Replacement = 1,
    HeadcountIncrease = 2,
    TemporaryReplacement = 3
}

public enum EmploymentType
{
    FullTime = 0,
    PartTime = 1,
    Temporary = 2,
    Contract = 3,
    Internship = 4
}

/// <summary>Result of the manpower plan check done when the requisition is saved / submitted.</summary>
public enum BudgetCheckStatus
{
    /// <summary>No active plan line for this department / job: nothing to check.</summary>
    NoPlan = 0,
    WithinPlan = 1,
    OverHeadcount = 2,
    OverBudget = 3,
    OverHeadcountAndBudget = 4
}

public enum JobOpeningStatus
{
    Draft = 0,
    Approved = 1,
    Published = 2,
    OnHold = 3,
    Closed = 4,
    Cancelled = 5
}

public enum PostingChannel
{
    CareersPortal = 0,
    CompanyWebsite = 1,
    LinkedIn = 2,
    JobBoard = 3,
    Referral = 4,
    Internal = 5,
    Agency = 6,
    Other = 7
}

public enum CandidateSource
{
    CareersPortal = 0,
    LinkedIn = 1,
    JobBoard = 2,
    Referral = 3,
    Agency = 4,
    WalkIn = 5,
    Internal = 6,
    Manual = 7,
    Other = 8
}

/// <summary>Stages of one application (one candidate on one job opening).</summary>
public enum ApplicationStage
{
    New = 0,
    CvScreening = 1,
    UnderReview = 2,
    Shortlisted = 3,
    HrInterview = 4,
    TechnicalInterview = 5,
    Assessment = 6,
    FinalInterview = 7,
    Selected = 8,
    OfferPreparation = 9,
    OfferSent = 10,
    OfferAccepted = 11,
    Hired = 12,
    Rejected = 13,
    Withdrawn = 14,
    OnHold = 15
}

public enum CandidateSkillKind
{
    Skill = 0,
    Language = 1,
    Certification = 2,
    License = 3
}

public enum ApplicationNoteVisibility
{
    /// <summary>HR / recruiters only.</summary>
    RecruitmentTeam = 0,
    /// <summary>Recruitment team + hiring manager of the job.</summary>
    HiringTeam = 1
}

/// <summary>Which record a file / audit line belongs to.</summary>
public enum RecruitmentEntity
{
    ManpowerPlan = 0,
    Requisition = 1,
    JobOpening = 2,
    Candidate = 3,
    Application = 4,
    // batch 2
    Interview = 5,
    HiringRecommendation = 6,
    Offer = 7,
    Assessment = 8,
    Setup = 9,
    // batch 3
    PreEmploymentItem = 10,
    HiringRecord = 11,
    OnboardingPlan = 12,
    OnboardingTask = 13,
    // employee records (the same secure file store)
    EmployeeDocument = 20,
    EmployeeContract = 21,
    // employee relations (the same secure file store)
    ErCase = 22,
    ErPolicy = 23
}

public enum RecruitmentFileCategory
{
    Other = 0,
    JobDescription = 1,
    NeedJustification = 2,
    FinancialApproval = 3,
    PlanAttachment = 4,
    Cv = 10,
    Certificate = 11,
    ExperienceLetter = 12,
    IdDocument = 13,
    // batch 2 (internal)
    AssessmentResult = 20,
    SignedOffer = 21,
    // batch 3: pre-employment documents uploaded by the candidate (10..19 = candidate files)
    Passport = 14,
    BankDetails = 15,
    MedicalReport = 16,
    Photo = 17,
    // batch 3 (internal)
    ReferenceReport = 22,
    BackgroundReport = 23,
    OnboardingAttachment = 24
}
