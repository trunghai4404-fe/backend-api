using Backend.Domain.Entities;
using Backend.Domain.Enums;

namespace Backend.Application.Interfaces;

public interface ILoyaltyRepository
{
    Task<IReadOnlyList<MembershipTier>> GetMembershipTiersAsync(bool? isActive, CancellationToken ct);
    Task<MembershipTier?> FindMembershipTierByIdAsync(Guid id, CancellationToken ct);
    Task<MembershipTier?> FindMembershipTierByCodeAsync(string code, CancellationToken ct);
    Task<MembershipTier?> GetDefaultTierAsync(CancellationToken ct);
    Task<MembershipTier?> GetTierForLifetimePointsAsync(int lifetimePoints, CancellationToken ct);
    Task AddMembershipTierAsync(MembershipTier tier, CancellationToken ct);
    void RemoveMembershipTier(MembershipTier tier);

    Task<UserMembership?> FindMembershipByUserIdAsync(Guid userId, CancellationToken ct);
    Task<UserMembership?> FindMembershipByIdAsync(Guid id, CancellationToken ct);
    Task<(IReadOnlyList<UserMembership> Items, long Total)> SearchMembershipsAsync(Guid? userId, int page, int pageSize, CancellationToken ct);
    Task AddUserMembershipAsync(UserMembership membership, CancellationToken ct);
    void RemoveUserMembership(UserMembership membership);

    Task AddPointTransactionAsync(PointTransaction transaction, CancellationToken ct);
    Task<bool> ExistsPointTransactionAsync(PointSourceType sourceType, Guid sourceId, PointTransactionType type, CancellationToken ct);
    Task<(IReadOnlyList<PointTransaction> Items, long Total)> SearchPointTransactionsAsync(
        Guid? userId,
        PointTransactionType? type,
        int page,
        int pageSize,
        CancellationToken ct);

    Task<(IReadOnlyList<VoucherTemplate> Items, long Total)> SearchVoucherTemplatesAsync(bool? isActive, int page, int pageSize, CancellationToken ct);
    Task<VoucherTemplate?> FindVoucherTemplateByIdAsync(Guid id, CancellationToken ct);
    Task<VoucherTemplate?> FindVoucherTemplateByCodeAsync(string code, CancellationToken ct);
    Task AddVoucherTemplateAsync(VoucherTemplate template, CancellationToken ct);
    void RemoveVoucherTemplate(VoucherTemplate template);

    Task<(IReadOnlyList<UserVoucher> Items, long Total)> SearchUserVouchersAsync(
        Guid? userId,
        UserVoucherStatus? status,
        int page,
        int pageSize,
        CancellationToken ct);
    Task<UserVoucher?> FindUserVoucherByIdAsync(Guid id, CancellationToken ct);
    Task<UserVoucher?> FindUserVoucherByCodeAsync(string code, CancellationToken ct);
    Task<UserVoucher?> FindUserVoucherByUserAndCodeAsync(Guid userId, string code, CancellationToken ct);
    Task<bool> UserVoucherCodeExistsAsync(Guid userId, string code, CancellationToken ct);
    Task<IReadOnlyList<UserVoucher>> GetAvailableUserVouchersByCampaignAsync(Guid campaignId, CancellationToken ct);
    Task AddUserVoucherAsync(UserVoucher voucher, CancellationToken ct);
    Task AddUserVouchersAsync(IEnumerable<UserVoucher> vouchers, CancellationToken ct);
    void RemoveUserVoucher(UserVoucher voucher);

    Task<(IReadOnlyList<VoucherCampaign> Items, long Total)> SearchVoucherCampaignsAsync(
        VoucherCampaignStatus? status,
        int page,
        int pageSize,
        CancellationToken ct);
    Task<VoucherCampaign?> FindVoucherCampaignByIdAsync(Guid id, CancellationToken ct);
    Task AddVoucherCampaignAsync(VoucherCampaign campaign, CancellationToken ct);

    Task<IReadOnlyList<Guid>> GetActiveUserIdsAsync(CancellationToken ct);
    Task<IReadOnlyList<Guid>> GetActiveUserIdsByIdsAsync(IEnumerable<Guid> userIds, CancellationToken ct);
    Task<IReadOnlyList<Guid>> GetActiveUserIdsByTierCodesAsync(IEnumerable<string> tierCodes, CancellationToken ct);
    Task<IReadOnlyList<Guid>> GetActiveUserIdsByMinTierLevelAsync(int minTierLevel, CancellationToken ct);

    Task<(IReadOnlyList<VoucherExchangeOption> Items, long Total)> SearchExchangeOptionsAsync(
        bool? isActive,
        int page,
        int pageSize,
        CancellationToken ct);
    Task<VoucherExchangeOption?> FindExchangeOptionByIdAsync(Guid id, CancellationToken ct);
    Task AddExchangeOptionAsync(VoucherExchangeOption option, CancellationToken ct);
    void RemoveExchangeOption(VoucherExchangeOption option);

    Task AddVoucherRedemptionAsync(VoucherRedemption redemption, CancellationToken ct);
    Task<(IReadOnlyList<VoucherRedemption> Items, long Total)> SearchVoucherRedemptionsAsync(
        Guid? userId,
        int page,
        int pageSize,
        CancellationToken ct);

    Task SaveChangesAsync(CancellationToken ct);
}
