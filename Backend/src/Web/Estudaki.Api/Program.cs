using Estudaki.Api.Security;
using Estudaki.Infrastructure.Crosscutting;
using Estudaki.Modules.Identity.Infrastructure;
using Estudaki.Modules.Questions.Adapter.IndexNow;
using Estudaki.Modules.Questions.Application.Commands;
using Estudaki.Modules.Questions.WorkerService;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddIdentityModule(builder.Configuration);
builder.Services.AddScoped<IPublicationEventPublisher, PublicationEventPublisher>();
builder.Services.AddHttpClient<IndexNowAdapter>(client => client.Timeout = TimeSpan.FromSeconds(30));
builder.Services.AddHostedService<QuestionsPublicationWorker>();
builder.Services.AddControllers();
builder.Services.AddApiRateLimiting();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Must run first: resolves the visitor's IP sent by the Frontend/Backoffice servers.
app.UseClientIpForwarding();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Otimização de autenticação: remove cookies para endpoints públicos
// Deve estar ANTES de UseAuthentication para interceptar a requisição
app.UseOptimizedAuthentication();

// The API is only reached over plain HTTP, on the container's internal network
// (frontend calls it via loopback, and TLS termination happens at Traefik).
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllers();

app.Run();
