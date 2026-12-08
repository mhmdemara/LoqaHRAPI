namespace LoqaHR.Access.Enum;

/// <summary>Relationship between the rater and the evaluated employee.</summary>
public enum EvalRaterType
{
    Self = 0,
    Manager = 1,
    Peer = 2,
    Subordinate = 3,
    SecondLevelManager = 4
}

/// <summary>Where peers are picked from when HR applies a template to an employee.</summary>
public enum EvalPeerScope
{
    SameDepartment = 0,
    SameTeam = 1,
    SameBusinessUnit = 2,
    WholeCompany = 3
}

public enum EvalQuestionType
{
    Rating = 0,
    Text = 1
}

public enum EvalCycleStatus
{
    Draft = 0,
    Active = 1,
    Closed = 2,
    Published = 3,
    Cancelled = 4
}

public enum EvalParticipantStatus
{
    Pending = 0,
    InProgress = 1,
    Completed = 2
}

public enum EvalAssignmentStatus
{
    Pending = 0,
    Draft = 1,
    Submitted = 2
}
