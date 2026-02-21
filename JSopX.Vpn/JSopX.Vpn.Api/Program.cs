using JSopX.Vpn.Api.Data;
using JSopX.Vpn.Api.Services;
using JSopX.Vpn.Shared.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ─── Database ───
builder.Services.AddDbContext<VpnDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("VpnDb")
        ?? "Data Source=jsopx-vpn.db"));

// ─── Services ───
builder.Services.AddScoped<ServerManagementService>();


builder.Services.AddScoped<VpnService>();


// ─── API ───
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title = "JSopX.Vpn API",
        Version = "v1",
        Description = "VPN server management, peer registration, and connection orchestration."
    });
});

// ─── CORS (for Blazor WASM client) ───
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// ─── Database initialization ───
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<VpnDbContext>();
    await db.Database.EnsureCreatedAsync();

    var serverService = scope.ServiceProvider.GetRequiredService<ServerManagementService>();
    await serverService.EnsureServerKeysAsync();
}

// ─── Pipeline ───
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();
app.MapControllers();

app.Run();
