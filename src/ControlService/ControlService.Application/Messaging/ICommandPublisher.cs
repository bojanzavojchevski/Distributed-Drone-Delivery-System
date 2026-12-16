using Shared.Contracts.Messaging;

namespace ControlService.Application.Messaging;

public interface ICommandPublisher
{
    Task PublishAsync<TPayload>(
        MessageEnvelope<TPayload> envelope,
        CancellationToken cancellationToken = default)
        where TPayload : notnull;
}
