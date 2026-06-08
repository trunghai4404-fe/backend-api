using Backend.Application.DTOs.Loyalty;
using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using System.Text.Json;

namespace Backend.Application.Services;

public class LoyaltyService
{
    private const int PointExpiryMonths = 12;
    private const int DefaultVoucherValidDays = 30;

    private readonly ILoyaltyRepository _loyalty;
    private readonly IInvoiceRepository _invoices;
    private readonly NotificationService _notifications;

    public LoyaltyService(
        ILoyaltyRepository loyalty,
        IInvoiceRepository invoices,
        NotificationService notifications)
    {
        _loyalty = loyalty;
        _invoices = invoices;
        _notifications = notifications;
    }

    public async Task<IReadOnlyList<MembershipTierDto>> GetMembershipTiersAsync(bool? isActive, CancellationToken ct)
        => (await _loyalty.GetMembershipTiersAsync(isActive, ct)).Select(MapTier).ToList();

    public async Task<MembershipTierDto?> GetMembershipTierAsync(Guid id, CancellationToken ct)
    {
        var tier = await _loyalty.FindMembershipTierByIdAsync(id, ct);
        return tier == null ? null : MapTier(tier);
    }

    public async Task<MembershipTierDto> CreateMembershipTierAsync(UpsertMembershipTierRequest req, CancellationToken ct)
    {
        ValidateTier(req);
        var existing = await _loyalty.FindMembershipTierByCodeAsync(NormalizeCode(req.Code), ct);
        if (existing != null) throw new InvalidOperationException("Mã hạng thành viên đã tồn tại.");

        var tier = new MembershipTier { Id = Guid.NewGuid() };
        ApplyTier(tier, req);
        await _loyalty.AddMembershipTierAsync(tier, ct);
        await _loyalty.SaveChangesAsync(ct);
        return MapTier(tier);
    }

    public async Task<MembershipTierDto> UpdateMembershipTierAsync(Guid id, UpsertMembershipTierRequest req, CancellationToken ct)
    {
        ValidateTier(req);
        var tier = await _loyalty.FindMembershipTierByIdAsync(id, ct)
            ?? throw new InvalidOperationException("Hạng thành viên không tồn tại.");

        var normalizedCode = NormalizeCode(req.Code);
        var existing = await _loyalty.FindMembershipTierByCodeAsync(normalizedCode, ct);
        if (existing != null && existing.Id != id) throw new InvalidOperationException("Mã hạng thành viên đã tồn tại.");

        ApplyTier(tier, req);
        await _loyalty.SaveChangesAsync(ct);
        return MapTier(tier);
    }

    public async Task DeleteMembershipTierAsync(Guid id, CancellationToken ct)
    {
        var tier = await _loyalty.FindMembershipTierByIdAsync(id, ct)
            ?? throw new InvalidOperationException("Hạng thành viên không tồn tại.");
        _loyalty.RemoveMembershipTier(tier);
        await _loyalty.SaveChangesAsync(ct);
    }

    public async Task<UserMembershipDto> GetOrCreateMembershipDtoAsync(Guid userId, CancellationToken ct)
    {
        var membership = await GetOrCreateMembershipAsync(userId, ct);
        await _loyalty.SaveChangesAsync(ct);
        return await MapMembershipWithNextTierAsync(membership, ct);
    }

    public async Task<LoyaltyPagedResult<UserMembershipDto>> SearchMembershipsAsync(Guid? userId, int page, int pageSize, CancellationToken ct)
    {
        (page, pageSize) = NormalizePage(page, pageSize);
        var (items, total) = await _loyalty.SearchMembershipsAsync(userId, page, pageSize, ct);
        
        var tiers = await _loyalty.GetMembershipTiersAsync(isActive: true, ct);
        var mappedItems = items.Select(x => {
            var nextTier = tiers
                .Where(t => t.Level > x.Tier.Level)
                .OrderBy(t => t.Level)
                .FirstOrDefault();
            return MapMembership(
                x,
                nextTier?.Name,
                nextTier?.MinLifetimePoints,
                nextTier != null ? Math.Max(0, nextTier.MinLifetimePoints - x.LifetimePoints) : null
            );
        }).ToList();

        return new LoyaltyPagedResult<UserMembershipDto>(page, pageSize, total, mappedItems);
    }

    public async Task<UserMembershipDto> UpsertUserMembershipAsync(Guid? id, UpsertUserMembershipRequest req, CancellationToken ct)
    {
        var tier = await _loyalty.FindMembershipTierByIdAsync(req.TierId, ct)
            ?? throw new InvalidOperationException("Hạng thành viên không tồn tại.");

        UserMembership membership;
        if (id.HasValue)
        {
            membership = await _loyalty.FindMembershipByIdAsync(id.Value, ct)
                ?? throw new InvalidOperationException("Membership của user không tồn tại.");
        }
        else
        {
            var existing = await _loyalty.FindMembershipByUserIdAsync(req.UserId, ct);
            if (existing != null) throw new InvalidOperationException("User đã có membership.");

            membership = new UserMembership
            {
                Id = Guid.NewGuid(),
                UserId = req.UserId,
                CreatedAt = DateTimeOffset.UtcNow
            };
            await _loyalty.AddUserMembershipAsync(membership, ct);
        }

        membership.TierId = req.TierId;
        membership.Tier = tier;
        membership.CurrentPoints = Math.Max(0, req.CurrentPoints);
        membership.LifetimePoints = Math.Max(0, req.LifetimePoints);
        membership.RedeemedPoints = Math.Max(0, req.RedeemedPoints);
        membership.ExpiredPoints = Math.Max(0, req.ExpiredPoints);
        membership.TierAchievedAt ??= DateTimeOffset.UtcNow;

        await _loyalty.SaveChangesAsync(ct);
        return await MapMembershipWithNextTierAsync(membership, ct);
    }

    private async Task<UserMembershipDto> MapMembershipWithNextTierAsync(UserMembership x, CancellationToken ct)
    {
        var tiers = await _loyalty.GetMembershipTiersAsync(isActive: true, ct);
        var nextTier = tiers
            .Where(t => t.Level > x.Tier.Level)
            .OrderBy(t => t.Level)
            .FirstOrDefault();

        string? nextTierName = nextTier?.Name;
        int? nextTierMinPoints = nextTier?.MinLifetimePoints;
        int? pointsToNextTier = nextTier != null ? Math.Max(0, nextTier.MinLifetimePoints - x.LifetimePoints) : null;

        return MapMembership(x, nextTierName, nextTierMinPoints, pointsToNextTier);
    }

