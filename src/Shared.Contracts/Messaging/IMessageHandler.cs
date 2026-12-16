namespace Shared.Contracts.Messaging;

public interface IMessageHandler
{
    Task HandleAsync<TPayload>(
        MessageEnvelope<TPayload> envelope,
        CancellationToken cancellationToken)
        where TPayload : notnull;
}
