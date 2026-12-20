using FragTracker.Data;
using FragTracker.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var connection = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connection))
    throw new InvalidOperationException("Укажіть ConnectionStrings__DefaultConnection.");

builder.Services.AddControllersWithViews(o => o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
builder.Services.AddSingleton(TournamentStatus.From(builder.Configuration));
builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connection));

var app = builder.Build();
await using (var scope = app.Services.CreateAsyncScope())
{
    var database = scope.ServiceProvider.GetRequiredService<AppDbContext>().Database;
    for (var attempt = 1; ; attempt++)
    {
        try { await database.MigrateAsync(); break; }
        catch (SqlException e) when (attempt < 12 && e.Number is -2 or 53 or 258 or 18456 or 4060)
        {
            app.Logger.LogWarning("SQL Server поки недоступний (спроба {Attempt}); повтор через 5 с", attempt);
            await Task.Delay(TimeSpan.FromSeconds(5));
        }
    }
}
app.UseExceptionHandler("/Home/Error");
app.UseStaticFiles();
app.UseRouting();
app.MapGet("/health/live", () => Results.Ok(new { status = "live" }));
app.MapGet("/health/ready", async (AppDbContext db, CancellationToken ct) =>
    await db.Database.CanConnectAsync(ct) ? Results.Ok(new { status = "ready" }) : Results.StatusCode(503));
app.MapControllerRoute(name: "default", pattern: "{controller=Players}/{action=Index}/{id?}");
await app.RunAsync();
