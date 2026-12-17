using LoqaHR.Access.Models.Integration;
using LoqaHR.Services.Integration;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Tests;

public class ErpOutboxQueueTests
{
    [Fact]
    public async Task Queues_once_and_requeues_failed_rows()
    {
        using var db = TestDb.Create();
        await ErpOutboxQueue.EnqueueAsync(db, ErpOutboxQueue.Assets, 5, TestDb.Tenant);
        await ErpOutboxQueue.EnqueueAsync(db, ErpOutboxQueue.Assets, 5, TestDb.Tenant);
        await db.SaveChangesAsync();
        var row = await db.ErpOutbox.IgnoreQueryFilters().SingleAsync();
        Assert.Equal(ErpOutboxStatus.Pending, row.Status);

        row.Status = ErpOutboxStatus.Failed;
        row.Attempts = 4;
        await ErpOutboxQueue.EnqueueAsync(db, ErpOutboxQueue.Assets, 5, TestDb.Tenant);
        Assert.Equal(ErpOutboxStatus.Pending, row.Status);
        Assert.Equal(0, row.Attempts);
    }

    [Fact]
    public async Task A_sent_row_is_sent_again_only_when_asked()
    {
        using var db = TestDb.Create();
        await ErpOutboxQueue.EnqueueAsync(db, ErpOutboxQueue.Assets, 7, TestDb.Tenant);
        await db.SaveChangesAsync();
        var row = await db.ErpOutbox.IgnoreQueryFilters().SingleAsync();
        row.Status = ErpOutboxStatus.Sent;

        await ErpOutboxQueue.EnqueueAsync(db, ErpOutboxQueue.Assets, 7, TestDb.Tenant);
        Assert.Equal(ErpOutboxStatus.Sent, row.Status);

        await ErpOutboxQueue.EnqueueAsync(db, ErpOutboxQueue.Assets, 7, TestDb.Tenant, resendIfSent: true);
        Assert.Equal(ErpOutboxStatus.Pending, row.Status);
    }
}
