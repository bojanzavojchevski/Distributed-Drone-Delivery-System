using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MQTTnet;
using MQTTnet.Formatter;

namespace DroneWorker.Infrastructure.Messaging;

public sealed class MqttConnection : IDisposable
{
    private readonly MqttClientOptions _options;
    private readonly ILogger<MqttConnection> _logger;

    public IMqttClient Client { get; }

    public MqttConnection(
        IOptions<MqttOptions> options,
        ILogger<MqttConnection> logger)
    {
        var settings = options.Value;

        _logger = logger;
        Client = new MqttClientFactory().CreateMqttClient();

        _options = new MqttClientOptionsBuilder()
            .WithTcpServer(settings.HostName, settings.Port)
            .WithCredentials(settings.UserName, settings.Password)
            .WithClientId(settings.ClientId)
            .WithProtocolVersion(MqttProtocolVersion.V500)
            .WithCleanSession(false)
            .WithSessionExpiryInterval(3600)
            .Build();
    }

    public async Task ConnectAsync(
        CancellationToken cancellationToken = default)
    {
        if (Client.IsConnected)
        {
            return;
        }

        var result = await Client.ConnectAsync(
            _options, cancellationToken);

        if (result.ResultCode != MqttClientConnectResultCode.Success)
        {
            throw new InvalidOperationException(
                $"MQTT connection failed: {result.ResultCode}");
        }

        _logger.LogInformation(
            "Connected to MQTT broker as {ClientId}",
            _options.ClientId);
    }

    public async Task DisconnectAsync(
        CancellationToken cancellationToken = default)
    {
        if (Client.IsConnected)
        {
            await Client.DisconnectAsync(
                new MqttClientDisconnectOptionsBuilder().Build(),
                cancellationToken);
        }
    }

    public void Dispose()
    {
        Client.Dispose();
    }
}