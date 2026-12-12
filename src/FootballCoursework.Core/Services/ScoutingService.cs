using Dapper;
using FootballCoursework.Core.Database;
using FootballCoursework.Core.Models;

namespace FootballCoursework.Core.Services;

public class MatchStatInput
{
    public int PlayerId { get; set; }
    public int MinutesPlayed { get; set; }
    public int Goals { get; set; }
    public int Assists { get; set; }
    public decimal Rating { get; set; }
}

public class ClubMatchDto
{
    public int MatchId { get; set; }
    public string HomeClub { get; set; } = string.Empty;
    public string AwayClub { get; set; } = string.Empty;
    public int HomeGoals { get; set; }
    public int AwayGoals { get; set; }
    public DateTime MatchDate { get; set; }
}

public class PlayerSeasonAnalyticsDto
{
    public int PlayerId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public string CurrentClub { get; set; } = string.Empty;
    public int MatchesPlayed { get; set; }
    public int TotalGoalContributions { get; set; }
    public decimal AverageRating { get; set; }
    public string PerformanceTier { get; set; } = string.Empty;
}

public class ScoutingService
{
    private readonly DbConnectionFactory _dbFactory;

    public ScoutingService(DbConnectionFactory dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public async Task<Match> RecordMatchWithStatsAsync(
        int homeClubId,
        int awayClubId,
        int homeGoals,
        int awayGoals,
        DateTime matchDate,
        List<MatchStatInput> playerStats)
    {
        if (homeClubId == awayClubId)
            throw new ArgumentException("Home and away clubs must be different.");
        if (playerStats == null || playerStats.Count == 0)
            throw new ArgumentException("Match must include at least one player stat record.");

        using var conn = _dbFactory.CreateConnection();
        conn.Open();
        using var tx = conn.BeginTransaction();

        try
        {
            var match = await conn.QuerySingleAsync<Match>(@"
                INSERT INTO matches (home_club_id, away_club_id, home_goals, away_goals, match_date)
                VALUES (@homeClubId, @awayClubId, @homeGoals, @awayGoals, @matchDate)
                RETURNING match_id AS MatchId, home_club_id AS HomeClubId, away_club_id AS AwayClubId,
                          home_goals AS HomeGoals, away_goals AS AwayGoals, match_date AS MatchDate;",
                new { homeClubId, awayClubId, homeGoals, awayGoals, matchDate }, tx);

            foreach (var stat in playerStats)
            {
                if (stat.MinutesPlayed < 0 || stat.MinutesPlayed > 120)
                    throw new ArgumentException($"Invalid minutes played for player {stat.PlayerId}.");
                if (stat.Rating < 1.0m || stat.Rating > 10.0m)
                    throw new ArgumentException($"Invalid rating for player {stat.PlayerId}.");

                await conn.ExecuteAsync(@"
                    INSERT INTO player_match_stats (match_id, player_id, minutes_played, goals, assists, rating)
                    VALUES (@MatchId, @PlayerId, @MinutesPlayed, @Goals, @Assists, @Rating);",
                    new
                    {
                        match.MatchId,
                        stat.PlayerId,
                        stat.MinutesPlayed,
                        stat.Goals,
                        stat.Assists,
                        stat.Rating
                    }, tx);
            }

            tx.Commit();
            return match;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public async Task ApproveScoutingReportAsync(int reportId)
    {
        using var conn = _dbFactory.CreateConnection();
        conn.Open();
        using var tx = conn.BeginTransaction();

        try
        {
            var report = await conn.QuerySingleOrDefaultAsync<ScoutingReport>(
                "SELECT report_id AS ReportId, player_id AS PlayerId, potential_rating AS PotentialRating, status AS Status FROM scouting_reports WHERE report_id = @reportId",
                new { reportId }, tx);

            if (report == null)
                throw new InvalidOperationException("Scouting report not found.");
            if (report.Status == "approved")
                throw new InvalidOperationException("Scouting report is already approved.");

            await conn.ExecuteAsync(
                "UPDATE scouting_reports SET status = 'approved' WHERE report_id = @reportId",
                new { reportId }, tx);

            if (report.PotentialRating >= 90)
            {
                await conn.ExecuteAsync(
                    "UPDATE players SET market_value = ROUND(market_value * 1.15, 2) WHERE player_id = @PlayerId",
                    new { report.PlayerId }, tx);
            }

            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public async Task RetirePlayerAsync(int playerId)
    {
        using var conn = _dbFactory.CreateConnection();
        conn.Open();
        using var tx = conn.BeginTransaction();

        try
        {
            var updated = await conn.ExecuteAsync(@"
                UPDATE players 
                SET is_retired = TRUE, deleted_at = NOW() 
                WHERE player_id = @playerId AND is_retired = FALSE;",
                new { playerId }, tx);

            if (updated == 0)
                throw new InvalidOperationException("Active player not found or already retired.");

            await conn.ExecuteAsync(@"
                UPDATE contracts 
                SET is_active = FALSE, end_date = GREATEST(CURRENT_DATE, start_date + INTERVAL '1 day')
                WHERE player_id = @playerId AND is_active = TRUE;",
                new { playerId }, tx);

            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public async Task<IEnumerable<ScoutingReport>> SearchScoutingReportsAsync(string keyword, int limit = 10, int offset = 0)
    {
        using var conn = _dbFactory.CreateConnection();
        return await conn.QueryAsync<ScoutingReport>(@"
            SELECT report_id AS ReportId, player_id AS PlayerId, scout_name AS ScoutName,
                   potential_rating AS PotentialRating, notes AS Notes, status AS Status, created_at AS CreatedAt
            FROM scouting_reports
            WHERE scout_name ILIKE @pattern OR notes ILIKE @pattern
            ORDER BY potential_rating DESC
            LIMIT @limit OFFSET @offset;",
            new { pattern = $"%{keyword}%", limit, offset });
    }

    public async Task<IEnumerable<ClubMatchDto>> GetClubMatchesAsync(int clubId)
    {
        using var conn = _dbFactory.CreateConnection();
        return await conn.QueryAsync<ClubMatchDto>(@"
            SELECT m.match_id AS MatchId,
                   hc.name AS HomeClub,
                   ac.name AS AwayClub,
                   m.home_goals AS HomeGoals,
                   m.away_goals AS AwayGoals,
                   m.match_date AS MatchDate
            FROM matches m
            JOIN clubs hc ON m.home_club_id = hc.club_id
            JOIN clubs ac ON m.away_club_id = ac.club_id
            WHERE m.home_club_id = @clubId OR m.away_club_id = @clubId
            ORDER BY m.match_date DESC;",
            new { clubId });
    }

    public async Task<IEnumerable<PlayerSeasonAnalyticsDto>> GetSeasonPlayerAnalyticsAsync(int minMatches = 1)
    {
        using var conn = _dbFactory.CreateConnection();
        return await conn.QueryAsync<PlayerSeasonAnalyticsDto>(@"
            SELECT 
                p.player_id AS PlayerId,
                p.full_name AS FullName,
                p.position AS Position,
                COALESCE(cl.name, 'Free Agent') AS CurrentClub,
                COUNT(pms.stat_id) AS MatchesPlayed,
                SUM(pms.goals + pms.assists) AS TotalGoalContributions,
                ROUND(AVG(pms.rating), 2) AS AverageRating,
                CASE 
                    WHEN AVG(pms.rating) >= 8.5 THEN 'World Class'
                    WHEN AVG(pms.rating) >= 7.7 THEN 'Key Player'
                    ELSE 'Rotation'
                END AS PerformanceTier
            FROM players p
            JOIN player_match_stats pms ON p.player_id = pms.player_id
            LEFT JOIN contracts c ON p.player_id = c.player_id AND c.is_active = TRUE
            LEFT JOIN clubs cl ON c.club_id = cl.club_id
            WHERE p.is_retired = FALSE
            GROUP BY p.player_id, p.full_name, p.position, cl.name
            HAVING COUNT(pms.stat_id) >= @minMatches
            ORDER BY AverageRating DESC, TotalGoalContributions DESC;",
            new { minMatches });
    }
}