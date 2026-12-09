namespace LoqaHR.Access.Enum;

// =====================================================================================
//  Recruitment batch 3: pre-employment, hiring + ERP integration, onboarding, talent pool.
//  Numbers are explicit: they are stored in the database.
// =====================================================================================

public enum PreEmploymentItemType
{
    Document = 0,
    ReferenceCheck = 1,
    BackgroundCheck = 2,
    LicenseCheck = 3,
    MedicalCheck = 4,
    Other = 9
}

public enum PreEmploymentItemStatus
{
    Pending = 0,
    UnderReview = 1,
    Verified = 2,
    Rejected = 3,
    Expired = 4,
    /// <summary>Optional item not needed for this hire (reason kept).</summary>
    Waived = 5
}

/// <summary>Hiring record = employee creation request (BR-12 / BR-13).</summary>
public enum HiringStatus
{
    /// <summary>Created, mandatory data / documents still missing.</summary>
    Draft = 0,
    /// <summary>Approved data, waiting for the ERP (pull) or in the push queue.</summary>
    Ready = 1,
    /// <summary>Pulled by the ERP or pushed, waiting for the confirmation.</summary>
    Sent = 2,
    /// <summary>Employee created in the ERP (employee number known).</summary>
    Completed = 3,
    /// <summary>Push failed after all retries / ERP refused: HR has to fix and retry.</summary>
    Failed = 4,
    Cancelled = 5
}

public enum ErpSyncDirection
{
    Push = 0,
    Pull = 1,
    Ack = 2,
    Manual = 3
}

/// <summary>Who does an onboarding task.</summary>
public enum OnboardingParty
{
    Hr = 0,
    It = 1,
    Administration = 2,
    Finance = 3,
    Security = 4,
    HiringManager = 5,
    Employee = 6
}

public enum OnboardingTaskStatus
{
    NotStarted = 0,
    InProgress = 1,
    Completed = 2,
    OnHold = 3,
    Rejected = 4
}

public enum OnboardingPlanStatus
{
    InProgress = 0,
    Completed = 1,
    Cancelled = 2
}

/// <summary>Kind of onboarding task: orientation (welcome, induction, policies) and provisioning (assets, accounts) can be followed apart.</summary>
public enum OnboardingTaskCategory
{
    General = 0,
    Orientation = 1,
    Provisioning = 2
}

public enum TaskPriority
{
    Low = 0,
    Normal = 1,
    High = 2
}

public enum ContactChannel
{
    Email = 0,
    Phone = 1,
    WhatsApp = 2,
    Meeting = 3,
    Other = 9
}
