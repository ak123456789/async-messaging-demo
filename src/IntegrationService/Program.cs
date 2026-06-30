using AsyncMessagingDemo.Messaging;
using IntegrationService;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection("RabbitMq"));
builder.Services.AddSingleton<RabbitMqConnection>();
builder.Services.AddSingleton<MessagePublisher>();
builder.Services.AddSingleton<WorkOrderProcessor>();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
