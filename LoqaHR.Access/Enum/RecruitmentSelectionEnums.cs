namespace LoqaHR.Access.Enum;

// =====================================================================================
//  Recruitment batch 2: screening, interviews, assessments, selection, offers.
//  Numbers are explicit: they are stored in the database.
// =====================================================================================

public enum ScreeningCriterionType
{
    Qualification = 0,
    Experience = 1,
    TechnicalSkills = 2,
    Communication = 3,
    Certification = 4,
    Language = 5,
    Other = 9
}

/// <summary>Screening decision proposed by the recruiter (the final decision is always a user action).</summary>
public enum ScreeningRecommendation
{
    Shortlist = 0,
    Hold = 1,
    Reject = 2
}

public enum InterviewType
{
    Phone = 0,
    Hr = 1,
    Technical = 2,
    Panel = 3,
    Final = 4
}

public enum InterviewMode
{
    InPerson = 0,
    Online = 1,
    Phone = 2
}

public enum InterviewStatus
{
    Scheduled = 0,
    Completed = 1,
    Cancelled = 2,
    NoShow = 3
}

public enum PanelRole
{
    Lead = 0,
    Member = 1,
    Observer = 2
}

public enum EvaluationStatus
{
    Draft = 0,
    Submitted = 1
}

public enum InterviewRecommendation
{
    StronglyRecommended = 0,
    Recommended = 1,
    Hold = 2,
    NotRecommended = 3
}

public enum AssessmentType
{
    Technical = 0,
    Language = 1,
    Personality = 2,
    Practical = 3,
    Other = 9
}

public enum AssessmentStatus
{
    Pending = 0,
    Completed = 1,
    Cancelled = 2
}

public enum AssessmentResult
{
    None = 0,
    Passed = 1,
    Failed = 2
}

public enum HiringRecommendationStatus
{
    Draft = 0,
    PendingApproval = 1,
    Approved = 2,
    Rejected = 3,
    Cancelled = 4
}

/// <summary>Status of the offer as a whole (what the candidate sees follows it).</summary>
public enum OfferStatus
{
    Draft = 0,
    PendingApproval = 1,
    Approved = 2,
    Sent = 3,
    Viewed = 4,
    Accepted = 5,
    Rejected = 6,
    Negotiation = 7,
    Expired = 8,
    Withdrawn = 9
}

/// <summary>Each version is approved on its own; an approved version is never changed (BR-10).</summary>
public enum OfferVersionStatus
{
    Draft = 0,
    PendingApproval = 1,
    Approved = 2,
    Rejected = 3,
    Superseded = 4
}
