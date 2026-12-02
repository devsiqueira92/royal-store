namespace RoyalStore.Application.Products.Queries.GetProducts;

/// <summary>
/// Keyset key of the products list: newest first by <see cref="CreatedAt"/>, then by <see cref="Id"/>
/// so products created at the same instant keep a stable order (067 FR-010). CreatedAt never changes,
/// so editing a product while the list is scrolled does not move it between pages.
/// </summary>
public sealed record ProductsListCursor(DateTimeOffset CreatedAt, Guid Id);
