using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Repositories;

public class LoyaltyRepository : ILoyaltyRepository
{
    private readonly AppDbContext _db;

    public LoyaltyRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<MembershipTier>> GetMembershipTiersAsync(bool? isActive, CancellationToken ct)
    {
        var query = _db.MembershipTiers.AsQueryable();
        if (isActive.HasValue) query = query.Where(x => x.IsActive == isActive.Value);
        return await query.OrderBy(x => x.Level).ToListAsync(ct);
    }

    public Task<MembershipTier?> FindMembershipTierByIdAsync(Guid id, CancellationToken ct)
        => _db.MembershipTiers.FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<MembershipTier?> FindMembershipTierByCodeAsync(string code, CancellationToken ct)
        => _db.MembershipTiers.FirstOrDefaultAsync(x => x.Code == code, ct);

    public Task<MembershipTier?> GetDefaultTierAsync(CancellationToken ct)
        => _db.MembershipTiers
            .Where(x => x.IsActive)
            .OrderBy(x => x.MinLifetimePoints)
            .ThenBy(x => x.Level)
            .FirstOrDefaultAsync(ct);

    public Task<MembershipTier?> GetTierForLifetimePointsAsync(int lifetimePoints, CancellationToken ct)
        => _db.MembershipTiers
            .Where(x => x.IsActive && x.MinLifetimePoints <= lifetimePoints)
            .OrderByDescending(x => x.MinLifetimePoints)
            .ThenByDescending(x => x.Level)
            .FirstOrDefaultAsync(ct);

    public async Task AddMembershipTierAsync(MembershipTier tier, CancellationToken ct)
        => await _db.MembershipTiers.AddAsync(tier, ct);

    public void RemoveMembershipTier(MembershipTier tier) => _db.MembershipTiers.Remove(tier);

    public Task<UserMembership?> FindMembershipByUserIdAsync(Guid userId, CancellationToken ct)
        => _db.UserMemberships.Include(x => x.Tier).FirstOrDefaultAsync(x => x.UserId == userId, ct);

    public Task<UserMembership?> FindMembershipByIdAsync(Guid id, CancellationToken ct)
        => _db.UserMemberships.Include(x => x.Tier).FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task<(IReadOnlyList<UserMembership> Items, long Total)> SearchMembershipsAsync(Guid? userId, int page, int pageSize, CancellationToken ct)
    {
        var query = _db.UserMemberships.Include(x => x.Tier).AsQueryable();
        if (userId.HasValue) query = query.Where(x => x.UserId == userId.Value);

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.UpdatedAt ?? x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
        return (items, total);
    }

    public async Task AddUserMembershipAsync(UserMembership membership, CancellationToken ct)
        => await _db.UserMemberships.AddAsync(membership, ct);

    public void RemoveUserMembership(UserMembership membership) => _db.UserMemberships.Remove(membership);

    public async Task AddPointTransactionAsync(PointTransaction transaction, CancellationToken ct)
        => await _db.PointTransactions.AddAsync(transaction, ct);

    public Task<bool> ExistsPointTransactionAsync(PointSourceType sourceType, Guid sourceId, PointTransactionType type, CancellationToken ct)
        => _db.PointTransactions.AnyAsync(x => x.SourceType == sourceType && x.SourceId == sourceId && x.Type == type, ct);

    public async Task<(IReadOnlyList<PointTransaction> Items, long Total)> SearchPointTransactionsAsync(
        Guid? userId,
        PointTransactionType? type,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var query = _db.PointTransactions.AsQueryable();
        if (userId.HasValue) query = query.Where(x => x.UserId == userId.Value);
        if (type.HasValue) query = query.Where(x => x.Type == type.Value);

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
        return (items, total);
    }

    public async Task<(IReadOnlyList<VoucherTemplate> Items, long Total)> SearchVoucherTemplatesAsync(bool? isActive, int page, int pageSize, CancellationToken ct)
    {
        var query = _db.VoucherTemplates.AsQueryable();
        if (isActive.HasValue) query = query.Where(x => x.IsActive == isActive.Value);

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
        return (items, total);
    }

    public Task<VoucherTemplate?> FindVoucherTemplateByIdAsync(Guid id, CancellationToken ct)
        => _db.VoucherTemplates.FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<VoucherTemplate?> FindVoucherTemplateByCodeAsync(string code, CancellationToken ct)
        => _db.VoucherTemplates.FirstOrDefaultAsync(x => x.Code == code, ct);

    public async Task AddVoucherTemplateAsync(VoucherTemplate template, CancellationToken ct)
        => await _db.VoucherTemplates.AddAsync(template, ct);

    public void RemoveVoucherTemplate(VoucherTemplate template) => _db.VoucherTemplates.Remove(template);

    public async Task<(IReadOnlyList<UserVoucher> Items, long Total)> SearchUserVouchersAsync(
        Guid? userId,
        UserVoucherStatus? status,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var query = _db.UserVouchers.Include(x => x.VoucherTemplate).AsQueryable();
        if (userId.HasValue) query = query.Where(x => x.UserId == userId.Value);
        if (status.HasValue) query = query.Where(x => x.Status == status.Value);

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
        return (items, total);
    }

    public Task<UserVoucher?> FindUserVoucherByIdAsync(Guid id, CancellationToken ct)
        => _db.UserVouchers.Include(x => x.VoucherTemplate).FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<UserVoucher?> FindUserVoucherByCodeAsync(string code, CancellationToken ct)
        => _db.UserVouchers.Include(x => x.VoucherTemplate).FirstOrDefaultAsync(x => x.VoucherCode == code, ct);

