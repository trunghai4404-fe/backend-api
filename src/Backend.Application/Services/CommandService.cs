using Backend.Application.DTOs.Command;
using Backend.Application.Interfaces;
using Backend.Domain.Entities;
using Backend.Domain.Enums;
using System.Text.Json;

namespace Backend.Application.Services;

public class CommandService
{
    private readonly IUnitOfWork _uow;
    private readonly IChargingSessionRepository _sessions;
    private readonly IChargerCommandRepository _commands;
    private readonly IChargerRepository _chargers;
    private readonly IInvoiceRepository _invoices;

    private readonly IMqttPublisher _mqttPublisher;
    public CommandService(
            IUnitOfWork uow,
            IChargingSessionRepository sessions,
            IChargerCommandRepository commands,
            IChargerRepository chargers,
            IInvoiceRepository invoices,
            IMqttPublisher mqttPublisher)
    {
        _uow = uow;
        _sessions = sessions;
        _commands = commands;
        _chargers = chargers;
        _invoices = invoices;
        _mqttPublisher = mqttPublisher;
    }

    public async Task<CommandResponse> QueueAsync(Guid sessionId, CommandType type, CancellationToken ct)
    {
        var session = await _sessions.FindByIdAsync(sessionId, ct)
            ?? throw new InvalidOperationException("Session không tồn tại.");

        var charger = await _chargers.FindByIdAsync(session.ChargerId, ct)
            ?? throw new InvalidOperationException("Charger không tồn tại.");

        if (type == CommandType.START && session.State != SessionState.CREATED && session.State != SessionState.PAUSED)
            throw new InvalidOperationException("Không thể START ở trạng thái hiện tại.");

        if (type == CommandType.PAUSE && session.State != SessionState.RUNNING)
            throw new InvalidOperationException("Chỉ PAUSE khi đang RUNNING.");

        if (type == CommandType.RESUME && session.State != SessionState.PAUSED)
            throw new InvalidOperationException("Chỉ RESUME khi đang PAUSED.");

        if (type == CommandType.STOP && session.State != SessionState.RUNNING && session.State != SessionState.PAUSED)
            throw new InvalidOperationException("Chỉ STOP khi RUNNING/PAUSED.");

        var cmd = new ChargerCommand
        {
            Id = Guid.NewGuid(),
            ChargerId = session.ChargerId,
            SessionId = session.Id,
            Type = type,
            Status = CommandStatus.QUEUED,
            RequestedAt = DateTime.UtcNow
        };

        await _commands.AddAsync(cmd, ct);
        await _commands.SaveChangesAsync(ct);

        // Publish command to MQTT
        var topic = $"chargers/{charger.ChargerCode}/commands";
        var payload = JsonSerializer.Serialize(new
        {
            commandId = cmd.Id,
            type = cmd.Type.ToString(),
            sessionId = session.Id,
            targetAmount = type == CommandType.START ? session.TargetAmount : null
        }, new JsonSerializerOptions { DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull });
        await _mqttPublisher.PublishAsync(topic, payload, ct);
        // ==========================================

        return new CommandResponse(cmd.Id, cmd.ChargerId, cmd.SessionId, cmd.Type, cmd.Status, cmd.RequestedAt, null, null, null);
    }

    public async Task AckAsync(string chargerCode, Guid commandId, AckCommandRequest req, CancellationToken ct)
    {
        // 1. Tìm kiếm dữ liệu
        var charger = await _chargers.FindByCodeAsync(chargerCode, ct)
            ?? throw new InvalidOperationException("ChargerCode không tồn tại.");

        var cmd = await _commands.FindByIdAsync(commandId, ct)
            ?? throw new InvalidOperationException("Command không tồn tại.");

        // Kiểm tra tính hợp lệ
        if (cmd.ChargerId != charger.Id)
            throw new InvalidOperationException("Command không thuộc charger này.");

        if (cmd.Status == CommandStatus.ACKED || cmd.Status == CommandStatus.FAILED)
            return;

        var session = await _sessions.FindByIdAsync(cmd.SessionId, ct)
            ?? throw new InvalidOperationException("Session không tồn tại.");

        // 2. Bắt đầu xử lý logic
        try
        {
            if (!req.Success)
            {
                cmd.Status = CommandStatus.FAILED;
                cmd.FailedAt = DateTime.UtcNow;
                cmd.ErrorMessage = req.ErrorMessage;
                cmd.ResponsePayload = req.ResponsePayload;

                session.State = SessionState.FAILED;
            }
            else
            {
                cmd.Status = CommandStatus.ACKED;
                cmd.AckedAt = DateTime.UtcNow;
                cmd.ResponsePayload = req.ResponsePayload;

                switch (cmd.Type)
                {
                    case CommandType.START:
                        session.State = SessionState.RUNNING;
                        session.StartAt ??= DateTime.UtcNow;
                        charger.Status = ChargerStatus.OCCUPIED;
                        break;

                    case CommandType.PAUSE:
                        session.State = SessionState.PAUSED;
                        break;

                    case CommandType.RESUME:
                        session.State = SessionState.RUNNING;
                        break;

                    case CommandType.STOP:
                        session.State = SessionState.STOPPED;
                        session.EndAt ??= DateTime.UtcNow;
                        charger.Status = ChargerStatus.AVAILABLE;

                        // Invoice logic
                        var existing = await _invoices.FindBySessionIdAsync(session.Id, ct);
                        if (existing == null)
                        {
                            await _invoices.AddAsync(new Invoice
                            {
                                Id = Guid.NewGuid(),
                                SessionId = session.Id,
                                UserId = session.UserId,
                                Amount = session.Cost,
                                Currency = session.Currency,
                                Status = InvoiceStatus.UNPAID
                            }, ct);
                            session.State = SessionState.BILLED;
                        }
                        break;
                }
            }

            session.UpdatedAt = DateTime.UtcNow;
            charger.UpdatedAt = DateTime.UtcNow;

            // 3. Lưu tất cả thay đổi
            await _uow.SaveChangesAsync(ct);
        }
        catch (Exception)
        {
            // Log error ở đây nếu cần
            throw;
        }
    }
}
