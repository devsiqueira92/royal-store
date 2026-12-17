using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Categories.DTOs;
using RoyalStore.Domain.Catalog;

namespace RoyalStore.Infrastructure.Persistence.Repositories;

public sealed class CategoryRepository : ICategoryRepository
{
    private readonly RoyalStoreContext _context;

    public CategoryRepository(RoyalStoreContext context)
    {
        _context = context;
    }

    public async Task AddAsync(Category category, CancellationToken ct = default) =>
        await _context.Categories.AddAsync(category, ct);

    public async Task<Category?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        await _context.Categories.FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task<IReadOnlyList<CategoryResponse>> GetAllAsync(CancellationToken ct = default) =>
        await _context.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ThenBy(c => c.Id)
            .Select(c => new CategoryResponse(c.Id, c.Name, c.Description, c.Color, c.IsActive, c.Products.Count))
            .ToListAsync(ct);

    public async Task<bool> ExistsByNameAsync(string name, Guid? excludeId, CancellationToken ct = default) =>
        await _context.Categories.AnyAsync(
            c => c.Name == name && (excludeId == null || c.Id != excludeId),
            ct);

    public Task UpdateAsync(Category category, CancellationToken ct = default)
    {
        _context.Categories.Update(category);
        return Task.CompletedTask;
    }

    public async Task<bool> HasProductsAsync(Guid categoryId, CancellationToken ct = default) =>
        await _context.Products.AnyAsync(p => p.CategoryId == categoryId, ct);

    public async Task<bool> HasSalesAsync(Guid categoryId, CancellationToken ct = default) =>
        await _context.SaleItems.AnyAsync(i => i.CategoryId == categoryId, ct);

    public Task DeleteAsync(Category category, CancellationToken ct = default)
    {
        _context.Categories.Remove(category);
        return Task.CompletedTask;
    }
}