    public Task<UserVoucher?> FindUserVoucherByUserAndCodeAsync(Guid userId, string code, CancellationToken ct)
        => _db.UserVouchers
            .Include(x => x.VoucherTemplate)
            .FirstOrDefaultAsync(x => x.UserId == userId && x.VoucherCode == code, ct);

    public Task<bool> UserVoucherCodeExistsAsync(Guid userId, string code, CancellationToken ct)
        => _db.UserVouchers.AnyAsync(x => x.UserId == userId && x.VoucherCode == code, ct);

    public async Task<IReadOnlyList<UserVoucher>> GetAvailableUserVouchersByCampaignAsync(Guid campaignId, CancellationToken ct)
        => await _db.UserVouchers
            .Where(x => x.CampaignId == campaignId && x.Status == UserVoucherStatus.AVAILABLE)
            .ToListAsync(ct);

    public async Task AddUserVoucherAsync(UserVoucher voucher, CancellationToken ct)
        => await _db.UserVouchers.AddAsync(voucher, ct);

    public async Task AddUserVouchersAsync(IEnumerable<UserVoucher> vouchers, CancellationToken ct)
        => await _db.UserVouchers.AddRangeAsync(vouchers, ct);

    public void RemoveUserVoucher(UserVoucher voucher) => _db.UserVouchers.Remove(voucher);

    public async Task<(IReadOnlyList<VoucherCampaign> Items, long Total)> SearchVoucherCampaignsAsync(
        VoucherCampaignStatus? status,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var query = _db.VoucherCampaigns.Include(x => x.VoucherTemplate).AsQueryable();
        if (status.HasValue) query = query.Where(x => x.Status == status.Value);

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
        return (items, total);
    }

    public Task<VoucherCampaign?> FindVoucherCampaignByIdAsync(Guid id, CancellationToken ct)
        => _db.VoucherCampaigns.Include(x => x.VoucherTemplate).FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task AddVoucherCampaignAsync(VoucherCampaign campaign, CancellationToken ct)
        => await _db.VoucherCampaigns.AddAsync(campaign, ct);

    public async Task<IReadOnlyList<Guid>> GetActiveUserIdsAsync(CancellationToken ct)
        => await _db.Users
            .Where(x => x.IsActive)
            .OrderBy(x => x.CreatedAt)
            .Select(x => x.Id)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Guid>> GetActiveUserIdsByIdsAsync(IEnumerable<Guid> userIds, CancellationToken ct)
    {
        var ids = userIds.Distinct().ToArray();
        return await _db.Users
            .Where(x => ids.Contains(x.Id) && x.IsActive)
            .OrderBy(x => x.CreatedAt)
            .Select(x => x.Id)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Guid>> GetActiveUserIdsByTierCodesAsync(IEnumerable<string> tierCodes, CancellationToken ct)
    {
        var codes = tierCodes.Select(x => x.Trim().ToUpper()).Where(x => x.Length > 0).Distinct().ToArray();
        return await _db.UserMemberships
            .Include(x => x.User)
            .Include(x => x.Tier)
            .Where(x => x.User.IsActive && codes.Contains(x.Tier.Code))
            .OrderBy(x => x.CreatedAt)
            .Select(x => x.UserId)
            .Distinct()
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Guid>> GetActiveUserIdsByMinTierLevelAsync(int minTierLevel, CancellationToken ct)
        => await _db.UserMemberships
            .Include(x => x.User)
            .Include(x => x.Tier)
            .Where(x => x.User.IsActive && x.Tier.Level >= minTierLevel)
            .OrderBy(x => x.CreatedAt)
            .Select(x => x.UserId)
            .Distinct()
            .ToListAsync(ct);

    public async Task<(IReadOnlyList<VoucherExchangeOption> Items, long Total)> SearchExchangeOptionsAsync(
        bool? isActive,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var query = _db.VoucherExchangeOptions
            .Include(x => x.VoucherTemplate)
            .Include(x => x.RequiredTier)
            .AsQueryable();
        if (isActive.HasValue) query = query.Where(x => x.IsActive == isActive.Value);

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
        return (items, total);
    }

    public Task<VoucherExchangeOption?> FindExchangeOptionByIdAsync(Guid id, CancellationToken ct)
        => _db.VoucherExchangeOptions
            .Include(x => x.VoucherTemplate)
            .Include(x => x.RequiredTier)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task AddExchangeOptionAsync(VoucherExchangeOption option, CancellationToken ct)
        => await _db.VoucherExchangeOptions.AddAsync(option, ct);

    public void RemoveExchangeOption(VoucherExchangeOption option) => _db.VoucherExchangeOptions.Remove(option);

    public async Task AddVoucherRedemptionAsync(VoucherRedemption redemption, CancellationToken ct)
        => await _db.VoucherRedemptions.AddAsync(redemption, ct);

    public async Task<(IReadOnlyList<VoucherRedemption> Items, long Total)> SearchVoucherRedemptionsAsync(
        Guid? userId,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var query = _db.VoucherRedemptions
            .Include(x => x.ExchangeOption)
            .Include(x => x.UserVoucher)
            .AsQueryable();
        if (userId.HasValue) query = query.Where(x => x.UserId == userId.Value);

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.RedeemedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
        return (items, total);
    }

    public Task SaveChangesAsync(CancellationToken ct) => _db.SaveChangesAsync(ct);
}