    public async Task DeleteUserMembershipAsync(Guid id, CancellationToken ct)
    {
        var membership = await _loyalty.FindMembershipByIdAsync(id, ct)
            ?? throw new InvalidOperationException("Membership của user không tồn tại.");
        _loyalty.RemoveUserMembership(membership);
        await _loyalty.SaveChangesAsync(ct);
    }

    public async Task<PointTransactionDto> AdjustPointsAsync(AdjustPointsRequest req, CancellationToken ct)
    {
        if (req.Points == 0) throw new InvalidOperationException("Số điểm điều chỉnh phải khác 0.");

        var membership = await GetOrCreateMembershipAsync(req.UserId, ct);
        membership.CurrentPoints = Math.Max(0, membership.CurrentPoints + req.Points);
        if (req.Points > 0) membership.LifetimePoints += req.Points;

        var tx = new PointTransaction
        {
            Id = Guid.NewGuid(),
            UserId = req.UserId,
            MembershipId = membership.Id,
            Type = PointTransactionType.ADJUST,
            Points = req.Points,
            BalanceAfter = membership.CurrentPoints,
            SourceType = PointSourceType.ADMIN,
            Description = req.Description ?? "Quản trị viên điều chỉnh điểm",
            CreatedAt = DateTimeOffset.UtcNow
        };
        await _loyalty.AddPointTransactionAsync(tx, ct);

        await UpdateTierIfNeededAsync(membership, notify: false, ct);
        await _loyalty.SaveChangesAsync(ct);
        return MapPointTransaction(tx);
    }

    public async Task<LoyaltyPagedResult<PointTransactionDto>> SearchPointTransactionsAsync(Guid? userId, PointTransactionType? type, int page, int pageSize, CancellationToken ct)
    {
        (page, pageSize) = NormalizePage(page, pageSize);
        var (items, total) = await _loyalty.SearchPointTransactionsAsync(userId, type, page, pageSize, ct);
        return new LoyaltyPagedResult<PointTransactionDto>(page, pageSize, total, items.Select(MapPointTransaction).ToList());
    }

    public async Task<int> AwardPointsForPaidInvoiceAsync(Invoice invoice, CancellationToken ct)
    {
        if (invoice.Status != InvoiceStatus.PAID) return 0;
        if (await _loyalty.ExistsPointTransactionAsync(PointSourceType.INVOICE, invoice.Id, PointTransactionType.EARN, ct)) return 0;

        var membership = await GetOrCreateMembershipAsync(invoice.UserId, ct);
        var basePoints = (int)Math.Floor(invoice.Amount / 1000m) * 10;
        var earnedPoints = (int)Math.Floor(basePoints * membership.Tier.PointMultiplier);
        if (earnedPoints <= 0) return 0;

        membership.CurrentPoints += earnedPoints;
        membership.LifetimePoints += earnedPoints;
        membership.LastEarnedPointsAt = DateTimeOffset.UtcNow;

        var tx = new PointTransaction
        {
            Id = Guid.NewGuid(),
            UserId = invoice.UserId,
            MembershipId = membership.Id,
            Type = PointTransactionType.EARN,
            Points = earnedPoints,
            BalanceAfter = membership.CurrentPoints,
            SourceType = PointSourceType.INVOICE,
            SourceId = invoice.Id,
            Description = $"Tích điểm từ hóa đơn sạc",
            ExpiredAt = DateTimeOffset.UtcNow.AddMonths(PointExpiryMonths),
            CreatedAt = DateTimeOffset.UtcNow
        };
        await _loyalty.AddPointTransactionAsync(tx, ct);

        var upgradedTier = await UpdateTierIfNeededAsync(membership, notify: true, ct);
        await _loyalty.SaveChangesAsync(ct);

        await SendSafeNotificationAsync(
            invoice.UserId,
            "Cộng điểm thành công",
            $"Bạn đã nhận  {earnedPoints:N0} điểm từ hóa đơn sạc.",
            NotificationType.PROMOTION);

        if (upgradedTier != null)
        {
            await SendSafeNotificationAsync(
                invoice.UserId,
                "Chúc mừng lên hạng",
                $"Bạn đã đạt hạng {upgradedTier.Name}.",
                NotificationType.PROMOTION);
        }

        return earnedPoints;
    }

    public async Task<decimal> ApplyBookingMembershipDiscountAsync(Guid userId, decimal bookingFee, CancellationToken ct)
    {
        var membership = await GetOrCreateMembershipAsync(userId, ct);
        var discount = CalculatePercentDiscount(bookingFee, membership.Tier.BookingDiscountPercent, null);
        return decimal.Round(Math.Max(0m, bookingFee - discount), 0, MidpointRounding.AwayFromZero);
    }

    public async Task<decimal> ApplyChargingMembershipDiscountAsync(Guid userId, decimal amount, CancellationToken ct)
    {
        var membership = await GetOrCreateMembershipAsync(userId, ct);
        var discount = CalculatePercentDiscount(amount, membership.Tier.ChargingDiscountPercent, null);
        return decimal.Round(Math.Max(0m, amount - discount), 0, MidpointRounding.AwayFromZero);
    }

    public async Task<LoyaltyPagedResult<VoucherTemplateDto>> SearchVoucherTemplatesAsync(bool? isActive, int page, int pageSize, CancellationToken ct)
    {
        (page, pageSize) = NormalizePage(page, pageSize);
        var (items, total) = await _loyalty.SearchVoucherTemplatesAsync(isActive, page, pageSize, ct);
        return new LoyaltyPagedResult<VoucherTemplateDto>(page, pageSize, total, items.Select(MapVoucherTemplate).ToList());
    }

    public async Task<VoucherTemplateDto?> GetVoucherTemplateAsync(Guid id, CancellationToken ct)
    {
        var template = await _loyalty.FindVoucherTemplateByIdAsync(id, ct);
        return template == null ? null : MapVoucherTemplate(template);
    }

