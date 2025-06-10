using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.Cookies;
using Project_Display_MVC.Data;
using Project_Display_MVC.Services;  
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;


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

builder.Services.Configure<SmtpSettings>(builder.Configuration.GetSection("SmtpSettings"));

// Magic Link Service toevoegen aan DI
builder.Services.AddScoped<IMagicLinkService, MagicLinkService>();
builder.Services.AddScoped<VideoService>(); // DI voor de VideoService

// Cookie-authenticatie instellen
builder.Services.AddAuthentication("Bearer")
    .AddJwtBearer("Bearer", options =>
    {
        var jwtSettings = builder.Configuration.GetSection("Jwt").Get<Project_Display_MVC.Configuration.JwtSettings>();
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(jwtSettings.Secret)),
            ValidateIssuer = false,
            ValidateAudience = false,
            ClockSkew = TimeSpan.Zero
        };

        options.Events = new JwtBearerEvents
        {
            OnChallenge = context =>
            {
                context.Response.Redirect("/AccesDenied");
                return Task.CompletedTask;
            },

            OnForbidden = context =>
            {
                context.Response.Redirect("/AccesDenied");
                return Task.CompletedTask;
            },

            OnAuthenticationFailed = context =>
            {
                context.Response.Redirect("/AccesDenied");
                return Task.CompletedTask;
            }
        };
    });

// Kestrel is om de maximale grootte (eigenlijk verzoek) te verhogen naar 100 MB
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 1024 * 1024 * 100; 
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

app.UseMiddleware<JwtCookieMiddleware>();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}"
);

app.Run();