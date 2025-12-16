using System;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using GasicLPGMvc.Services;

var builder = WebApplication.CreateBuilder(args);

// =========================
// SERVICES
// =========================

// MVC
builder.Services.AddControllersWithViews();

// DatabaseService (for MySQL) via DI
builder.Services.AddSingleton<DatabaseService>();

// SESSION
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(60);   // 1 hour
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// TODO: kung may Authentication ka, dito mo ilalagay:
// builder.Services.AddAuthentication(...);
// builder.Services.AddAuthorization();

var app = builder.Build();

// =========================
// MIDDLEWARE
// =========================

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// Session middleware (AFTER routing, BEFORE auth)
app.UseSession();

// Auth (kung meron ka)
// app.UseAuthentication();
app.UseAuthorization();

// =========================
// ROUTING
// =========================

// Default route – palitan kung gusto mo ibang start page
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Auth}/{action=Login}/{id?}");
// Halimbawa kung gusto mo Home/Index:
// pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
