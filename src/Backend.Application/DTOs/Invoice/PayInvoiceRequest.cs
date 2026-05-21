namespace Backend.Application.DTOs.Invoice;

public record PayInvoiceRequest(
    Guid? UserVoucherId,
    string? VoucherCode
);