    public async Task<VoucherTemplateDto> CreateVoucherTemplateAsync(UpsertVoucherTemplateRequest req, CancellationToken ct)
    {
        ValidateVoucherTemplate(req);
        var code = NormalizeCode(req.Code);
        var existing = await _loyalty.FindVoucherTemplateByCodeAsync(code, ct);
        if (existing != null) throw new InvalidOperationException("Ma template voucher da ton tai.");

        var template = new VoucherTemplate { Id = Guid.NewGuid() };
        ApplyVoucherTemplate(template, req);
        await _loyalty.AddVoucherTemplateAsync(template, ct);
        await _loyalty.SaveChangesAsync(ct);
        return MapVoucherTemplate(template);
    }

    public async Task<VoucherTemplateDto> UpdateVoucherTemplateAsync(Guid id, UpsertVoucherTemplateRequest req, CancellationToken ct)
    {
        ValidateVoucherTemplate(req);
        var template = await _loyalty.FindVoucherTemplateByIdAsync(id, ct)
            ?? throw new InvalidOperationException("Template voucher khong ton tai.");

        var code = NormalizeCode(req.Code);
        var existing = await _loyalty.FindVoucherTemplateByCodeAsync(code, ct);
        if (existing != null && existing.Id != id) throw new InvalidOperationException("Ma template voucher da ton tai.");

        ApplyVoucherTemplate(template, req);
        await _loyalty.SaveChangesAsync(ct);
        return MapVoucherTemplate(template);
    }

    public async Task DeleteVoucherTemplateAsync(Guid id, CancellationToken ct)
    {
        var template = await _loyalty.FindVoucherTemplateByIdAsync(id, ct)
            ?? throw new InvalidOperationException("Template voucher khong ton tai.");
        _loyalty.RemoveVoucherTemplate(template);
        await _loyalty.SaveChangesAsync(ct);
    }

    public async Task<LoyaltyPagedResult<UserVoucherDto>> SearchUserVouchersAsync(Guid? userId, UserVoucherStatus? status, int page, int pageSize, CancellationToken ct)
    {
        (page, pageSize) = NormalizePage(page, pageSize);
        var (items, total) = await _loyalty.SearchUserVouchersAsync(userId, status, page, pageSize, ct);
        return new LoyaltyPagedResult<UserVoucherDto>(page, pageSize, total, items.Select(MapUserVoucher).ToList());
    }

    public async Task<UserVoucherDto?> GetUserVoucherAsync(Guid id, CancellationToken ct)
    {
        var voucher = await _loyalty.FindUserVoucherByIdAsync(id, ct);
        return voucher == null ? null : MapUserVoucher(voucher);
    }

    public Task<LoyaltyPagedResult<UserVoucherDto>> GetMyVouchersAsync(Guid userId, UserVoucherStatus? status, int page, int pageSize, CancellationToken ct)
        => SearchUserVouchersAsync(userId, status, page, pageSize, ct);

    public async Task<VoucherCampaignIssueResult> AdminIssueUserVouchersAsync(AdminIssueUserVoucherRequest req, Guid? createdByUserId, CancellationToken ct)
    {
        var template = await _loyalty.FindVoucherTemplateByIdAsync(req.VoucherTemplateId, ct)
            ?? throw new InvalidOperationException("Template voucher khong ton tai.");
        if (!template.IsActive) throw new InvalidOperationException("Mẫu voucher đã ngừng hoạt động.");

        var audienceType = req.AudienceType ?? VoucherCampaignAudienceType.ONE_USER;
        var targetUserIds = await ResolveCampaignUserIdsAsync(audienceType, req, ct);
        if (!targetUserIds.Any()) throw new InvalidOperationException("Không tìm thấy người dùng phù hợp để phát voucher.");

        var useSharedCode = req.UseSharedCode ?? audienceType != VoucherCampaignAudienceType.ONE_USER;
        if (audienceType == VoucherCampaignAudienceType.ONE_USER)
        {
            useSharedCode = false;
        }

        var expiredAt = req.ExpiredAt;
        if (!expiredAt.HasValue && req.ValidDays.HasValue)
        {
            if (req.ValidDays.Value <= 0) throw new InvalidOperationException("ValidDays phải lớn hơn 0.");
            expiredAt = DateTimeOffset.UtcNow.AddDays(req.ValidDays.Value);
        }

        var sharedVoucherCode = string.IsNullOrWhiteSpace(req.VoucherCode)
            ? GenerateCampaignCode(template.Code)
            : NormalizeVoucherCode(req.VoucherCode);

        var campaign = new VoucherCampaign
        {
            Id = Guid.NewGuid(),
            VoucherTemplateId = template.Id,
            VoucherTemplate = template,
            Name = string.IsNullOrWhiteSpace(req.CampaignName)
                ? $"Phat voucher {template.Code} - {DateTimeOffset.UtcNow:yyyyMMddHHmmss}"
                : req.CampaignName.Trim(),
            AudienceType = audienceType,
            AudienceConfigJson = BuildAudienceConfigJson(req),
            SharedVoucherCode = sharedVoucherCode,
            UseSharedCode = useSharedCode,
            IssuedFrom = req.IssuedFrom,
            ExpiredAt = expiredAt,
            TotalTargetUsers = targetUserIds.Count,
            CreatedByUserId = createdByUserId,
            Status = VoucherCampaignStatus.COMPLETED
        };

        var vouchers = new List<UserVoucher>();
        var skippedCount = 0;
        foreach (var userId in targetUserIds)
        {
            var voucherCode = useSharedCode ? sharedVoucherCode : GenerateVoucherCode(template.Code);
            if (!useSharedCode)
            {
                while (await _loyalty.UserVoucherCodeExistsAsync(userId, voucherCode, ct))
                {
                    voucherCode = GenerateVoucherCode(template.Code);
                }
            }

            if (await _loyalty.UserVoucherCodeExistsAsync(userId, voucherCode, ct))
            {
                skippedCount++;
                continue;
            }

            vouchers.Add(new UserVoucher
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                VoucherTemplateId = template.Id,
                VoucherTemplate = template,
                CampaignId = campaign.Id,
                Campaign = campaign,
                VoucherCode = voucherCode,
                Status = UserVoucherStatus.AVAILABLE,
                IssuedFrom = req.IssuedFrom,
                ExpiredAt = expiredAt,
                CreatedAt = DateTimeOffset.UtcNow
            });
        }

        campaign.IssuedCount = vouchers.Count;
        campaign.SkippedCount = skippedCount;

        await _loyalty.AddVoucherCampaignAsync(campaign, ct);
        await _loyalty.AddUserVouchersAsync(vouchers, ct);
        await _loyalty.SaveChangesAsync(ct);

