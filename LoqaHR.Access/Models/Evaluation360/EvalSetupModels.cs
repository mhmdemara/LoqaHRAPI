using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Base;

namespace LoqaHR.Access.Models.Evaluation360;

/// <summary>A competency (question group), e.g. Communication, Teamwork, Leadership.</summary>
public class EvalCompetencyModel : BaseModel
{
    [StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [StringLength(150)]
    public string? NameAr { get; set; }

    [StringLength(1000)]
    public string? Description { get; set; }

    public int SortOrder { get; set; }

    public bool IsActive { get; set; } = true;

    public virtual ICollection<EvalQuestionModel> Questions { get; set; } = new List<EvalQuestionModel>();
}

public class EvalQuestionModel : BaseModel
{
    public int CompetencyId { get; set; }

    [ForeignKey("CompetencyId")]
    public virtual EvalCompetencyModel? Competency { get; set; }

    [StringLength(1000)]
    public string Text { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? TextAr { get; set; }

    public EvalQuestionType QuestionType { get; set; } = EvalQuestionType.Rating;

    public bool IsRequired { get; set; } = true;

    public int SortOrder { get; set; }

    public bool IsActive { get; set; } = true;
}

/// <summary>
/// Evaluation template prepared by HR in advance and linked to one or more job names
/// (AppUser.JobName). When a cycle is generated, each employee gets the template of his job.
/// </summary>
public class EvalTemplateModel : BaseModel
{
    [StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public virtual ICollection<EvalTemplateJobModel> Jobs { get; set; } = new List<EvalTemplateJobModel>();

    public virtual ICollection<EvalTemplateQuestionModel> Questions { get; set; } = new List<EvalTemplateQuestionModel>();

    public virtual ICollection<EvalTemplateRaterRuleModel> RaterRules { get; set; } = new List<EvalTemplateRaterRuleModel>();
}

public class EvalTemplateJobModel : BaseModel
{
    public int TemplateId { get; set; }

    [ForeignKey("TemplateId")]
    public virtual EvalTemplateModel? Template { get; set; }

    [StringLength(150)]
    public string JobName { get; set; } = string.Empty;
}

public class EvalTemplateQuestionModel : BaseModel
{
    public int TemplateId { get; set; }

    [ForeignKey("TemplateId")]
    public virtual EvalTemplateModel? Template { get; set; }

    public int QuestionId { get; set; }

    [ForeignKey("QuestionId")]
    public virtual EvalQuestionModel? Question { get; set; }

    public int SortOrder { get; set; }
}

/// <summary>
/// Who evaluates employees of this template, how many, and the weight of that rater group
/// in the final score.
/// </summary>
public class EvalTemplateRaterRuleModel : BaseModel
{
    public int TemplateId { get; set; }

    [ForeignKey("TemplateId")]
    public virtual EvalTemplateModel? Template { get; set; }

    public EvalRaterType RaterType { get; set; }

    /// <summary>Weight percentage of this group in the final score (all rules of a template should sum to 100).</summary>
    [Column(TypeName = "decimal(5,2)")]
    public decimal Weight { get; set; }

    /// <summary>Minimum raters required from this group (used for warnings before launch).</summary>
    public int MinRaters { get; set; } = 1;

    /// <summary>Maximum raters picked from this group (Peers / Subordinates). 0 = no limit.</summary>
    public int MaxRaters { get; set; }

    /// <summary>Peers only: where peers are picked from.</summary>
    public EvalPeerScope? PeerScope { get; set; }

    /// <summary>
    /// Peers only: comma separated job names allowed to rate. Empty = same job as the evaluated employee.
    /// </summary>
    [StringLength(1000)]
    public string? RaterJobNames { get; set; }
}
