using System.ComponentModel.DataAnnotations;

namespace FragTracker.Models;

public sealed class ProPlayer
{
    public int Id { get; set; }

    [Display(Name = "Нікнейм"), Required(ErrorMessage = "Укажіть нікнейм."), StringLength(50, ErrorMessage = "До 50 символів.")]
    public string Nickname { get; set; } = "";

    [Display(Name = "Команда"), Required(ErrorMessage = "Укажіть команду."), StringLength(80, ErrorMessage = "До 80 символів.")]
    public string Team { get; set; } = "";

    [Display(Name = "Гра"), Required(ErrorMessage = "Оберіть гру."), RegularExpression("^(CS2|Dota 2)$", ErrorMessage = "Оберіть CS2 або Dota 2.")]
    public string Game { get; set; } = "";

    [Display(Name = "Рейтинг"), Range(0, 9999, ErrorMessage = "Від 0 до 9999.")]
    public int Rating { get; set; }
}

public sealed record PlayersPage(IReadOnlyList<ProPlayer> Players, IReadOnlyList<string> Teams,
    string Q, string Game, string Team, int Total);

public sealed record TournamentStatus(string Name, string Environment, bool HasSteamToken)
{
    public static TournamentStatus From(IConfiguration config) => new(
        config["Tournament:Name"] is { Length: > 0 } name ? name : "FragTracker Invitational",
        config["Server:Environment"] is { Length: > 0 } environment ? environment : "Локальне навчання",
        !string.IsNullOrWhiteSpace(config["Steam:WebHookToken"]));
}
