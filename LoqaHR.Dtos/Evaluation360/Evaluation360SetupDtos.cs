using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using LoqaHR.Access.Enum;

namespace LoqaHR.Dtos.Evaluation360;

// ----------------------------- Competencies & Questions -----------------------------

public class EvalCompetencyDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public string? Description { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; }
    public List<EvalQuestionDto> Questions { get; set; } = new();
}

public class SaveEvalCompetencyDto
{
    /// <summary>0 = create.</summary>
    public int Id { get; set; }

    [Required, StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [StringLength(150)]
    public string? NameAr { get; set; }

    [StringLength(1000)]
    public string? Description { get; set; }

    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

public class EvalQuestionDto
{
    public int Id { get; set; }
    public int CompetencyId { get; set; }
    public string? CompetencyName { get; set; }
    public string Text { get; set; } = string.Empty;
    public string? TextAr { get; set; }
    public EvalQuestionType QuestionType { get; set; }
    public bool IsRequired { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; }
}

public class SaveEvalQuestionDto
{
    /// <summary>0 = create.</summary>
    public int Id { get; set; }

    [Range(1, int.MaxValue)]
    public int CompetencyId { get; set; }

    [Required, StringLength(1000)]
    public string Text { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? TextAr { get; set; }

    public EvalQuestionType QuestionType { get; set; } = EvalQuestionType.Rating;
    public bool IsRequired { get; set; } = true;
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

// ----------------------------------- Templates -----------------------------------

public class EvalRaterRuleDto
{
    public int Id { get; set; }
    public EvalRaterType RaterType { get; set; }

    [Range(0, 100)]
    public decimal Weight { get; set; }

    [Range(0, 100)]
    public int MinRaters { get; set; } = 1;

    /// <summary>0 = no limit.</summary>
    [Range(0, 100)]
    public int MaxRaters { get; set; }

    public EvalPeerScope? PeerScope { get; set; }

    /// <summary>Peers only. Empty = same job as the evaluated employee.</summary>
    public List<string> RaterJobNames { get; set; } = new();
}

public class EvalTemplateQuestionItemDto
{
    public int QuestionId { get; set; }
    public int SortOrder { get; set; }
    public string? Text { get; set; }
    public string? CompetencyName { get; set; }
}

public class EvalTemplateListDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public List<string> JobNames { get; set; } = new();
    public int QuestionsCount { get; set; }
    public decimal TotalWeight { get; set; }
    public List<EvalRaterType> RaterTypes { get; set; } = new();
}

public class EvalTemplateDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public bool IsUsedInActiveCycle { get; set; }
    public List<string> JobNames { get; set; } = new();
    public List<EvalTemplateQuestionItemDto> Questions { get; set; } = new();
    public List<EvalRaterRuleDto> RaterRules { get; set; } = new();
}

public class SaveEvalTemplateDto
{
    /// <summary>0 = create.</summary>
    public int Id { get; set; }

    [Required, StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>Job names (AppUser.JobName) this template applies to.</summary>
    public List<string> JobNames { get; set; } = new();

    public List<EvalTemplateQuestionItemDto> Questions { get; set; } = new();

    public List<EvalRaterRuleDto> RaterRules { get; set; } = new();
}

public class EvalJobNameDto
{
    public string JobName { get; set; } = string.Empty;
    public int EmployeesCount { get; set; }
    public int? TemplateId { get; set; }
    public string? TemplateName { get; set; }
}

public class EvalEmployeeLookupDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public string? JobName { get; set; }
    public string? DepartmentCode { get; set; }
}
