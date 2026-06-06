using Backend.Application.DTOs.Wallets;
using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Repositories;

public class WalletRepository : IWalletRepository
{
    private readonly AppDbContext _db;

    public WalletRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<Wallet?> FindByUserIdAsync(Guid userId, CancellationToken ct)
    {
        return _db.Wallets.FirstOrDefaultAsync(w => w.UserId == userId, ct);
    }

    public async Task<Wallet> GetOrCreateByUserIdAsync(Guid userId, CancellationToken ct)
    {
        var wallet = await _db.Wallets.FirstOrDefaultAsync(w => w.UserId == userId, ct);
        if (wallet == null)
        {
            wallet = new Wallet { UserId = userId, Balance = 0 };
            _db.Wallets.Add(wallet);
            await _db.SaveChangesAsync(ct);
        }
        return wallet;
    }

    public async Task AddTransactionAsync(WalletTransaction transaction, CancellationToken ct)
    {
        await _db.WalletTransactions.AddAsync(transaction, ct);
    }

    public async Task<WalletTransaction?> FindInvoicePaymentTransactionAsync(Guid userId, Guid invoiceId, CancellationToken ct)
    {
        var referenceId = "INV-" + invoiceId.ToString("N");

        return await (
            from wallet in _db.Wallets
            join transaction in _db.WalletTransactions on wallet.Id equals transaction.WalletId
            where wallet.UserId == userId
                && transaction.TxType == WalletTxType.PAYMENT
                && transaction.ReferenceId == referenceId
            orderby transaction.CreatedAt descending
            select transaction
        ).FirstOrDefaultAsync(ct);
    }

