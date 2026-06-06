using Backend.Application.DTOs.Wallets;
using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Domain.Enums;

namespace Backend.Application.Services;

public class WalletService
{
    private readonly IWalletRepository _walletRepo;
    private readonly IVnPayService _vnPayService;
    private readonly IPaymentTransactionRepository _paymentRepo;

    public WalletService(
        IWalletRepository walletRepo,
        IVnPayService vnPayService,
        IPaymentTransactionRepository paymentRepo)
    {
        _walletRepo = walletRepo;
        _vnPayService = vnPayService;
        _paymentRepo = paymentRepo;
    }

    public async Task<WalletResponse> GetMyWalletAsync(Guid userId, CancellationToken ct)
    {
        var wallet = await _walletRepo.GetOrCreateByUserIdAsync(userId, ct);
        return MapToResponse(wallet);
    }

    public async Task<PagedResult<WalletTransactionResponse>> GetMyTransactionsAsync(Guid userId, int page, int pageSize, CancellationToken ct)
    {
        var wallet = await _walletRepo.GetOrCreateByUserIdAsync(userId, ct);
        var (items, total) = await _walletRepo.GetTransactionsAsync(wallet.Id, page, pageSize, ct);

        var mappedItems = items.Select(MapToTxResponse).ToList();
        return new PagedResult<WalletTransactionResponse>(page, pageSize, total, mappedItems);
    }

    public async Task<PagedResult<WalletTransactionSummaryResponse>> GetMyTransactionsSummaryAsync(Guid userId, int page, int pageSize, CancellationToken ct)
    {
        var wallet = await _walletRepo.GetOrCreateByUserIdAsync(userId, ct);
        var (items, total) = await _walletRepo.GetTransactionsRichAsync(wallet.Id, page, pageSize, ct);

        var mapped = items.Select(x => new WalletTransactionSummaryResponse(
            x.Id,
            x.WalletId,
            x.Amount,
            x.TxType,
            x.ReferenceId,
            x.Description,
            x.CreatedAt,
            x.SessionId,
            x.InvoiceId,
            x.PaymentStatus
        )).ToList();

        return new PagedResult<WalletTransactionSummaryResponse>(page, pageSize, total, mapped);
    }

    public async Task<WalletTransactionDetailResponse?> GetTransactionDetailAsync(Guid userId, Guid txId, CancellationToken ct)
    {
        var wallet = await _walletRepo.GetOrCreateByUserIdAsync(userId, ct);
        return await _walletRepo.GetTransactionDetailAsync(wallet.Id, txId, ct);
    }

    // Mock Topup Flow for Phase 1 MVP
    public async Task<WalletTransactionResponse> TopupAsync(Guid userId, TopupRequest req, CancellationToken ct)
    {
        if (req.Amount <= 0) throw new ArgumentException("Amount phải lớn hơn 0");

        var wallet = await _walletRepo.GetOrCreateByUserIdAsync(userId, ct);

        wallet.Balance += req.Amount;

        var tx = new WalletTransaction
        {
            WalletId = wallet.Id,
            Amount = req.Amount,
            TxType = WalletTxType.TOPUP,
            ReferenceId = "MOCK-TOPUP-" + Guid.NewGuid().ToString("N")[..8].ToUpper(),
            Description = req.Description ?? "Nạp tiền vào ví"
        };

        await _walletRepo.AddTransactionAsync(tx, ct);
        await _walletRepo.SaveChangesAsync(ct);

        return MapToTxResponse(tx);
    }

    public async Task<Backend.Application.DTOs.Payment.PaymentResponse> TopupVnpayAsync(Guid userId, TopupRequest req, string clientIpAddress, CancellationToken ct)
    {
        if (req.Amount <= 0) throw new ArgumentException("Amount phải lớn hơn 0");

        var transaction = new PaymentTransaction
        {
            UserId = userId,
            Amount = req.Amount,
            Provider = "VNPAY",
            Status = PaymentStatus.PENDING,
            Type = PaymentType.TOPUP,
            Description = req.Description ?? "Nạp tiền vào ví qua VNPay"
        };

        await _paymentRepo.AddAsync(transaction, ct);
        await _paymentRepo.SaveChangesAsync(ct);

        string paymentUrl = _vnPayService.CreatePaymentUrl(transaction, clientIpAddress);

        return new Backend.Application.DTOs.Payment.PaymentResponse(
            Success: true,
            Message: "Tạo link thanh toán VNPay thành công",
            PaymentUrl: paymentUrl,
            TransactionId: transaction.Id
        );
    }

    public async Task<WalletTransactionResponse> WithdrawAsync(Guid userId, WithdrawRequest req, CancellationToken ct)
    {
        if (req.Amount <= 0) throw new ArgumentException("Số tiền cần rút phải lớn hơn 0");

        var wallet = await _walletRepo.GetOrCreateByUserIdAsync(userId, ct);
        if (wallet.Balance < req.Amount)
        {
            throw new InvalidOperationException("Số dư không đủ để thực hiện giao dịch");
        }

        wallet.Balance -= req.Amount;

        var tx = new WalletTransaction
        {
            WalletId = wallet.Id,
            Amount = -req.Amount,
            TxType = WalletTxType.WITHDRAW,
            ReferenceId = "WITHDRAW-" + Guid.NewGuid().ToString("N")[..8].ToUpper(),
            Description = req.Description ?? "Rút tiền từ ví"
        };

        await _walletRepo.AddTransactionAsync(tx, ct);
        await _walletRepo.SaveChangesAsync(ct);

        return MapToTxResponse(tx);
    }

    private static WalletResponse MapToResponse(Wallet w) => new(
        w.Id,
        w.UserId,
        w.Balance,
        w.CreatedAt,
        w.UpdatedAt
    );

    private static WalletTransactionResponse MapToTxResponse(WalletTransaction tx) => new(
        tx.Id,
        tx.WalletId,
        tx.Amount,
        tx.TxType,
        tx.ReferenceId,
        tx.Description,
        tx.CreatedAt
    );
}
