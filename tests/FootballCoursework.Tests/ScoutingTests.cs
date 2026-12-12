using Dapper;
using FootballCoursework.Core.Database;
using FootballCoursework.Core.Services;

namespace FootballCoursework.Tests;

public class ScoutingTests
{
    private readonly DbConnectionFactory _factory = new();
    private readonly ScoutingService _service;

    public ScoutingTests()
    {
        _service = new ScoutingService(_factory);
    }

    [Fact]
    public async Task RecordMatchWithStats_ValidData_InsertsMatchAndStats()
    {
        var match = await _service.RecordMatchWithStatsAsync(
            homeClubId: 1,
            awayClubId: 4,
            homeGoals: 4,
            awayGoals: 1,
            matchDate: DateTime.Today,
            playerStats: new List<MatchStatInput>
            {
                new() { PlayerId = 1, MinutesPlayed = 90, Goals = 2, Assists = 1, Rating = 9.4m },
                new() { PlayerId = 7, MinutesPlayed = 90, Goals = 1, Assists = 0, Rating = 7.4m }
            });

        Assert.True(match.MatchId > 0);

        using var conn = _factory.CreateConnection();
        await conn.ExecuteAsync("DELETE FROM matches WHERE match_id = @MatchId", new { match.MatchId });
    }

    [Fact]
    public async Task RecordMatchWithStats_InvalidRating_RollsBackMatch()
    {
        using var conn = _factory.CreateConnection();
        var matchesBefore = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM matches");

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.RecordMatchWithStatsAsync(
                1, 2, 1, 1, DateTime.Today,
                new List<MatchStatInput> { new() { PlayerId = 1, MinutesPlayed = 90, Goals = 0, Assists = 0, Rating = 15.0m } }));

        var matchesAfter = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM matches");
        Assert.Equal(matchesBefore, matchesAfter);
    }

    [Fact]
    public async Task ApproveScoutingReport_AlreadyApproved_ThrowsException()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _service.ApproveScoutingReportAsync(reportId: 1));
    }

    [Fact]
    public async Task RetirePlayer_SoftDeletesPlayerAndDeactivatesContract()
    {
        using var conn = _factory.CreateConnection();
        var testPlayerId = await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO players (full_name, birth_date, position, market_value)
            VALUES ('Test Veteran', '1988-05-10', 'DEF', 2000000) RETURNING player_id;");

        await _service.RetirePlayerAsync(testPlayerId);

        var isRetired = await conn.ExecuteScalarAsync<bool>(
            "SELECT is_retired FROM players WHERE player_id = @testPlayerId", new { testPlayerId });
        Assert.True(isRetired);

        await conn.ExecuteAsync("DELETE FROM players WHERE player_id = @testPlayerId", new { testPlayerId });
    }

    [Fact]
    public async Task GetSeasonPlayerAnalytics_ReturnsTieredPlayers()
    {
        var analytics = (await _service.GetSeasonPlayerAnalyticsAsync(minMatches: 1)).ToList();

        Assert.NotEmpty(analytics);
        Assert.Contains(analytics, a => a.PerformanceTier == "World Class");
    }
}