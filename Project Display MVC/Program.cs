using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.Cookies;
using Project_Display_MVC.Data;
using Project_Display_MVC.Services;  

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Database context (als je een database gebruikt)
builder.Services.AddDbContext<DBContextDisplay>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"))
);

builder.Services.Configure<Project_Display_MVC.Configuration.JwtSettings>(
    builder.Configuration.GetSection("Jwt")
);

// ✅ Magic Link Service toevoegen aan DI
builder.Services.AddScoped<IMagicLinkService, MagicLinkService>();
builder.Services.AddScoped<VideoService>(); // DI voor de VideoService

// ✅ Cookie-authenticatie instellen
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Home/Index"; // optioneel, bepaalt waar je gebruiker naartoe gaat als ze niet ingelogd zijn
        options.Cookie.Name = "auth_token"; // naam van de cookie
        options.Cookie.HttpOnly = true; // maakt de cookie niet beschikbaar voor JavaScript
        options.Cookie.SameSite = SameSiteMode.Strict; // zorgt voor striktere beveiliging
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest; // alleen verzenden via https als dat het geval is
    });

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.MapControllers();
app.UseRouting();

app.UseAuthentication(); 
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}"
);

app.Run();