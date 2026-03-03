using Backend.Application.DTOs.Command;
using Backend.Application.DTOs.Mqtt;
using Backend.Application.Services;

namespace Backend.Application.Mqtt.Handlers;

public class AckHandler : IAckHandler
{
    private readonly CommandService _commandService;

    public AckHandler(CommandService commandService)
    {
        _commandService = commandService;
    }

    public async Task HandleAsync(string chargerCode, AckMsg msg, CancellationToken ct)
    {
        var req = new AckCommandRequest(
            Success: msg.Success,
            ResponsePayload: msg.Response,
            ErrorMessage: msg.ErrorMessage
        );

        await _commandService.AckAsync(chargerCode, msg.CommandId, req, ct);
    }
}
