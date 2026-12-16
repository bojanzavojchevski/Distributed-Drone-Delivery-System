using System.Buffers;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MQTTnet;
using MQTTnet.Formatter;
using MQTTnet.Protocol;
using Shared.Contracts.Messaging;

namespace DroneWorker.Infrastructure.Messaging;

public sealed class MqttConnection : IAsyncDisposable
{
    private readonly MqttClientOptions _options;
    private readonly ILogger<MqttConnection> _logger;
    private readonly IMqttClient _client;
    private readonly SemaphoreSlim _clientLock = new(1, 1);
    private readonly string _commandTopic;
    private readonly IMessageHandler? _handler;

    private CancellationTokenSource? _lifetime;
    private Task _reconnectTask = Task.CompletedTask;
    private volatile bool _handlerFailed;
    private bool _disposed;

    internal Guid DroneId { get; }

    public MqttConnection(
        IOptions<MqttOptions> options,
        ILogger<MqttConnection> logger,
        IMessageHandler? handler = null)
    {
        var settings = options.Value;

        DroneId = settings.DroneId;
        _commandTopic = MessagingTopology.GetCommandTopic(DroneId);
        _logger = logger;
        _handler = handler;
        _client = new MqttClientFactory().CreateMqttClient();
        _client.ApplicationMessageReceivedAsync += ReceiveAsync;

        var clientId = $"{settings.ClientId}-{DroneId:N}";

        // A host without a handler must never resume a command subscription.
        _options = new MqttClientOptionsBuilder()
            .WithTcpServer(settings.HostName, settings.Port)
            .WithCredentials(settings.UserName, settings.Password)
            .WithClientId(handler is null ? $"{clientId}-standby" : clientId)
            .WithProtocolVersion(MqttProtocolVersion.V500)
            .WithCleanSession(false)
            .WithSessionExpiryInterval(3600)
            .Build();
    }

    public async Task ConnectAsync(CancellationToken cancellationToken = default)
    {
        await _clientLock.WaitAsync(cancellationToken);

        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (_handlerFailed && _lifetime is not null)
            {
                throw new InvalidOperationException(
                    "Disconnect the failed MQTT session before restarting it.");
            }

            if (_lifetime is not null)
            {
                return;
            }

            _lifetime = new CancellationTokenSource();
            _handlerFailed = false;

            try
            {
                await OpenAsync(cancellationToken);
                _reconnectTask = MaintainConnectionAsync(_lifetime.Token);
            }
            catch
            {
                await StopAsync();
                throw;
            }
        }
        finally
        {
            _clientLock.Release();
        }
    }

    private async Task OpenAsync(CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(15));

        var result = await _client.ConnectAsync(_options, timeout.Token);

        if (result.ResultCode != MqttClientConnectResultCode.Success)
        {
            throw new InvalidOperationException(
                $"MQTT connection failed: {result.ResultCode}");
        }

        if (_handler is not null)
        {
            var subscription = new MqttClientSubscribeOptionsBuilder()
                .WithTopicFilter(filter => filter
                    .WithTopic(_commandTopic)
                    .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce))
                .Build();

            var response = await _client.SubscribeAsync(subscription, timeout.Token);
            var code = response.Items.Single().ResultCode;

            if (code != MqttClientSubscribeResultCode.GrantedQoS1)
            {
                throw new InvalidOperationException($"MQTT subscription failed: {code}");
            }
        }

        _logger.LogInformation(
            "Connected to MQTT broker as {ClientId}", _options.ClientId);
    }

    private async Task MaintainConnectionAsync(CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));

        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                if (_client.IsConnected && !_handlerFailed)
                {
                    continue;
                }

                await _clientLock.WaitAsync(cancellationToken);

                try
                {
                    if (_handlerFailed)
                    {
                        await CloseAsync();
                        return;
                    }

                    await OpenAsync(cancellationToken);
                }
                catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
                {
                    _logger.LogWarning("MQTT reconnect failed: {Error}", exception.GetType().Name);
                    await CloseAsync();
                }
                finally
                {
                    _clientLock.Release();
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
    }

    private async Task ReceiveAsync(MqttApplicationMessageReceivedEventArgs args)
    {
        args.AutoAcknowledge = false;

        if (_handlerFailed || _handler is null || _lifetime is not { } lifetime)
        {
            return;
        }

        var cancellationToken = lifetime.Token;
        var message = args.ApplicationMessage;

        try
        {
            if (message.Topic != _commandTopic || message.Retain ||
                message.QualityOfServiceLevel != MqttQualityOfServiceLevel.AtLeastOnce ||
                !await MessageRouter.RouteCommandAsync(
                    message.Topic, message.Payload.ToArray(), _handler, cancellationToken))
            {
                _logger.LogWarning("Ignoring unexpected MQTT command for {DroneId}", DroneId);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return;
        }
        catch (Exception exception)
        {
            _handlerFailed = true;
            _logger.LogError("MQTT command processing stopped without acknowledgement: {Error}",
                exception.GetType().Name);
            return;
        }

        // PUBACK records transport handling only, not durable mission acceptance.
        try
        {
            await args.AcknowledgeAsync(cancellationToken);
        }
        catch (Exception) when (!_client.IsConnected || cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(
                "MQTT disconnected before command acknowledgement for {DroneId}",
                DroneId);
        }
        catch (Exception exception)
        {
            _handlerFailed = true;

            _logger.LogError(
                "MQTT command acknowledgement failed for {DroneId}: {Error}",
                DroneId,
                exception.GetType().Name);
        }
    }

    internal async Task PublishAsync(
        MqttApplicationMessage message,
        CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(15));

        await _clientLock.WaitAsync(timeout.Token);

        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (!_client.IsConnected || _lifetime is null || _handlerFailed)
            {
                throw new InvalidOperationException("MQTT connection is unavailable.");
            }

            var result = await _client.PublishAsync(message, timeout.Token);

            if (result.ReasonCode != MqttClientPublishReasonCode.Success)
            {
                throw new InvalidOperationException($"MQTT publish failed: {result.ReasonCode}");
            }
        }
        finally
        {
            _clientLock.Release();
        }
    }

    public async Task DisconnectAsync(CancellationToken cancellationToken = default)
    {
        await _clientLock.WaitAsync(cancellationToken);

        try
        {
            await StopAsync();
        }
        finally
        {
            _clientLock.Release();
        }
    }

    private async Task StopAsync()
    {
        if (_lifetime is null)
        {
            return;
        }

        _lifetime.Cancel();

        try
        {
            await _reconnectTask;
        }
        finally
        {
            try
            {
                await CloseAsync();
            }
            finally
            {
                _lifetime.Dispose();
                _lifetime = null;
            }
        }
    }

    private async Task CloseAsync()
    {
        if (_client.IsConnected)
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await _client.DisconnectAsync(
                new MqttClientDisconnectOptionsBuilder().Build(), timeout.Token);
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _clientLock.WaitAsync();

        try
        {
            if (!_disposed)
            {
                _disposed = true;
                try
                {
                    await StopAsync();
                }
                finally
                {
                    _client.Dispose();
                }
            }
        }
        finally
        {
            _clientLock.Release();
        }
    }
}