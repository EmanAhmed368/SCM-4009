using RentalCreditsService.Data;
using RentalCreditsService.Services;
using Microsoft.AspNetCore.Server.Kestrel.Core;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddGrpc();
builder.Services.AddSingleton<CreditStore>();

var grpcPort = builder.Configuration.GetValue<int?>("Grpc:Port") ?? 5238;

builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(grpcPort, listenOptions =>
    {
        listenOptions.Protocols = HttpProtocols.Http2;
    });
});

var app = builder.Build();

app.MapGrpcService<RentalCreditsGrpcService>();

app.MapGet("/", () =>
    "Rental Credits Service is running. Use a gRPC client to communicate with this service.");

app.Run();
