using Shared.Contracts.Messaging;

namespace ControlService.IntegrationTests.Messaging;

internal sealed class TestMessageHandler : IMessageHandler
{
    private readonly Func<object, CancellationToken, Task> _handle;

    public TestMessageHandler(Func<object, CancellationToken, Task> handle)
    {
        _handle = handle;
    }

    public Task HandleAsync<TPayload>(
        MessageEnvelope<TPayload> envelope,
        CancellationToken cancellationToken)
        where TPayload : notnull
    {
        return _handle(envelope, cancellationToken);
    }
}
