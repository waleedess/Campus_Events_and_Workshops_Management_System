// Member 4
using System.Data.Common;
using CampusEvents.Data;
using CampusEvents.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Services;

public class CategoryService(ApplicationDbContext db)
{
    private const string DuplicateName = "A category with this name already exists.";

    public Task<List<CategoryRow>> ListAsync()
    {
        return db.Categories
            .OrderBy(c => c.Name)
            .Select(c => new CategoryRow
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                EventCount = c.Events.Count
            })
            .ToListAsync();
    }

    public Task<CategoryInput?> GetInputAsync(int id)
    {
        return db.Categories
            .Where(c => c.Id == id)
            .Select(c => new CategoryInput { Name = c.Name, Description = c.Description })
            .FirstOrDefaultAsync();
    }

    // Member 4
    // Adds a category when id is null. Returns null when it worked, or the message to show.
    public async Task<string?> SaveAsync(int? id, CategoryInput input)
    {
        var name = input.Name.Trim();
        if (await db.Categories.AnyAsync(c => c.Name == name && c.Id != id))
        {
            return DuplicateName;
        }

        Category? category;
        if (id is null)
        {
            category = new Category();
            db.Categories.Add(category);
        }
        else
        {
            category = await db.Categories.FirstOrDefaultAsync(c => c.Id == id);
            if (category is null)
            {
                return "This category no longer exists.";
            }
        }

        category.Name = name;
        category.Description = input.Description?.Trim();

        try
        {
            await db.SaveChangesAsync();
            return null;
        }
        catch (DbUpdateException)
        {
            // Someone else used the name in the meantime. The unique index refused it.
            return DuplicateName;
        }
    }

    // Member 4
    // Only while no event uses it.
    public async Task<bool> DeleteAsync(int id)
    {
        try
        {
            return await db.Categories
                .Where(c => c.Id == id && !c.Events.Any())
                .ExecuteDeleteAsync() == 1;
        }
        catch (DbException)
        {
            // An event started using it at this moment. The foreign key refused the delete.
            return false;
        }
    }
}

public class CategoryRow
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
    public string? Description { get; init; }
    public int EventCount { get; init; }
}
