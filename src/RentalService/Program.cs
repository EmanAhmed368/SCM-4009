
using SoapCore;
using RentalService.Soap;
using System.ServiceModel;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using RentalCreditsService;
using RentalService.Authentication;
using RentalService.Data;
using RentalService.Services;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

builder.Services.AddSingleton<RentalStore>();
builder.Services.AddSingleton<RentalWebSocketManager>();
builder.Services.AddSoapCore();
builder.Services.AddSingleton<IRentalSoapService, RentalSoapService>();

// Load JWT settings.
var jwtSettings = builder.Configuration
    .GetSection("Jwt")
    .Get<JwtSettings>()
    ?? throw new InvalidOperationException("JWT settings are missing.");

if (string.IsNullOrWhiteSpace(jwtSettings.SecretKey))
{
    throw new InvalidOperationException("JWT SecretKey is missing.");
}

// Register JWT services.
builder.Services.AddSingleton(jwtSettings);
builder.Services.AddSingleton<JwtTokenService>();

// Configure JWT authentication.
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            ValidIssuer = jwtSettings.Issuer,
            ValidAudience = jwtSettings.Audience,

            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtSettings.SecretKey)),

            ClockSkew = TimeSpan.Zero
        };
    });

// Register the gRPC channel and client.
var grpcAddress = builder.Configuration["Grpc:Address"]
    ?? "http://localhost:5238";

builder.Services.AddSingleton(_ =>
    GrpcChannel.ForAddress(grpcAddress));

builder.Services.AddSingleton(sp =>
    new RentalCredits.RentalCreditsClient(
        sp.GetRequiredService<GrpcChannel>()));

var app = builder.Build();

// Enable WebSocket support.
app.UseWebSockets();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Map("/ws", async context =>
{
    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        return;
    }

    var token = context.Request.Query["access_token"].ToString();

    if (string.IsNullOrWhiteSpace(token))
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return;
    }

    var tokenHandler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();

    try
    {
        var principal = tokenHandler.ValidateToken(
            token,
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = jwtSettings.Issuer,
                ValidAudience = jwtSettings.Audience,
                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(jwtSettings.SecretKey)),
                ClockSkew = TimeSpan.Zero
            },
            out _
        );

        context.User = principal;
    }
    catch (Exception)
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return;
    }

    using var webSocket = await context.WebSockets.AcceptWebSocketAsync();

    var manager = context.RequestServices
        .GetRequiredService<RentalWebSocketManager>();

    await manager.HandleConnectionAsync(webSocket);
});

((IApplicationBuilder)app).UseSoapEndpoint<IRentalSoapService>(
    "/RentalService.svc",
    new SoapEncoderOptions(),
    SoapSerializer.XmlSerializer);

app.Run();
