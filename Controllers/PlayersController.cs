using FragTracker.Data;
using FragTracker.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FragTracker.Controllers;

public sealed class PlayersController(AppDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? q, string? game, string? team, CancellationToken ct)
    {
        q = Clean(q, 50);
        game = game is "CS2" or "Dota 2" ? game : "";
        team = Clean(team, 80);
        var all = db.Players.AsNoTracking();
        var query = all;
        if (q.Length != 0) query = query.Where(p => p.Nickname.Contains(q));
        if (game.Length != 0) query = query.Where(p => p.Game == game);
        if (team.Length != 0) query = query.Where(p => p.Team == team);
        var total = await all.CountAsync(ct);
        var teams = await all.Select(p => p.Team).Distinct().OrderBy(s => s).ToListAsync(ct);
        var players = await query.OrderByDescending(p => p.Rating).ThenBy(p => p.Id).ToListAsync(ct);
        return View(new PlayersPage(players, teams, q, game, team, total));
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var p = await Find(id, ct);
        return p is null ? NotFound() : View(p);
    }

    [HttpGet]
    public IActionResult Create() => View(new ProPlayer());

    [HttpPost]
    public async Task<IActionResult> Create([Bind("Nickname,Team,Game,Rating")] ProPlayer player, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(player);
        Normalize(player);
        db.Players.Add(player);
        await db.SaveChangesAsync(ct);
        TempData["Notice"] = $"Гравця {player.Nickname} додано.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var p = await Find(id, ct);
        return p is null ? NotFound() : View(p);
    }

    [HttpPost]
    public async Task<IActionResult> Edit([FromRoute] int id, [Bind("Nickname,Team,Game,Rating")] ProPlayer input, CancellationToken ct)
    {
        input.Id = id;
        if (!ModelState.IsValid) return View(input);
        var row = await db.Players.FindAsync([id], ct);
        if (row is null) return NotFound();
        Normalize(input);
        row.Nickname = input.Nickname;
        row.Team = input.Team;
        row.Game = input.Game;
        row.Rating = input.Rating;
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return NotFound(); }
        TempData["Notice"] = "Зміни збережено.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var p = await Find(id, ct);
        return p is null ? NotFound() : View(p);
    }

    [HttpPost, ActionName(nameof(Delete))]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int id, CancellationToken ct)
    {
        var p = await db.Players.FindAsync([id], ct);
        if (p is null) return NotFound();
        db.Players.Remove(p);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return NotFound(); }
        TempData["Notice"] = "Гравця видалено.";
        return RedirectToAction(nameof(Index));
    }

    private Task<ProPlayer?> Find(int id, CancellationToken ct) => db.Players.AsNoTracking().SingleOrDefaultAsync(p => p.Id == id, ct);
    private static string Clean(string? value, int cap)
    {
        var text = (value ?? "").Trim();
        return text.Length <= cap ? text : text[..cap];
    }
    private static void Normalize(ProPlayer row)
    {
        row.Nickname = row.Nickname.Trim();
        row.Team = row.Team.Trim();
    }
}
