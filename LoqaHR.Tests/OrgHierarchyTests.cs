using LoqaHR.Access.Identity;
using LoqaHR.Services.Employee;

namespace LoqaHR.Tests;

public class OrgHierarchyTests
{
    private static AppUser U(int id, int? parent) => new()
    {
        Id = id,
        ParentId = parent,
        UserName = $"u{id}",
        FirstName = $"F{id}",
        LastName = $"L{id}",
        TenantId = TestDb.Tenant,
    };

    [Fact]
    public async Task Every_level_under_the_manager()
    {
        using var db = TestDb.Create();
        // 1 -> 2 -> 3 -> 4, 1 -> 5, 9 is elsewhere
        db.Users.AddRange(U(1, null), U(2, 1), U(3, 2), U(4, 3), U(5, 1), U(9, null));
        await db.SaveChangesAsync();

        Assert.Equal(new[] { 2, 3, 4, 5 }, (await OrgHierarchy.SubordinateIdsAsync(db, 1)).OrderBy(x => x));
        Assert.Equal(new[] { 3, 4 }, (await OrgHierarchy.SubordinateIdsAsync(db, 2)).OrderBy(x => x));
        Assert.Empty(await OrgHierarchy.SubordinateIdsAsync(db, 4));
        Assert.Empty(await OrgHierarchy.SubordinateIdsAsync(db, 9));
    }

    [Fact]
    public async Task A_loop_in_the_data_does_not_hang_and_never_includes_the_manager()
    {
        using var db = TestDb.Create();
        // 6 manages 7, 7 manages 8, 8 manages 6
        db.Users.AddRange(U(6, 8), U(7, 6), U(8, 7));
        await db.SaveChangesAsync();

        Assert.Equal(new[] { 7, 8 }, (await OrgHierarchy.SubordinateIdsAsync(db, 6)).OrderBy(x => x));
    }
}
