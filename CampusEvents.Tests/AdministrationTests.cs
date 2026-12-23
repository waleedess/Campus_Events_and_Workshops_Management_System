// Member 2
using CampusEvents.Models;
using CampusEvents.Services;
using Microsoft.AspNetCore.Identity;

namespace CampusEvents.Tests;

[Collection(DatabaseFixture.Collection)]
public class AdministrationTests(DatabaseFixture database)
{
    [Fact]
    public async Task Changing_a_role_replaces_the_old_one()
    {
        var id = (await database.AddStudentsAsync(1))[0];

        await database.UseAsync<UserAdminService>(async users =>
        {
            Assert.Null(await users.ChangeRoleAsync(id, Roles.Student, "admin"));
            Assert.Null(await users.ChangeRoleAsync(id, Roles.Organizer, "admin"));
            Assert.NotNull(await users.ChangeRoleAsync(id, "Owner", "admin"));
            Assert.NotNull(await users.ChangeRoleAsync(id, Roles.Administrator, currentUserId: id));

            var organizers = await users.ListAsync(null, Roles.Organizer, 1);
            Assert.Contains(id, organizers.Items.Select(u => u.Id));
        });

        await database.UseAsync<UserManager<ApplicationUser>>(async manager =>
        {
            var user = await manager.FindByIdAsync(id);
            Assert.Equal(Roles.Organizer, Assert.Single(await manager.GetRolesAsync(user!)));
        });
    }

    [Fact]
    public async Task An_account_can_be_locked_and_unlocked()
    {
        var id = (await database.AddStudentsAsync(1))[0];

        await database.UseAsync<UserAdminService>(async users =>
        {
            Assert.NotNull(await users.LockAsync(id, currentUserId: id));
            Assert.Null(await users.LockAsync(id, "admin"));
            Assert.True((await users.FindAsync(id))!.IsLocked);
            Assert.Null(await users.UnlockAsync(id));
            Assert.False((await users.FindAsync(id))!.IsLocked);
        });
    }

    // Member 4
    [Fact]
    public async Task A_category_can_be_deleted_only_while_no_event_uses_it()
    {
        await database.AddEventAsync(capacity: 5);

        await database.UseAsync<CategoryService>(async categories =>
        {
            Assert.False(await categories.DeleteAsync(database.CategoryId));

            Assert.Null(await categories.SaveAsync(null, new CategoryInput { Name = "Unused" }));
            var unused = (await categories.ListAsync()).Single(c => c.Name == "Unused");
            Assert.True(await categories.DeleteAsync(unused.Id));
        });
    }

    [Fact]
    public async Task Two_categories_cannot_share_a_name()
    {
        await database.UseAsync<CategoryService>(async categories =>
        {
            Assert.Null(await categories.SaveAsync(null, new CategoryInput { Name = "Music" }));
            Assert.NotNull(await categories.SaveAsync(null, new CategoryInput { Name = " Music " }));
        });
    }
}
