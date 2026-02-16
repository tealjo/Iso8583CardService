using ISO8583CardService.Application.Interfaces;
using ISO8583CardService.Application.Services;
using ISO8583CardService.Core.Interfaces;
using ISO8583CardService.Infrastructure.Networking;
using ISO8583CardService.Infrastructure.Parsing;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddScoped<I8583Parser, ISO8583Parser>();
builder.Services.AddSingleton<ISocketClient, SocketClient>();
builder.Services.AddSingleton<IMessageFactoryService, MessageFactoryService>();
builder.Services.AddScoped<IMessageMappingService, MessageMappingService>();
builder.Services.AddScoped<ICardActivationService, CardActivationService>();
builder.Services.AddHostedService<SocketListenerHostedService>();
builder.Services.AddSingleton<IInboundMessageHandler, CardActivationMessageHandler>();

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
