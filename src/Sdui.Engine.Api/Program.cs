using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.OpenApi.Models;
using Sdui.Engine.Core.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<IRolloutEvaluator, DeterministicRolloutEvaluator>();
builder.Services.AddSingleton<IScreenResolver, ScreenResolver>();
builder.Services.AddSingleton<IScreenCatalogStore, InMemoryScreenCatalogStore>();

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Server-Driven UI (SDUI) Engine API",
        Version = "v1",
        Description = "Platform-aware, SemVer-negotiated, A/B-controlled Server-Driven UI engine for native iOS (SwiftUI) and Android (Jetpack Compose) applications.",
        Contact = new OpenApiContact
        {
            Name = "Emre Salgır",
            Email = "emre.salgir@gmail.com",
            Url = new Uri("https://github.com/EmreSlgr")
        }
    });
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
    });
});

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "SDUI Engine API v1");
    c.RoutePrefix = "swagger";
});

app.UseCors("AllowAll");
app.MapControllers();

app.Run();
