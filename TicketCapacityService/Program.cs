using Microsoft.AspNetCore.Server.Kestrel.Core;
using TicketCapacityService.Services;

var builder = WebApplication.CreateBuilder(args);

// Configure HTTP/2 for gRPC
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(
        builder.Environment.IsDevelopment() ? 5250 : 8080,
        listenOptions =>
        {
            listenOptions.Protocols = HttpProtocols.Http2;
        });
});

// Register services
builder.Services.AddGrpc();
builder.Services.AddSingleton<CapacityManager>();

var app = builder.Build();

// Map gRPC service
app.MapGrpcService<TicketCapacityGrpcService>();

app.MapGet("/", () => "Ticket Capacity gRPC Service is running.");

app.Run();