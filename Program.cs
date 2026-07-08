using Microsoft.EntityFrameworkCore;
using PruebaASP.Models;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Registrar la base de datos SQL Server
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Filtro que corta la sesión si la cuenta del usuario deja de estar "Activa"
builder.Services.AddScoped<PruebaASP.Helpers.RequireActiveAccountFilter>();

// Configurar Autenticación por Cookies (Token de sesión activa)
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Login"; // Ruta a redirigir si no está logueado
        options.ExpireTimeSpan = TimeSpan.FromMinutes(20); // Duración de inactividad
        options.SlidingExpiration = true; // Renueva el tiempo si el usuario interactúa con el servidor
    });

var app = builder.Build();

// Inicializar y sembrar la base de datos automáticamente
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        PruebaASP.Helpers.DbSeeder.Initialize(context);
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Ocurrió un error al inicializar y sembrar la base de datos.");
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

// Habilitar Autenticación (¡debe ir antes de UseAuthorization!)
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Login}/{action=Index}/{id?}") // Hacemos que la pantalla inicial sea el Login
    .WithStaticAssets();

app.Run();
