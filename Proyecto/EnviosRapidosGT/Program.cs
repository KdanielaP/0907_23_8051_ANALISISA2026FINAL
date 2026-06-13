using Microsoft.EntityFrameworkCore;
using EnviosRapidosGT.Data;
using EnviosRapidosGT.Services;

var builder = WebApplication.CreateBuilder(args);

// ─── Servicios ─────────────────────────────────────────────────────────────────
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title       = "Envios Rapidos GT API",
        Version     = "v1",
        Description = "API REST para gestion de envios y paqueteria nacional"
    });
});

// SQLite
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")
        ?? "Data Source=envios.db"));

// Servicios de negocio
builder.Services.AddScoped<TarifaService>();
builder.Services.AddScoped<CodigoRastreoService>();
builder.Services.AddScoped<EstadoService>();

// CORS para frontend
builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));

var app = builder.Build();

// ─── Crear/migrar base de datos al iniciar ────────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

// ─── Middleware ────────────────────────────────────────────────────────────────
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Envios Rapidos GT v1");
    c.RoutePrefix = string.Empty;  // Swagger en la raiz "/"
});

app.UseCors();
app.MapControllers();

app.Run();

// Necesario para xUnit
public partial class Program { }
