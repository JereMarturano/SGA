using Microsoft.EntityFrameworkCore;
using SGA.Data;
using SGA.Services;
using Serilog;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.HttpOverrides;



AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("logs/sga-.txt", rollingInterval: RollingInterval.Day));

// Add services to the container.
builder.Services.AddDbContext<AppDbContext>(options =>
{
    // PORTABLE MODE: Uses SQLite by default
    options.UseSqlite("Data Source=app.db");
});

builder.Services.AddScoped<DatabaseMigrationService>();

builder.Services.AddScoped<IClienteService, ClienteService>();
builder.Services.AddScoped<IGastoVehiculoService, GastoVehiculoService>();
builder.Services.AddScoped<IInventarioService, InventarioService>();
builder.Services.AddScoped<IVentaService, VentaService>();
builder.Services.AddScoped<IReporteService, ReporteService>();
builder.Services.AddScoped<INotificacionService, NotificacionService>();
builder.Services.AddScoped<IAlertaService, AlertaService>();
builder.Services.AddScoped<IEmpleadoService, EmpleadoService>();
builder.Services.AddScoped<IVehiculoService, VehiculoService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IViajeService, ViajeService>();
builder.Services.AddScoped<IRestorationService, RestorationService>();
builder.Services.AddScoped<IStockGeneralService, StockGeneralService>();

builder.Services.AddScoped<IGalponService, GalponService>();
builder.Services.AddScoped<ISiloService, SiloService>();
builder.Services.AddScoped<IFabricaService, FabricaService>();
builder.Services.AddScoped<ICierreCajaService, CierreCajaService>();
builder.Services.AddScoped<IPedidoService, PedidoService>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!))
        };
    });

builder.Services.AddHostedService<AsistenciaBackgroundService>();
builder.Services.AddControllers().AddJsonOptions(x =>
                x.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll",
        builder =>
        {
            builder.AllowAnyOrigin()
                   .AllowAnyMethod()
                   .AllowAnyHeader();
        });
});



var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseDeveloperExceptionPage(); 
}

app.UseCors("AllowAll");

// Serve Static Files (The Frontend)
app.UseDefaultFiles(); // Serves index.html
app.UseStaticFiles();  // Serves css/js/etc

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Fallback for SPA routing (Next.js routes)
app.MapFallbackToFile("index.html");

// Apply migrations at startup
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();
   
    var context = services.GetRequiredService<AppDbContext>();

    // APPLY SQLITE MIGRATIONS
    logger.LogInformation("Ensuring Database Created...");
    try 
    {
        // For SQLite, EnsureCreated is often enough if we don't need complex migrations history
        // Or we can use Migrate() if we want to keep using migrations.
        // Let's use EnsureCreated for simplicity in Portable mode
        context.Database.EnsureCreated();
        logger.LogInformation("Database Ready.");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "DATABASE ERROR: {Message}", ex.Message);
    }

    try
    {
        DbInitializer.Initialize(context);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "An error occurred while seeding the database.");
    }
}

app.Run();