    public async Task<(IReadOnlyList<WalletTransaction> items, long total)> GetTransactionsAsync(Guid walletId, int page, int pageSize, CancellationToken ct)
    {
        var query = _db.WalletTransactions.Where(t => t.WalletId == walletId);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(t => t.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public async Task<(IReadOnlyList<RichTransactionResponse> items, long total)> GetTransactionsRichAsync(Guid walletId, int page, int pageSize, CancellationToken ct)
    {
        // Bước 1: Lấy danh sách transactions phân trang
        var query = _db.WalletTransactions.Where(t => t.WalletId == walletId);
        var total = await query.CountAsync(ct);

        var transactions = await query
            .OrderByDescending(t => t.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        // Bước 2: Với các giao dịch PAYMENT, ReferenceId có format "INV-{guidN}" (32 hex không có gạch ngang)
        // Ví dụ: "INV-032ea6c6edf04fcca89d27d14f60085b" → Guid("032ea6c6-edf0-4fcc-a89d-27d14f60085b")
        static Guid? TryExtractInvoiceId(string? referenceId)
        {
            if (referenceId == null || !referenceId.StartsWith("INV-", StringComparison.OrdinalIgnoreCase))
                return null;
            var hexPart = referenceId[4..]; // bỏ "INV-"
            return Guid.TryParse(hexPart, out var g) ? g : null;
        }

        var invoiceIds = transactions
            .Where(t => t.TxType == WalletTxType.PAYMENT)
            .Select(t => TryExtractInvoiceId(t.ReferenceId))
            .Where(g => g.HasValue)
            .Select(g => g!.Value)
            .Distinct()
            .ToList();

        // Bước 3: Load Invoice + Session + Charger + Station trong 1 query
        Dictionary<Guid, (Invoice inv, ChargingSession? session, Charger? charger, Station? station)> invoiceMap = new();

        if (invoiceIds.Count > 0)
        {
            var invoiceData = await (
                from inv in _db.Invoices
                where invoiceIds.Contains(inv.Id)
                join session in _db.ChargingSessions on inv.SessionId equals session.Id into sj
                from session in sj.DefaultIfEmpty()
                join charger in _db.Chargers on session.ChargerId equals charger.Id into cj
                from charger in cj.DefaultIfEmpty()
                join station in _db.Stations on charger.StationId equals station.Id into stj
                from station in stj.DefaultIfEmpty()
                select new
                {
                    inv.Id,
                    Invoice = inv,
                    Session = session,
                    Charger = charger,
                    Station = station
                }
            ).ToListAsync(ct);

            foreach (var row in invoiceData)
            {
                invoiceMap[row.Id] = (row.Invoice, row.Session, row.Charger, row.Station);
            }
        }

        // Bước 4: Map sang RichTransactionResponse
        var result = transactions.Select(tx =>
        {
            Invoice? inv = null;
            ChargingSession? session = null;
            Charger? charger = null;
            Station? station = null;

            if (tx.TxType == WalletTxType.PAYMENT)
            {
                var invId = TryExtractInvoiceId(tx.ReferenceId);
                if (invId.HasValue && invoiceMap.TryGetValue(invId.Value, out var data))
                {
                    inv = data.inv;
                    session = data.session;
                    charger = data.charger;
                    station = data.station;
                }
            }

            return new RichTransactionResponse(
                tx.Id,
                tx.WalletId,
                tx.Amount,
                tx.TxType,
                tx.ReferenceId,
                tx.Description,
                tx.CreatedAt,
                session?.Id,
                inv?.Id,
                station?.Name,
                station?.Address,
                charger?.DisplayName ?? charger?.ChargerCode,
                session?.EnergyKwh,
                session?.StartAt,
                session?.EndAt,
                inv == null ? null : inv.Status switch
                {
                    InvoiceStatus.UNPAID => PaymentStatus.PENDING,
                    InvoiceStatus.PAID => PaymentStatus.SUCCESS,
                    InvoiceStatus.CANCELLED or InvoiceStatus.REFUNDED => PaymentStatus.FAILED,
                    _ => PaymentStatus.PENDING
                }
            );
        }).ToList();

        return (result, total);
    }

    public async Task<WalletTransactionDetailResponse?> GetTransactionDetailAsync(Guid walletId, Guid txId, CancellationToken ct)
    {
        var tx = await _db.WalletTransactions.FirstOrDefaultAsync(t => t.Id == txId && t.WalletId == walletId, ct);
        if (tx == null)
            return null;

        Invoice? inv = null;
        ChargingSession? session = null;
        Charger? charger = null;
        Station? station = null;

        if (tx.TxType == WalletTxType.PAYMENT)
        {
            static Guid? TryExtractInvoiceId(string? referenceId)
            {
                if (referenceId == null || !referenceId.StartsWith("INV-", StringComparison.OrdinalIgnoreCase))
                    return null;
                var hexPart = referenceId[4..];
                return Guid.TryParse(hexPart, out var g) ? g : null;
            }

            var invId = TryExtractInvoiceId(tx.ReferenceId);
            if (invId.HasValue)
            {
                var invoiceData = await (
                    from i in _db.Invoices
                    where i.Id == invId.Value
                    join s in _db.ChargingSessions on i.SessionId equals s.Id into sj
                    from s in sj.DefaultIfEmpty()
                    join c in _db.Chargers on s.ChargerId equals c.Id into cj
                    from c in cj.DefaultIfEmpty()
                    join st in _db.Stations on c.StationId equals st.Id into stj
                    from st in stj.DefaultIfEmpty()
                    select new
                    {
                        Invoice = i,
                        Session = s,
                        Charger = c,
                        Station = st
                    }
                ).FirstOrDefaultAsync(ct);

                if (invoiceData != null)
                {
                    inv = invoiceData.Invoice;
                    session = invoiceData.Session;
                    charger = invoiceData.Charger;
                    station = invoiceData.Station;
                }
            }
        }

        TransactionSessionDetails? sessionDetails = null;
        if (session != null)
        {
            sessionDetails = new TransactionSessionDetails(
                session.Id,
                station?.Name,
                station?.Address,
                charger?.DisplayName ?? charger?.ChargerCode,
                session.EnergyKwh,
                session.StartAt,
                session.EndAt
            );
        }

        PaymentStatus? paymentStatus = inv == null ? null : inv.Status switch
        {
            InvoiceStatus.UNPAID => PaymentStatus.PENDING,
            InvoiceStatus.PAID => PaymentStatus.SUCCESS,
            InvoiceStatus.CANCELLED or InvoiceStatus.REFUNDED => PaymentStatus.FAILED,
            _ => PaymentStatus.PENDING
        };

        return new WalletTransactionDetailResponse(
            tx.Id,
            tx.WalletId,
            tx.Amount,
            tx.TxType,
            tx.ReferenceId,
            tx.Description,
            tx.CreatedAt,
            paymentStatus,
            inv?.Id,
            sessionDetails
        );
    }

    public Task SaveChangesAsync(CancellationToken ct) => _db.SaveChangesAsync(ct);
}
