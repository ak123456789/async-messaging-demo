using AsyncMessagingDemo.Contracts;
using AsyncMessagingDemo.Messaging;
using WorkOrderApi.Messaging;
using WorkOrderApi.Models;
using WorkOrderApi.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection("RabbitMq"));
builder.Services.AddSingleton<RabbitMqConnection>();
builder.Services.AddSingleton<MessagePublisher>();
builder.Services.AddSingleton<WorkOrderStore>();
builder.Services.AddHostedService<StatusConsumer>();
builder.Services.AddProblemDetails();
builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy => policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

app.UseCors();
app.UseStatusCodePages();

// Attach a correlation ID to every request/response so a work order can be
// traced across the API, the queue, and the Integration Service.
app.Use(async (context, next) =>
{
    var correlationId = context.Request.Headers["X-Correlation-ID"].FirstOrDefault();
    if (string.IsNullOrWhiteSpace(correlationId))
    {
        correlationId = Guid.NewGuid().ToString("N");
    }

    context.Items["CorrelationId"] = correlationId;
    context.Response.Headers["X-Correlation-ID"] = correlationId;
    await next();
});

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

var v1 = app.MapGroup("/api/v1");

// Accept a work order, publish it to the queue, and return immediately (202).
// The caller does NOT wait for ERP/billing to finish — that is the whole point.
v1.MapPost("/work-orders", (CreateWorkOrderRequest request, HttpContext context,
    MessagePublisher publisher, WorkOrderStore store, ILoggerFactory loggerFactory) =>
{
    var logger = loggerFactory.CreateLogger("WorkOrders");
    var correlationId = (string)context.Items["CorrelationId"]!;

    var errors = new Dictionary<string, string[]>();
    if (string.IsNullOrWhiteSpace(request.CustomerId))
    {
        errors["customerId"] = new[] { "Customer ID is required." };
    }

    if (string.IsNullOrWhiteSpace(request.ServiceType))
    {
        errors["serviceType"] = new[] { "Service type is required." };
    }

    if (errors.Count > 0)
    {
        return Results.ValidationProblem(errors);
    }

    var record = new WorkOrderRecord
    {
        WorkOrderId = "WO-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(),
        CustomerId = request.CustomerId!.Trim(),
        ServiceType = request.ServiceType!.Trim(),
        Description = request.Description?.Trim() ?? "",
        Priority = string.IsNullOrWhiteSpace(request.Priority) ? "Normal" : request.Priority!.Trim(),
        Status = "Queued",
        CorrelationId = correlationId,
        CreatedAtUtc = DateTimeOffset.UtcNow
    };
    store.Add(record);

    var message = new WorkOrderCreated
    {
        WorkOrderId = record.WorkOrderId,
        CustomerId = record.CustomerId,
        ServiceType = record.ServiceType,
        Description = record.Description,
        Priority = record.Priority,
        CreatedAtUtc = record.CreatedAtUtc,
        CorrelationId = correlationId
    };
    publisher.Publish(MessagingTopology.CreatedRoutingKey, message, correlationId);
    logger.LogInformation("Queued work order {Id} ({Type}).", record.WorkOrderId, record.ServiceType);

    return Results.Accepted($"/api/v1/work-orders/{record.WorkOrderId}", new
    {
        record.WorkOrderId,
        record.Status,
        record.CorrelationId,
        message = "Work order accepted and queued for processing."
    });
});

v1.MapGet("/work-orders", (WorkOrderStore store) => Results.Ok(store.All()));

v1.MapGet("/work-orders/{id}", (string id, WorkOrderStore store) =>
{
    var record = store.Get(id);
    return record is null ? Results.NotFound() : Results.Ok(record);
});

app.Run();
