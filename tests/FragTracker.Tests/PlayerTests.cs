using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using FragTracker.Models;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace FragTracker.Tests;

public class PlayerTests
{
    [Theory]
    [InlineData("CS2", 0, true)]
    [InlineData("Dota 2", 9999, true)]
    [InlineData("Other", 10, false)]
    [InlineData("CS2", -1, false)]
    [InlineData("CS2", 10000, false)]
    public void ValidatesGameAndRating(string game, int rating, bool expected)
    {
        var model = new ProPlayer { Nickname = "Signal", Team = "North", Game = game, Rating = rating };
        Assert.Equal(expected, Validator.TryValidateObject(model, new ValidationContext(model), [], true));
    }

    [Fact]
    public void RejectsWhitespaceAndLongNames()
    {
        var model = new ProPlayer { Nickname = "  ", Team = new string('x', 81), Game = "CS2", Rating = 42 };
        var errors = new List<ValidationResult>();
        Assert.False(Validator.TryValidateObject(model, new ValidationContext(model), errors, true));
        Assert.Contains(errors, e => e.MemberNames.Contains(nameof(ProPlayer.Nickname)));
        Assert.Contains(errors, e => e.MemberNames.Contains(nameof(ProPlayer.Team)));
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData(" ", false)]
    [InlineData("temporary-test-only", true)]
    public void SecretIsReducedToBoolean(string? token, bool hasToken)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?> {
            ["Steam:WebHookToken"] = token, ["Tournament:Name"] = "Фінал", ["Server:Environment"] = "Тест"
        }).Build();
        var status = TournamentStatus.From(config);
        Assert.Equal("Фінал", status.Name);
        Assert.Equal("Тест", status.Environment);
        Assert.Equal(hasToken, status.HasSteamToken);
        Assert.DoesNotContain("temporary-test-only", JsonSerializer.Serialize(status));
    }
}
