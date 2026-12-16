using ControlService.Api.HostedServices;
using ControlService.Application.Messaging;
using ControlService.Infrastructure;
using ControlService.Infrastructure.Messaging;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var connectionString = builder.Configuration
    .GetConnectionString("ControlService")
    ?? throw new InvalidOperationException(
        "ControlService connection string is missing.");

builder.Services.AddInfrastructure(connectionString);

builder.Services.AddOptions<RabbitMqOptions>()
    .BindConfiguration(RabbitMqOptions.SectionName)
    .Validate(options =>
        !string.IsNullOrWhiteSpace(options.HostName) &&
        !string.IsNullOrWhiteSpace(options.UserName) &&
        !string.IsNullOrWhiteSpace(options.Password) &&
        options.Port is > 0 and <= 65535,
        "Invalid RabbitMQ configuration.")
    .ValidateOnStart();

builder.Services.AddSingleton<RabbitMqConnection>();
builder.Services.AddSingleton<RabbitMqTopology>();
builder.Services.AddSingleton<ICommandPublisher, RabbitMqCommandPublisher>();

builder.Services.AddHostedService<RabbitMqConnectionStartup>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseAuthorization();

app.MapControllers();

app.Run();
