using Microsoft.EntityFrameworkCore;
using ScraperApi.Application;
using ScraperApi.Infrastructure;
using ScraperApi.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

const string SpaCorsPolicy = "SpaCors";

// Allowed SPA origins are configurable (appsettings: "Cors:AllowedOrigins"),
// defaulting to the Vite dev server so the app runs with zero configuration.
var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? ["http://localhost:5173"];

builder.Services.AddCors(options =>
{
    options.AddPolicy(SpaCorsPolicy, policy =>
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod());
});

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// EF Core in-memory history store (zero-config). Swap the provider here to
// persist across restarts, e.g. options.UseSqlServer(connectionString).
builder.Services.AddDbContext<HistoryDbContext>(options =>
    options.UseInMemoryDatabase("ScraperHistory"));

// Typed HttpClient for the scraper. The User-Agent is the only header the
// solicitors.com listing pages require; no cookies are needed.
builder.Services.AddHttpClient<IHtmlDownloader, HtmlDownloader>(client =>
{
    client.BaseAddress = new Uri("https://www.solicitors.com/");
    client.DefaultRequestHeaders.UserAgent.ParseAdd(
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 " +
        "(KHTML, like Gecko) Chrome/149.0.0.0 Safari/537.36");
    client.Timeout = TimeSpan.FromSeconds(30);
});

builder.Services.AddSingleton<ISolicitorParser, SolicitorParser>();
builder.Services.AddScoped<IConveyancingScraper, ConveyancingScraper>();
builder.Services.AddSingleton<IReportBuilder, ReportBuilder>();
builder.Services.AddScoped<ISearchHistoryStore, EfSearchHistoryStore>();
builder.Services.AddScoped<ISearchSolicitorsService, SearchSolicitorsService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseCors(SpaCorsPolicy);

app.UseAuthorization();

app.MapControllers();

app.Run();
