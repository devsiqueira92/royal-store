using RoyalStore.Application.Categories.DTOs;
using RoyalStore.Domain.Catalog;

namespace RoyalStore.Application.Abstractions.Data;

public interface ICategoryRepository
{
    Task AddAsync(Category category, CancellationToken ct = default);
    Task<Category?> GetByIdAsync(Guid id, CancellationToken ct = default);
    /// <summary>Every category of the store, by name, with its product count. Read-only projection.</summary>
    Task<IReadOnlyList<CategoryResponse>> GetAllAsync(CancellationToken ct = default);
    Task<bool> ExistsByNameAsync(string name, Guid? excludeId, CancellationToken ct = default);
    Task UpdateAsync(Category category, CancellationToken ct = default);
    Task<bool> HasProductsAsync(Guid categoryId, CancellationToken ct = default);

    /// <summary>Whether a sale line was sold under the category (snapshot kept after its product is deleted).</summary>
    Task<bool> HasSalesAsync(Guid categoryId, CancellationToken ct = default);
    Task DeleteAsync(Category category, CancellationToken ct = default);
}
