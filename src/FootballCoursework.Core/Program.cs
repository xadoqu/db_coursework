using FootballCoursework.Core.Database;
using FootballCoursework.Core.Services;

var factory = new DbConnectionFactory();
var transferService = new TransferService(factory);

Console.WriteLine("=== Top 3 Most Valuable Players by Position ===");
var topPlayers = await transferService.GetTop3ExpensivePlayersPerPositionAsync();
foreach (var p in topPlayers)
{
    Console.WriteLine($"[{p.Position}] #{p.RankInPosition} {p.FullName} - {p.MarketValue:N0} EUR ({p.SharePercent}% of position value)");
}