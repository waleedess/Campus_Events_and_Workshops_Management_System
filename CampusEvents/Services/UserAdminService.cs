// Member 2
using CampusEvents.Data;
using CampusEvents.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Services;

public class UserAdminService(
    ApplicationDbContext db, UserManager<ApplicationUser> users, CampusClock clock, TimeProvider timeProvider)
{
    public const int PageSize = 20;

    public async Task<PagedResult<UserRow>> ListAsync(string? search, string? role, int page)
    {
        IQueryable<ApplicationUser> query = db.Users;

        if (!string.IsNullOrWhiteSpace(search))
        {
            var text = search.Trim();
            query = query.Where(u => u.FullName.Contains(text) || u.Email!.Contains(text));
        }

        if (!string.IsNullOrEmpty(role))
        {
            query = query.Where(u => db.UserRoles.Any(ur =>
                ur.UserId == u.Id && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == role)));
        }

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var items = await ToRows(query.OrderBy(u => u.FullName).ThenBy(u => u.Id))
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        return new PagedResult<UserRow>(items, total, page, totalPages);
    }

    // Member 2
    public Task<UserRow?> FindAsync(string id)
    {
        return ToRows(db.Users.Where(u => u.Id == id)).FirstOrDefaultAsync();
    }

    // What the administrator should know before changing this person's role.
    public async Task<(int Events, int Registrations)> CountActivityAsync(string id)
    {
        var now = clock.Now;
        var events = await db.Events.CountAsync(e =>
            e.OrganizerId == id && e.Status != EventStatus.Cancelled && e.EndDate > now);
        var registrations = await db.EventRegistrations.CountAsync(r =>
            r.StudentId == id && r.Status == RegistrationStatus.Confirmed && r.Event.EndDate > now);
        return (events, registrations);
    }

    // Member 2
    // Returns null when it worked, or the message to show. Administrators cannot
    // change themselves, so the site always keeps at least one administrator.
    public async Task<string?> ChangeRoleAsync(string id, string? role, string currentUserId)
    {
        if (id == currentUserId)
        {
            return "You cannot change your own role.";
        }

        if (!Roles.All.Contains(role))
        {
            return "Choose a role from the list.";
        }

        var user = await users.FindByIdAsync(id);
        if (user is null)
        {
            return "This account no longer exists.";
        }

        // All or nothing: nobody may end up without a role, or with two.
        await using var transaction = await db.Database.BeginTransactionAsync();
        var oldRoles = await users.GetRolesAsync(user);
        var result = await users.RemoveFromRolesAsync(user, oldRoles);
        if (result.Succeeded)
        {
            result = await users.AddToRoleAsync(user, role!);
        }
        if (result.Succeeded)
        {
            // Ends the person's open sessions, so old rights do not linger.
            result = await users.UpdateSecurityStampAsync(user);
        }

        if (!result.Succeeded)
        {
            await transaction.RollbackAsync();
            return Describe(result);
        }

        await transaction.CommitAsync();
        return null;
    }

    // Member 2
    public async Task<string?> LockAsync(string id, string currentUserId)
    {
        if (id == currentUserId)
        {
            return "You cannot lock your own account.";
        }

        var user = await users.FindByIdAsync(id);
        if (user is null)
        {
            return "This account no longer exists.";
        }

        await using var transaction = await db.Database.BeginTransactionAsync();
        var result = await users.SetLockoutEnabledAsync(user, true);
        if (result.Succeeded)
        {
            result = await users.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);
        }
        if (result.Succeeded)
        {
            result = await users.UpdateSecurityStampAsync(user);
        }

        if (!result.Succeeded)
        {
            await transaction.RollbackAsync();
            return Describe(result);
        }

        await transaction.CommitAsync();
        return null;
    }

    // Member 2
    public async Task<string?> UnlockAsync(string id)
    {
        var user = await users.FindByIdAsync(id);
        if (user is null)
        {
            return "This account no longer exists.";
        }

        var result = await users.SetLockoutEndDateAsync(user, null);
        if (result.Succeeded)
        {
            result = await users.ResetAccessFailedCountAsync(user);
        }
        return result.Succeeded ? null : Describe(result);
    }

    // Member 2
    private IQueryable<UserRow> ToRows(IQueryable<ApplicationUser> query)
    {
        var now = timeProvider.GetUtcNow();
        return query.Select(u => new UserRow
        {
            Id = u.Id,
            FullName = u.FullName,
            Email = u.Email ?? "",
            IsLocked = u.LockoutEnd != null && u.LockoutEnd > now,
            Role = db.UserRoles
                .Where(ur => ur.UserId == u.Id)
                .SelectMany(ur => db.Roles.Where(r => r.Id == ur.RoleId))
                .Select(r => r.Name)
                .FirstOrDefault() ?? ""
        });
    }

    private static string Describe(IdentityResult result) =>
        string.Join(" ", result.Errors.Select(e => e.Description));
}

public class UserRow
{
    public string Id { get; init; } = "";
    public string FullName { get; init; } = "";
    public string Email { get; init; } = "";
    public string Role { get; init; } = "";
    public bool IsLocked { get; init; }
}
