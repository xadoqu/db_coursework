using Dapper;
using FootballCoursework.Core.Database;
using FootballCoursework.Core.Services;

namespace FootballCoursework.Tests;

public class TransferTests
{
    private readonly DbConnectionFactory _factory = new();
    private readonly TransferService _service;

    public TransferTests()
    {
        _service = new TransferService(_factory);
    }

    [Fact]
    public async Task ExecuteTransfer_ValidData_UpdatesBudgetsAndContracts()
    {
        using var conn = _factory.CreateConnection();
        var initialDortmundBudget = await conn.ExecuteScalarAsync<decimal>("SELECT budget FROM clubs WHERE club_id = 2");
        var initialBarcaBudget = await conn.ExecuteScalarAsync<decimal>("SELECT budget FROM clubs WHERE club_id = 1");

        var transfer = await _service.ExecuteTransferAsync(
            playerId: 2,
            toClubId: 2,
            fee: 10000000m,
            newWeeklyWage: 150000m,
            contractEndDate: DateTime.Today.AddYears(3));

        Assert.Equal("completed", transfer.Status);
        var newDortmundBudget = await conn.ExecuteScalarAsync<decimal>("SELECT budget FROM clubs WHERE club_id = 2");
        var newBarcaBudget = await conn.ExecuteScalarAsync<decimal>("SELECT budget FROM clubs WHERE club_id = 1");

        Assert.Equal(initialDortmundBudget - 10000000m, newDortmundBudget);
        Assert.Equal(initialBarcaBudget + 10000000m, newBarcaBudget);

        await _service.ExecuteTransferAsync(2, 1, 10000000m, 210000m, DateTime.Today.AddYears(2));
    }

    [Fact]
    public async Task ExecuteTransfer_InsufficientBudget_RollsBackTransaction()
    {
        using var conn = _factory.CreateConnection();
        var transfersBefore = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM transfers");

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _service.ExecuteTransferAsync(1, 4, 200000000m, 50000m, DateTime.Today.AddYears(4)));

        var transfersAfter = await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM transfers");
        Assert.Equal(transfersBefore, transfersAfter);
    }

    [Fact]
    public async Task UpdateContractWage_StaleVersion_ThrowsConcurrencyError()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _service.UpdateContractWageAsync(contractId: 1, newWeeklyWage: 190000m, expectedClubVersion: 0));
    }

    [Fact]
    public async Task CancelPendingTransfer_RemovesRecordFromDatabase()
    {
        using var conn = _factory.CreateConnection();
        var pendingId = await conn.ExecuteScalarAsync<int>(@"
            INSERT INTO transfers (player_id, from_club_id, to_club_id, fee, status)
            VALUES (8, 4, 3, 5000000, 'pending') RETURNING transfer_id;");

        var result = await _service.CancelPendingTransferAsync(pendingId);
        Assert.True(result);

        var exists = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM transfers WHERE transfer_id = @pendingId", new { pendingId });
        Assert.Equal(0, exists);
    }

    [Fact]
    public async Task GetTop3ExpensivePlayersPerPosition_ReturnsRankedData()
    {
        var results = (await _service.GetTop3ExpensivePlayersPerPositionAsync()).ToList();

        Assert.NotEmpty(results);
        Assert.All(results, r => Assert.InRange(r.RankInPosition, 1, 3));
        Assert.Contains(results, r => r.FullName == "Lamine Yamal" && r.RankInPosition == 1);
    }
}