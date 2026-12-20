
using BookingService.WebSockets;
using BookingService.Clients;
using BookingService.Services;
using BookingService.Soap;
using CoreWCF;
using CoreWCF.Configuration;
using CoreWCF.Channels;
using CoreWCF.Description;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// REST controllers
builder.Services.AddControllers();
builder.Services.AddSingleton<BookingStore>();

// OpenAPI
builder.Services.AddOpenApi();

// gRPC Client
builder.Services.AddSingleton<ICapacityGrpcClient>(serviceProvider =>
{
    var address = builder.Configuration["GrpcSettings:Address"]
                  ?? "http://localhost:5250";

    return new CapacityGrpcClient(address);
});
// SOAP services
builder.Services.AddSingleton<WebSocketConnectionManager>();
builder.Services.AddSingleton<WebSocketHandler>();
builder.Services.AddServiceModelServices();
builder.Services.AddServiceModelMetadata();
builder.Services.AddTransient<AvailabilitySoapService>();
builder.Services.AddSingleton<IServiceBehavior, UseRequestHeadersForMetadataAddressBehavior>();

// JWT Authentication
var issuer = builder.Configuration["Jwt:Issuer"]
    ?? throw new InvalidOperationException("JWT Issuer is missing.");

var audience = builder.Configuration["Jwt:Audience"]
    ?? throw new InvalidOperationException("JWT Audience is missing.");

var secretKey = builder.Configuration["Jwt:SecretKey"]
    ?? throw new InvalidOperationException("JWT SecretKey is missing.");

var signingKey = new SymmetricSecurityKey(
    Encoding.UTF8.GetBytes(secretKey));

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = issuer,

            ValidateAudience = true,
            ValidAudience = audience,

            ValidateIssuerSigningKey = true,
            IssuerSigningKey = signingKey,

            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

app.UseWebSockets();

app.Map("/ws", async context =>
{
    var handler = context.RequestServices
        .GetRequiredService<WebSocketHandler>();

    await handler.HandleAsync(context);
});

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// SOAP endpoint
app.UseServiceModel(serviceBuilder =>
{
    serviceBuilder
        .AddService<AvailabilitySoapService>()
        .AddServiceEndpoint<AvailabilitySoapService, IAvailabilitySoapService>(
            new BasicHttpBinding(),
            "/AvailabilityService.svc"
        );
});

// Enable WSDL
var metadataBehavior =
    app.Services.GetRequiredService<ServiceMetadataBehavior>();

metadataBehavior.HttpGetEnabled = true;

// REST middleware
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
