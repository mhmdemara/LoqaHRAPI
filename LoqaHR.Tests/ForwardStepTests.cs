using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.WorkFlow;
using LoqaHR.Services.Workflow;

namespace LoqaHR.Tests;

/// <summary>Only the approver named on a waiting step may forward it, and the reason is required.</summary>
public class ForwardStepTests
{
    private static async Task<(WorkflowEngineService Engine, int StepId, int RoleStepId)> Setup()
    {
        var db = TestDb.Create();
        var step = new WorkflowStepInstance { RequesterUserId = 1, AssignedToUserId = 10, Status = WorkflowState.PendingApproval, TenantId = TestDb.Tenant };
        var roleStep = new WorkflowStepInstance { RequesterUserId = 1, AssignedRole = "hr", Status = WorkflowState.PendingApproval, TenantId = TestDb.Tenant };
        db.WorkflowStepInstances.AddRange(step, roleStep);
        await db.SaveChangesAsync();
        return (new WorkflowEngineService(db, push: null!), step.Id, roleStep.Id);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task The_reason_is_required(string? reason)
    {
        var (engine, stepId, _) = await Setup();
        var res = await engine.ForwardStepAsync(stepId, 20, reason, byUserId: 10);
        Assert.False(res.IsSuccess);
    }

    [Fact]
    public async Task Someone_else_cannot_forward_the_step()
    {
        var (engine, stepId, _) = await Setup();
        var res = await engine.ForwardStepAsync(stepId, 20, "On leave", byUserId: 11);
        Assert.False(res.IsSuccess);
        Assert.Contains("Only the approver", res.Message);
    }

    [Fact]
    public async Task A_role_step_cannot_be_forwarded()
    {
        var (engine, _, roleStepId) = await Setup();
        var res = await engine.ForwardStepAsync(roleStepId, 20, "On leave", byUserId: 10);
        Assert.False(res.IsSuccess);
    }

    [Fact]
    public async Task Not_to_yourself()
    {
        var (engine, stepId, _) = await Setup();
        var res = await engine.ForwardStepAsync(stepId, 10, "On leave", byUserId: 10);
        Assert.False(res.IsSuccess);
    }

    [Fact]
    public async Task A_reason_longer_than_200_characters_is_refused()
    {
        var (engine, stepId, _) = await Setup();
        var res = await engine.ForwardStepAsync(stepId, 20, new string('x', 201), byUserId: 10);
        Assert.False(res.IsSuccess);
    }
}
