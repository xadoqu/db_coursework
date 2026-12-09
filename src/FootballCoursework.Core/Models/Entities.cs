namespace FootballCoursework.Core.Models;

public class Club
{
    public int ClubId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public decimal Budget { get; set; }
    public decimal WageCap { get; set; }
    public int Version { get; set; }
}

public class Player
{
    public int PlayerId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public DateTime BirthDate { get; set; }
    public string Position { get; set; } = string.Empty;
    public decimal MarketValue { get; set; }
    public bool IsRetired { get; set; }
    public DateTime? DeletedAt { get; set; }
}

public class Contract
{
    public int ContractId { get; set; }
    public int PlayerId { get; set; }
    public int ClubId { get; set; }
    public decimal WeeklyWage { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public bool IsActive { get; set; }
}

public class Transfer
{
    public int TransferId { get; set; }
    public int PlayerId { get; set; }
    public int? FromClubId { get; set; }
    public int ToClubId { get; set; }
    public decimal Fee { get; set; }
    public DateTime TransferDate { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class Match
{
    public int MatchId { get; set; }
    public int HomeClubId { get; set; }
    public int AwayClubId { get; set; }
    public int HomeGoals { get; set; }
    public int AwayGoals { get; set; }
    public DateTime MatchDate { get; set; }
}

public class PlayerMatchStat
{
    public int StatId { get; set; }
    public int MatchId { get; set; }
    public int PlayerId { get; set; }
    public int MinutesPlayed { get; set; }
    public int Goals { get; set; }
    public int Assists { get; set; }
    public decimal Rating { get; set; }
}

public class ScoutingReport
{
    public int ReportId { get; set; }
    public int PlayerId { get; set; }
    public string ScoutName { get; set; } = string.Empty;
    public int PotentialRating { get; set; }
    public string? Notes { get; set; }
    public string Status { get; set; } = "draft";
    public DateTime CreatedAt { get; set; }
}