        foreach (var userId in vouchers.Select(x => x.UserId).Distinct())
        {
            await SendSafeNotificationAsync(
                userId,
                "Bạn nhận được voucher mới",
                $"Voucher {sharedVoucherCode} đã được thêm vào ví voucher của bạn.",
                NotificationType.PROMOTION);
        }

        return new VoucherCampaignIssueResult(
            MapCampaign(campaign),
            campaign.TotalTargetUsers,
            campaign.IssuedCount,
            campaign.SkippedCount,
            sharedVoucherCode,
            vouchers.Select(MapUserVoucher).ToList());
    }

    public async Task<LoyaltyPagedResult<VoucherCampaignDto>> SearchVoucherCampaignsAsync(VoucherCampaignStatus? status, int page, int pageSize, CancellationToken ct)
    {
        (page, pageSize) = NormalizePage(page, pageSize);
        var (items, total) = await _loyalty.SearchVoucherCampaignsAsync(status, page, pageSize, ct);
        return new LoyaltyPagedResult<VoucherCampaignDto>(page, pageSize, total, items.Select(MapCampaign).ToList());
    }

    public async Task<VoucherCampaignDto?> GetVoucherCampaignAsync(Guid id, CancellationToken ct)
    {
        var campaign = await _loyalty.FindVoucherCampaignByIdAsync(id, ct);
        return campaign == null ? null : MapCampaign(campaign);
    }

    public async Task<VoucherCampaignDto> CancelVoucherCampaignAsync(Guid id, CancellationToken ct)
    {
        var campaign = await _loyalty.FindVoucherCampaignByIdAsync(id, ct)
            ?? throw new InvalidOperationException("Chiến dịch voucher không tồn tại.");
        campaign.Status = VoucherCampaignStatus.CANCELLED;
        var availableVouchers = await _loyalty.GetAvailableUserVouchersByCampaignAsync(id, ct);
        foreach (var voucher in availableVouchers)
        {
            voucher.Status = UserVoucherStatus.CANCELLED;
        }
        await _loyalty.SaveChangesAsync(ct);
        return MapCampaign(campaign);
    }

    public async Task<UserVoucherDto> AdminCreateUserVoucherAsync(AdminUpsertUserVoucherRequest req, CancellationToken ct)
    {
        var template = await _loyalty.FindVoucherTemplateByIdAsync(req.VoucherTemplateId, ct)
            ?? throw new InvalidOperationException("Mẫu voucher không tồn tại.");

        var voucher = new UserVoucher
        {
            Id = Guid.NewGuid(),
            UserId = req.UserId,
            VoucherTemplateId = req.VoucherTemplateId,
            VoucherTemplate = template,
            VoucherCode = string.IsNullOrWhiteSpace(req.VoucherCode) ? GenerateVoucherCode(template.Code) : NormalizeVoucherCode(req.VoucherCode),
            Status = req.Status,
            IssuedFrom = req.IssuedFrom,
            ExpiredAt = req.ExpiredAt,
            InvoiceId = req.InvoiceId,
            CreatedAt = DateTimeOffset.UtcNow
        };

        await _loyalty.AddUserVoucherAsync(voucher, ct);
        await _loyalty.SaveChangesAsync(ct);
        return MapUserVoucher(voucher);
    }

    public async Task<UserVoucherDto> AdminUpdateUserVoucherAsync(Guid id, AdminUpsertUserVoucherRequest req, CancellationToken ct)
    {
        var voucher = await _loyalty.FindUserVoucherByIdAsync(id, ct)
            ?? throw new InvalidOperationException("Voucher user không tồn tại.");
        var template = await _loyalty.FindVoucherTemplateByIdAsync(req.VoucherTemplateId, ct)
            ?? throw new InvalidOperationException("Mẫu voucher không tồn tại.");

        voucher.UserId = req.UserId;
        voucher.VoucherTemplateId = req.VoucherTemplateId;
        voucher.VoucherTemplate = template;
        if (!string.IsNullOrWhiteSpace(req.VoucherCode)) voucher.VoucherCode = NormalizeVoucherCode(req.VoucherCode);
        voucher.Status = req.Status;
        voucher.IssuedFrom = req.IssuedFrom;
        voucher.ExpiredAt = req.ExpiredAt;
        voucher.InvoiceId = req.InvoiceId;

        await _loyalty.SaveChangesAsync(ct);
        return MapUserVoucher(voucher);
    }

    public async Task DeleteUserVoucherAsync(Guid id, CancellationToken ct)
    {
        var voucher = await _loyalty.FindUserVoucherByIdAsync(id, ct)
            ?? throw new InvalidOperationException("Voucher user không tồn tại.");
        _loyalty.RemoveUserVoucher(voucher);
        await _loyalty.SaveChangesAsync(ct);
    }

    public async Task<LoyaltyPagedResult<VoucherExchangeOptionDto>> SearchExchangeOptionsAsync(bool? isActive, int page, int pageSize, CancellationToken ct)
    {
        (page, pageSize) = NormalizePage(page, pageSize);
        var (items, total) = await _loyalty.SearchExchangeOptionsAsync(isActive, page, pageSize, ct);
        return new LoyaltyPagedResult<VoucherExchangeOptionDto>(page, pageSize, total, items.Select(MapExchangeOption).ToList());
    }

    public async Task<VoucherExchangeOptionDto?> GetExchangeOptionAsync(Guid id, CancellationToken ct)
    {
        var option = await _loyalty.FindExchangeOptionByIdAsync(id, ct);
        return option == null ? null : MapExchangeOption(option);
    }

    public async Task<VoucherExchangeOptionDto> CreateExchangeOptionAsync(UpsertVoucherExchangeOptionRequest req, CancellationToken ct)
    {
        ValidateExchangeOption(req);
        var template = await _loyalty.FindVoucherTemplateByIdAsync(req.VoucherTemplateId, ct)
            ?? throw new InvalidOperationException("Mẫu voucher không tồn tại.");
        MembershipTier? requiredTier = null;
        if (req.RequiredTierId.HasValue)
        {
            requiredTier = await _loyalty.FindMembershipTierByIdAsync(req.RequiredTierId.Value, ct)
                ?? throw new InvalidOperationException("Hạng yêu cầu không tồn tại.");
        }

        var option = new VoucherExchangeOption { Id = Guid.NewGuid(), VoucherTemplate = template, RequiredTier = requiredTier };
        ApplyExchangeOption(option, req);
        await _loyalty.AddExchangeOptionAsync(option, ct);
        await _loyalty.SaveChangesAsync(ct);
        return MapExchangeOption(option);
    }

    public async Task<VoucherExchangeOptionDto> UpdateExchangeOptionAsync(Guid id, UpsertVoucherExchangeOptionRequest req, CancellationToken ct)
    {
        ValidateExchangeOption(req);
        var option = await _loyalty.FindExchangeOptionByIdAsync(id, ct)
            ?? throw new InvalidOperationException("Gói đổi voucher không tồn tại.");
        var template = await _loyalty.FindVoucherTemplateByIdAsync(req.VoucherTemplateId, ct)
            ?? throw new InvalidOperationException("Mẫu voucher không tồn tại.");
        MembershipTier? requiredTier = null;
        if (req.RequiredTierId.HasValue)
        {
            requiredTier = await _loyalty.FindMembershipTierByIdAsync(req.RequiredTierId.Value, ct)
                ?? throw new InvalidOperationException("Hạng yêu cầu không tồn tại.");
        }

        option.VoucherTemplate = template;
        option.RequiredTier = requiredTier;
        ApplyExchangeOption(option, req);
        await _loyalty.SaveChangesAsync(ct);
        return MapExchangeOption(option);
    }

    public async Task DeleteExchangeOptionAsync(Guid id, CancellationToken ct)
    {
        var option = await _loyalty.FindExchangeOptionByIdAsync(id, ct)
            ?? throw new InvalidOperationException("Gói đổi voucher không tồn tại.");
        _loyalty.RemoveExchangeOption(option);
        await _loyalty.SaveChangesAsync(ct);
    }

    public async Task<UserVoucherDto> RedeemVoucherAsync(Guid userId, RedeemVoucherRequest req, CancellationToken ct)
    {
        var option = await _loyalty.FindExchangeOptionByIdAsync(req.ExchangeOptionId, ct)
            ?? throw new InvalidOperationException("Gói đổi voucher không tồn tại.");

        ValidateExchangeOptionAvailable(option);
        var membership = await GetOrCreateMembershipAsync(userId, ct);
        if (option.RequiredTier != null && membership.Tier.Level < option.RequiredTier.Level)
            throw new InvalidOperationException($"Cần hạng {option.RequiredTier.Name} để đổi voucher này.");
        if (membership.CurrentPoints < option.PointsRequired)
            throw new InvalidOperationException("Số điểm hiện có không đủ để đổi voucher.");

        membership.CurrentPoints -= option.PointsRequired;
        membership.RedeemedPoints += option.PointsRequired;
        option.RedeemedCount += 1;

        var voucher = new UserVoucher
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            VoucherTemplateId = option.VoucherTemplateId,
            VoucherTemplate = option.VoucherTemplate,
            VoucherCode = GenerateVoucherCode(option.VoucherTemplate.Code),
            Status = UserVoucherStatus.AVAILABLE,
            IssuedFrom = VoucherIssuedFrom.POINT_REDEEM,
            ExpiredAt = DateTimeOffset.UtcNow.AddDays(option.ValidDays <= 0 ? DefaultVoucherValidDays : option.ValidDays),
            CreatedAt = DateTimeOffset.UtcNow
        };

        var redemption = new VoucherRedemption
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            ExchangeOptionId = option.Id,
            UserVoucherId = voucher.Id,
            UserVoucher = voucher,
            PointsUsed = option.PointsRequired,
            Status = VoucherRedemptionStatus.SUCCESS,
            RedeemedAt = DateTimeOffset.UtcNow
        };

        var tx = new PointTransaction
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            MembershipId = membership.Id,
            Type = PointTransactionType.REDEEM,
            Points = -option.PointsRequired,
            BalanceAfter = membership.CurrentPoints,
            SourceType = PointSourceType.VOUCHER_REDEEM,
            SourceId = redemption.Id,
            Description = $"Doi diem lay voucher {voucher.VoucherCode}",
            CreatedAt = DateTimeOffset.UtcNow
        };

        await _loyalty.AddUserVoucherAsync(voucher, ct);
        await _loyalty.AddVoucherRedemptionAsync(redemption, ct);
        await _loyalty.AddPointTransactionAsync(tx, ct);
        await _loyalty.SaveChangesAsync(ct);

        await SendSafeNotificationAsync(
            userId,
            "Đổi voucher thành công",
            $"Bạn đã đổi {option.PointsRequired:N0} điểm để lấy voucher {voucher.VoucherCode}.",
            NotificationType.PROMOTION);

        return MapUserVoucher(voucher);
    }

    public async Task<LoyaltyPagedResult<VoucherRedemptionDto>> SearchVoucherRedemptionsAsync(Guid? userId, int page, int pageSize, CancellationToken ct)
    {
        (page, pageSize) = NormalizePage(page, pageSize);
        var (items, total) = await _loyalty.SearchVoucherRedemptionsAsync(userId, page, pageSize, ct);
        return new LoyaltyPagedResult<VoucherRedemptionDto>(page, pageSize, total, items.Select(MapRedemption).ToList());
    }

    public async Task<VoucherPreviewResponse> PreviewVoucherAsync(Guid userId, Guid invoiceId, ApplyVoucherRequest req, CancellationToken ct)
    {
        var invoice = await _invoices.FindByIdAsync(invoiceId, ct)
            ?? throw new InvalidOperationException("óa đơn không tồn tại.");
        if (invoice.UserId != userId) throw new UnauthorizedAccessException("Bạn không có quyền thao tác hóa đơn này.");

        var (voucher, originalAmount, discountAmount, finalAmount) = await ValidateVoucherForInvoiceAsync(userId, invoice, req, ct);
        return new VoucherPreviewResponse(invoice.Id, voucher.Id, voucher.VoucherCode, originalAmount, discountAmount, finalAmount, invoice.Currency);
    }

    public async Task PrepareInvoiceVoucherAsync(Guid userId, Invoice invoice, ApplyVoucherRequest? req, CancellationToken ct)
    {
        if (req == null && !invoice.UserVoucherId.HasValue)
        {
            EnsureInvoiceOriginalAmount(invoice);
            var originalAmount = invoice.OriginalAmount;
            var discountedAmount = await ApplyChargingMembershipDiscountAsync(userId, originalAmount, ct);
            invoice.DiscountAmount = originalAmount - discountedAmount;
            invoice.Amount = discountedAmount;
            return;
        }

        if (req == null || (!req.UserVoucherId.HasValue && string.IsNullOrWhiteSpace(req.VoucherCode)))
        {
            invoice.UserVoucherId = null;
            EnsureInvoiceOriginalAmount(invoice);
            var originalAmount = invoice.OriginalAmount;
            var discountedAmount = await ApplyChargingMembershipDiscountAsync(userId, originalAmount, ct);
            invoice.DiscountAmount = originalAmount - discountedAmount;
            invoice.Amount = discountedAmount;
            return;
        }

        var effectiveRequest = req;
        var (voucher, originalAmountVal, discountAmount, finalAmount) = await ValidateVoucherForInvoiceAsync(userId, invoice, effectiveRequest, ct);
        invoice.UserVoucherId = voucher.Id;
        invoice.OriginalAmount = originalAmountVal;
        invoice.DiscountAmount = discountAmount;
        invoice.Amount = finalAmount;
    }

    public async Task MarkInvoiceVoucherUsedAsync(Invoice invoice, CancellationToken ct)
    {
        if (!invoice.UserVoucherId.HasValue || invoice.DiscountAmount <= 0m) return;

        var voucher = await _loyalty.FindUserVoucherByIdAsync(invoice.UserVoucherId.Value, ct);
        if (voucher == null || voucher.Status == UserVoucherStatus.USED) return;

        if (voucher.Status != UserVoucherStatus.AVAILABLE)
            throw new InvalidOperationException("Voucher đã không còn khả dụng.");

        voucher.Status = UserVoucherStatus.USED;
        voucher.UsedAt = DateTimeOffset.UtcNow;
        voucher.InvoiceId = invoice.Id;
        voucher.VoucherTemplate.UsedCount += 1;
    }

    private async Task<UserMembership> GetOrCreateMembershipAsync(Guid userId, CancellationToken ct)
    {
        var membership = await _loyalty.FindMembershipByUserIdAsync(userId, ct);
        if (membership != null) return membership;

        var tier = await _loyalty.GetDefaultTierAsync(ct)
            ?? throw new InvalidOperationException("Chưa cấu hình hạng thành viên mặc định.");

        membership = new UserMembership
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TierId = tier.Id,
            Tier = tier,
            TierAchievedAt = DateTimeOffset.UtcNow,
            CreatedAt = DateTimeOffset.UtcNow
        };
        await _loyalty.AddUserMembershipAsync(membership, ct);
        return membership;
    }

    private async Task<MembershipTier?> UpdateTierIfNeededAsync(UserMembership membership, bool notify, CancellationToken ct)
    {
        var bestTier = await _loyalty.GetTierForLifetimePointsAsync(membership.LifetimePoints, ct);
        if (bestTier == null || bestTier.Level <= membership.Tier.Level) return null;

        membership.TierId = bestTier.Id;
        membership.Tier = bestTier;
        membership.TierAchievedAt = DateTimeOffset.UtcNow;
        return notify ? bestTier : null;
    }

    private async Task<(UserVoucher Voucher, decimal OriginalAmount, decimal DiscountAmount, decimal FinalAmount)> ValidateVoucherForInvoiceAsync(
        Guid userId,
        Invoice invoice,
        ApplyVoucherRequest req,
        CancellationToken ct)
    {
        if (invoice.Status == InvoiceStatus.PAID)
            throw new InvalidOperationException("Hoa don da duoc thanh toan.");

        UserVoucher? voucher = req.UserVoucherId.HasValue
            ? await _loyalty.FindUserVoucherByIdAsync(req.UserVoucherId.Value, ct)
            : null;

        if (voucher == null && !string.IsNullOrWhiteSpace(req.VoucherCode))
            voucher = await _loyalty.FindUserVoucherByUserAndCodeAsync(userId, NormalizeVoucherCode(req.VoucherCode), ct);

        if (voucher == null) throw new InvalidOperationException("Voucher không tồn tại.");
        if (voucher.UserId != userId) throw new UnauthorizedAccessException("Voucher không thuộc về bạn.");
        if (voucher.Status != UserVoucherStatus.AVAILABLE) throw new InvalidOperationException("Voucher không khả dụng.");
        if (voucher.ExpiredAt.HasValue && voucher.ExpiredAt.Value <= DateTimeOffset.UtcNow)
        {
            voucher.Status = UserVoucherStatus.EXPIRED;
            await _loyalty.SaveChangesAsync(ct);
            throw new InvalidOperationException("Voucher đã hết hạn.");
        }

        var template = voucher.VoucherTemplate;
        if (!template.IsActive) throw new InvalidOperationException("Voucher đã ngưng hoạt động.");
        if (template.ApplicableType != VoucherApplicableType.CHARGING_INVOICE)
            throw new InvalidOperationException("Voucher không áp dụng cho hóa đơn này.");
        if (template.UsageLimit.HasValue && template.UsedCount >= template.UsageLimit.Value)
            throw new InvalidOperationException("Voucher đã hết lượt sử dụng.");

        var originalAmount = invoice.OriginalAmount > 0m ? invoice.OriginalAmount : invoice.Amount;

        // Calculate membership discount
        var discountedByMembership = await ApplyChargingMembershipDiscountAsync(userId, originalAmount, ct);
        var membershipDiscount = originalAmount - discountedByMembership;
        var amountAfterMembership = Math.Max(0m, originalAmount - membershipDiscount);

        if (template.MinInvoiceAmount.HasValue && amountAfterMembership < template.MinInvoiceAmount.Value)
            throw new InvalidOperationException($"Hóa đơn tối thiểu {template.MinInvoiceAmount.Value:N0} VND để dùng voucher.");

        var voucherDiscount = template.DiscountType == VoucherDiscountType.FIXED_AMOUNT
            ? template.DiscountValue
            : CalculatePercentDiscount(amountAfterMembership, template.DiscountValue, template.MaxDiscountAmount);
        voucherDiscount = decimal.Round(Math.Min(amountAfterMembership, Math.Max(0m, voucherDiscount)), 0, MidpointRounding.AwayFromZero);
        
        var totalDiscount = membershipDiscount + voucherDiscount;
        var finalAmount = decimal.Round(Math.Max(0m, originalAmount - totalDiscount), 0, MidpointRounding.AwayFromZero);

        return (voucher, originalAmount, totalDiscount, finalAmount);
    }

    private static decimal CalculatePercentDiscount(decimal amount, decimal percent, decimal? maxDiscount)
    {
        var discount = amount * percent / 100m;
        if (maxDiscount.HasValue) discount = Math.Min(discount, maxDiscount.Value);
        return discount;
    }

    private static void EnsureInvoiceOriginalAmount(Invoice invoice)
    {
        if (invoice.OriginalAmount <= 0m) invoice.OriginalAmount = invoice.Amount;
    }

    private static void ValidateTier(UpsertMembershipTierRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Code)) throw new InvalidOperationException("Mã hạng là bắt buộc.");
        if (string.IsNullOrWhiteSpace(req.Name)) throw new InvalidOperationException("Tên hạng là bắt buộc.");
        if (req.Level < 0) throw new InvalidOperationException("Cấp bậc không hợp lệ.");
        if (req.MinLifetimePoints < 0) throw new InvalidOperationException("Điểm tối thiểu không hợp lệ.");
        if (req.PointMultiplier <= 0) throw new InvalidOperationException("Hệ số nhân điểm phải lớn hơn 0.");
    }

    private static void ApplyTier(MembershipTier tier, UpsertMembershipTierRequest req)
    {
        tier.Code = NormalizeCode(req.Code);
        tier.Name = req.Name.Trim();
        tier.Level = req.Level;
        tier.MinLifetimePoints = req.MinLifetimePoints;
        tier.PointMultiplier = req.PointMultiplier;
        tier.ChargingDiscountPercent = req.ChargingDiscountPercent;
        tier.BookingDiscountPercent = req.BookingDiscountPercent;
        tier.PriorityBooking = req.PriorityBooking;
        tier.BenefitDescription = req.BenefitDescription;
        tier.IsActive = req.IsActive;
    }

    private static void ValidateVoucherTemplate(UpsertVoucherTemplateRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Code)) throw new InvalidOperationException("Mã voucher template là bắt buộc.");
        if (string.IsNullOrWhiteSpace(req.Name)) throw new InvalidOperationException("Tên voucher là bắt buộc.");
        if (req.DiscountValue <= 0) throw new InvalidOperationException("Giá trị giảm phải lớn hơn 0.");
        if (req.DiscountType == VoucherDiscountType.PERCENTAGE && req.DiscountValue > 100)
            throw new InvalidOperationException("Phần trăm giảm không được vượt quá 100.");
    }

    private static void ApplyVoucherTemplate(VoucherTemplate template, UpsertVoucherTemplateRequest req)
    {
        template.Code = NormalizeCode(req.Code);
        template.Name = req.Name.Trim();
        template.Description = req.Description;
        template.DiscountType = req.DiscountType;
        template.DiscountValue = req.DiscountValue;
        template.MaxDiscountAmount = req.MaxDiscountAmount;
        template.MinInvoiceAmount = req.MinInvoiceAmount;
        template.ApplicableType = req.ApplicableType;
        template.UsageLimit = req.UsageLimit;
        template.IsActive = req.IsActive;
    }

    private static void ValidateExchangeOption(UpsertVoucherExchangeOptionRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Name)) throw new InvalidOperationException("Tên gói đổi là bắt buộc.");
        if (req.PointsRequired <= 0) throw new InvalidOperationException("Điểm cần đổi phải lớn hơn 0.");
        if (req.ValidDays <= 0) throw new InvalidOperationException("Số ngày hiệu lực phải lớn hơn 0.");
        if (req.StartAt.HasValue && req.EndAt.HasValue && req.StartAt.Value >= req.EndAt.Value)
            throw new InvalidOperationException("Thời gian bắt đầu phải nhỏ hơn thời gian kết thúc.");
    }

    private static void ApplyExchangeOption(VoucherExchangeOption option, UpsertVoucherExchangeOptionRequest req)
    {
        option.VoucherTemplateId = req.VoucherTemplateId;
        option.Name = req.Name.Trim();
        option.PointsRequired = req.PointsRequired;
        option.QuantityLimit = req.QuantityLimit;
        option.RequiredTierId = req.RequiredTierId;
        option.ValidDays = req.ValidDays;
        option.IsActive = req.IsActive;
        option.StartAt = req.StartAt;
        option.EndAt = req.EndAt;
    }

    private static void ValidateExchangeOptionAvailable(VoucherExchangeOption option)
    {
        var now = DateTimeOffset.UtcNow;
        if (!option.IsActive) throw new InvalidOperationException("Gói đổi voucher đã ngưng hoạt động.");
        if (!option.VoucherTemplate.IsActive) throw new InvalidOperationException("Voucher đã ngưng hoạt động.");
        if (option.StartAt.HasValue && option.StartAt.Value > now) throw new InvalidOperationException("Gói đổi voucher chưa bắt đầu.");
        if (option.EndAt.HasValue && option.EndAt.Value < now) throw new InvalidOperationException("Gói đổi voucher đã kết thúc.");
        if (option.QuantityLimit.HasValue && option.RedeemedCount >= option.QuantityLimit.Value)
            throw new InvalidOperationException("Gói đổi voucher đã hết số lượng.");
    }

    private async Task<IReadOnlyList<Guid>> ResolveCampaignUserIdsAsync(
        VoucherCampaignAudienceType audienceType,
        AdminIssueUserVoucherRequest req,
        CancellationToken ct)
    {
        return audienceType switch
        {
            VoucherCampaignAudienceType.ONE_USER => await ResolveOneUserAsync(req.UserId, ct),
            VoucherCampaignAudienceType.SELECTED_USERS => await ResolveSelectedUsersAsync(req.UserIds, ct),
            VoucherCampaignAudienceType.ALL_USERS => await _loyalty.GetActiveUserIdsAsync(ct),
            VoucherCampaignAudienceType.TIER_CODES => await ResolveTierCodesAsync(req.TierCodes, ct),
            VoucherCampaignAudienceType.MIN_TIER_LEVEL => await ResolveMinTierLevelAsync(req.MinTierLevel, ct),
            _ => throw new InvalidOperationException("Kiểu khách hàng không hợp lệ.")
        };
    }

    private async Task<IReadOnlyList<Guid>> ResolveOneUserAsync(Guid? userId, CancellationToken ct)
    {
        if (!userId.HasValue) throw new InvalidOperationException("UserId là bắt buộc khi phát voucher cho 1 user.");
        return await _loyalty.GetActiveUserIdsByIdsAsync(new[] { userId.Value }, ct);
    }

    private async Task<IReadOnlyList<Guid>> ResolveSelectedUsersAsync(Guid[]? userIds, CancellationToken ct)
    {
        if (userIds == null || userIds.Length == 0)
            throw new InvalidOperationException("UserIds là bắt buộc khi phát voucher cho nhóm người dùng được chọn.");
        return await _loyalty.GetActiveUserIdsByIdsAsync(userIds, ct);
    }

    private async Task<IReadOnlyList<Guid>> ResolveTierCodesAsync(string[]? tierCodes, CancellationToken ct)
    {
        if (tierCodes == null || tierCodes.Length == 0)
            throw new InvalidOperationException("TierCodes là bắt buộc khi phát voucher theo hạng thành viên.");
        return await _loyalty.GetActiveUserIdsByTierCodesAsync(tierCodes.Select(NormalizeCode), ct);
    }

    private async Task<IReadOnlyList<Guid>> ResolveMinTierLevelAsync(int? minTierLevel, CancellationToken ct)
    {
        if (!minTierLevel.HasValue)
            throw new InvalidOperationException("MinTierLevel là bắt buộc khi phát voucher theo hạng tối thiểu.");
        return await _loyalty.GetActiveUserIdsByMinTierLevelAsync(minTierLevel.Value, ct);
    }

    private static string BuildAudienceConfigJson(AdminIssueUserVoucherRequest req)
    {
        var config = new
        {
            req.UserId,
            req.UserIds,
            TierCodes = req.TierCodes?.Select(NormalizeCode).ToArray(),
            req.MinTierLevel,
            req.ValidDays
        };
        return JsonSerializer.Serialize(config);
    }

    private async Task SendSafeNotificationAsync(Guid userId, string title, string body, NotificationType type)
    {
        try
        {
            await _notifications.SendPushNotificationAsync(userId, title, body, type, null);
        }
        catch
        {
            // Loyalty actions should not fail only because push notification fails.
        }
    }

    private static string NormalizeCode(string code) => code.Trim().ToUpperInvariant();
    private static string NormalizeVoucherCode(string code) => code.Trim().ToUpperInvariant();
    private static string GenerateVoucherCode(string prefix) => $"{NormalizeCode(prefix)}-{Guid.NewGuid().ToString("N")[..10].ToUpperInvariant()}";
    private static string GenerateCampaignCode(string prefix) => $"{NormalizeCode(prefix)}-CAM-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
    private static (int Page, int PageSize) NormalizePage(int page, int pageSize) => (Math.Max(1, page), Math.Clamp(pageSize, 1, 100));

    private static MembershipTierDto MapTier(MembershipTier x) => new(
        x.Id, x.Code, x.Name, x.Level, x.MinLifetimePoints, x.PointMultiplier,
        x.ChargingDiscountPercent, x.BookingDiscountPercent, x.PriorityBooking,
        x.BenefitDescription, x.IsActive, x.CreatedAt, x.UpdatedAt);

    private static UserMembershipDto MapMembership(UserMembership x)
        => MapMembership(x, null, null, null);

    private static UserMembershipDto MapMembership(
        UserMembership x,
        string? nextTierName,
        int? nextTierMinPoints,
        int? pointsToNextTier) => new(
        x.Id, x.UserId, MapTier(x.Tier), x.CurrentPoints, x.LifetimePoints,
        x.RedeemedPoints, x.ExpiredPoints, x.LastEarnedPointsAt, x.TierAchievedAt,
        x.CreatedAt, x.UpdatedAt,
        nextTierName, nextTierMinPoints, pointsToNextTier);

    private static PointTransactionDto MapPointTransaction(PointTransaction x) => new(
        x.Id, x.UserId, x.MembershipId, x.Type, x.Points, x.BalanceAfter,
        x.SourceType, x.SourceId, x.Description, x.ExpiredAt, x.CreatedAt);

    private static VoucherTemplateDto MapVoucherTemplate(VoucherTemplate x) => new(
        x.Id, x.Code, x.Name, x.Description, x.DiscountType, x.DiscountValue,
        x.MaxDiscountAmount, x.MinInvoiceAmount, x.ApplicableType, x.UsageLimit,
        x.UsedCount, x.IsActive, x.CreatedAt, x.UpdatedAt);

    private static UserVoucherDto MapUserVoucher(UserVoucher x) => new(
        x.Id, x.UserId, x.VoucherTemplateId, x.CampaignId, x.VoucherTemplate.Code, x.VoucherTemplate.Name,
        x.VoucherCode, x.Status, x.IssuedFrom, x.VoucherTemplate.DiscountType,
        x.VoucherTemplate.DiscountValue, x.VoucherTemplate.MaxDiscountAmount,
        x.VoucherTemplate.MinInvoiceAmount, x.VoucherTemplate.ApplicableType,
        x.ExpiredAt, x.UsedAt, x.InvoiceId, x.CreatedAt);

    private static VoucherCampaignDto MapCampaign(VoucherCampaign x) => new(
        x.Id, x.VoucherTemplateId, x.VoucherTemplate.Code, x.VoucherTemplate.Name,
        x.Name, x.AudienceType, x.AudienceConfigJson, x.SharedVoucherCode,
        x.UseSharedCode, x.IssuedFrom, x.ExpiredAt, x.TotalTargetUsers,
        x.IssuedCount, x.SkippedCount, x.Status, x.CreatedByUserId,
        x.CreatedAt, x.UpdatedAt);

    private static VoucherExchangeOptionDto MapExchangeOption(VoucherExchangeOption x) => new(
        x.Id, x.VoucherTemplateId, x.VoucherTemplate.Code, x.VoucherTemplate.Name,
        x.Name, x.PointsRequired, x.QuantityLimit, x.RedeemedCount,
        x.RequiredTierId, x.RequiredTier?.Code, x.ValidDays, x.IsActive,
        x.StartAt, x.EndAt, x.CreatedAt);

    private static VoucherRedemptionDto MapRedemption(VoucherRedemption x) => new(
        x.Id, x.UserId, x.ExchangeOptionId, x.UserVoucherId, x.PointsUsed, x.Status, x.RedeemedAt);
}
