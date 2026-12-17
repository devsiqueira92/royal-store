using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Domain.Payments;

namespace RoyalStore.Infrastructure.Persistence.Repositories;

public sealed class PaymentRepository : IPaymentRepository
{
    private readonly RoyalStoreContext _context;

    public PaymentRepository(RoyalStoreContext context)
    {
        _context = context;
    }

    public async Task AddRangeAsync(IEnumerable<Payment> payments, CancellationToken ct = default) =>
        await _context.Payments.AddRangeAsync(payments, ct);

    public async Task<Payment?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        await _context.Payments.Include(p => p.Fees).FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IReadOnlyList<Payment>> GetAllAsync(CancellationToken ct = default) =>
        await _context.Payments.AsNoTracking().Include(p => p.Fees).OrderBy(p => p.CreatedAt).ThenBy(p => p.PaymentType).ToListAsync(ct);

    public async Task<IReadOnlyList<Payment>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default) =>
        await _context.Payments.AsNoTracking().Include(p => p.Fees).Where(p => ids.Contains(p.Id)).ToListAsync(ct);

    public async Task<bool> ExistsByNormalizedNameAsync(
        string normalizedName, Guid? excludeId, CancellationToken ct = default) =>
        await _context.Payments.AnyAsync(
            p => p.NormalizedName == normalizedName && (excludeId == null || p.Id != excludeId), ct);

    public async Task<bool> HasSalesAsync(Guid id, CancellationToken ct = default) =>
        await _context.SalePayments.AnyAsync(p => p.PaymentId == id, ct);

    public async Task<int> CountActiveAsync(CancellationToken ct = default) =>
        await _context.Payments.CountAsync(p => p.Active, ct);

    public Task UpdateAsync(Payment payment, CancellationToken ct = default)
    {
        _context.Payments.Update(payment);
        return Task.CompletedTask;
    }
}
