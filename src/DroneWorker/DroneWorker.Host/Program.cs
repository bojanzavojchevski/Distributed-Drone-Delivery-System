using DroneWorker.Host;
using DroneWorker.Host.HostedServices;
using DroneWorker.Infrastructure.Messaging;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddSingleton<MqttConnection>();
builder.Services.AddSingleton<MqttPublisher>();
builder.Services.AddHostedService<MqttConnectionStartup>();

builder.Services.AddHostedService<Worker>();

builder.Services.AddOptions<MqttOptions>()
    .BindConfiguration(MqttOptions.SectionName)
    .Validate(options =>
        !string.IsNullOrWhiteSpace(options.HostName) &&
        !string.IsNullOrWhiteSpace(options.UserName) &&
        !string.IsNullOrWhiteSpace(options.Password) &&
        options.DroneId != Guid.Empty &&
        !string.IsNullOrWhiteSpace(options.ClientId) &&
        options.Port is > 0 and <= 65535,
        "Invalid MQTT configuration.")
    .ValidateOnStart();



var host = builder.Build();
host.Run();
