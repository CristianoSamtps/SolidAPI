using System.Reflection;
using Microsoft.OpenApi;
using SolidApi.Database;
using SolidApi.Helpers;
using SolidApi.Repositories;
using SolidApi.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "SOLID Middleware API (gerado do código)",
        Version = "v1",
        Description = "Documento gerado a partir dos controladores. O contrato completo está em Docs/openapi.yaml."
    });

    // Usa os comentários /// dos controladores e modelos (GenerateDocumentationFile no csproj)
    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, xmlFile));
});
builder.Services.AddSingleton<SolidDatabase>();

builder.Services.AddScoped<ApplicationRepository>();
builder.Services.AddScoped<ChannelRepository>();
builder.Services.AddScoped<ChannelService>();
builder.Services.AddScoped<SubscriptionRepository>();
builder.Services.AddScoped<SubscriptionService>();
builder.Services.AddScoped<DataRecordRepository>();
builder.Services.AddScoped<DiscoveryRepository>();
builder.Services.AddScoped<DataRecordService>();
builder.Services.AddScoped<DiscoveryService>();
builder.Services.AddScoped<ApplicationService>();

builder.Services.AddHttpClient<HttpNotificationService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(5);
});

builder.Services.AddScoped<MqttNotificationService>();
builder.Services.AddScoped<NotificationService>();

// Remove os data-records e subscriptions expirados (dt-expiration) em segundo plano
builder.Services.AddHostedService<ExpirationService>();

// Exceções dos serviços -> 400 / 404 / 409 
builder.Services.AddExceptionHandler<SolidExceptionHandler>();
builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseExceptionHandler();

// Cria as tabelas e o seed já no arranque, para um erro no SQL aparecer logo
app.Services.GetRequiredService<SolidDatabase>();

// Contrato da API escrito à mão (Docs/openapi.yaml), copiado para a saída pelo csproj.
// Quem mudar uma rota deve atualizar também este ficheiro.
app.MapGet("/docs/openapi.yaml", () =>
        Results.File(Path.Combine(AppContext.BaseDirectory, "Docs", "openapi.yaml"), "application/yaml"))
   .ExcludeFromDescription();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    // O primeiro é o que abre por defeito; o segundo serve para confirmar o que já está implementado
    options.SwaggerEndpoint("/docs/openapi.yaml", "SOLID API (contrato)");
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Gerado do código");
});

app.MapControllers();

app.Run();
