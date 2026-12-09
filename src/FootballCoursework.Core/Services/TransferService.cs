using Dapper;
using FootballCoursework.Core.Database;
using FootballCoursework.Core.Models;

namespace FootballCoursework.Core.Services;

public class ClubContractDto
{
    public int ContractId { get; set; }
    public string PlayerName { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public decimal WeeklyWage { get; set; }
    public DateTime EndDate { get; set; }
}

public class TopPositionPlayerDto
{
    public string Position { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public decimal MarketValue { get; set; }
    public int RankInPosition { get; set; }
    public decimal SharePercent { get; set; }
}

public class TransferService
{
    private readonly DbConnectionFactory _dbFactory;

    public TransferService(DbConnectionFactory dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public async Task<Transfer> ExecuteTransferAsync(
        int playerId,
        int toClubId,
        decimal fee,
        decimal newWeeklyWage,
        DateTime contractEndDate)
    {
        using var conn = _dbFactory.CreateConnection();
        conn.Open();
        using var tx = conn.BeginTransaction();

        try
        {
            var player = await conn.QuerySingleOrDefaultAsync<Player>(
                "SELECT player_id AS PlayerId, full_name AS FullName, is_retired AS IsRetired FROM players WHERE player_id = @playerId",
                new { playerId }, tx);

            if (player == null)
                throw new InvalidOperationException("Player not found.");
            if (player.IsRetired)
                throw new InvalidOperationException("Cannot transfer a retired player.");

            var toClub = await conn.QuerySingleOrDefaultAsync<Club>(
                "SELECT club_id AS ClubId, budget AS Budget, wage_cap AS WageCap FROM clubs WHERE club_id = @toClubId",
                new { toClubId }, tx);

            if (toClub == null)
                throw new InvalidOperationException("Destination club not found.");
            if (toClub.Budget < fee)
                throw new InvalidOperationException("Insufficient club budget to complete the transfer.");

            var currentPayroll = await conn.ExecuteScalarAsync<decimal>(
                "SELECT COALESCE(SUM(weekly_wage), 0) FROM contracts WHERE club_id = @toClubId AND is_active = TRUE",
                new { toClubId }, tx);

            if (currentPayroll + newWeeklyWage > toClub.WageCap)
                throw new InvalidOperationException("Transfer exceeds destination club wage cap.");

            var activeContract = await conn.QuerySingleOrDefaultAsync<Contract>(
                "SELECT contract_id AS ContractId, club_id AS ClubId FROM contracts WHERE player_id = @playerId AND is_active = TRUE",
                new { playerId }, tx);

            int? fromClubId = activeContract?.ClubId;
            if (fromClubId == toClubId)
                throw new InvalidOperationException("Player is already contracted to this club.");

            if (activeContract != null)
            {
                await conn.ExecuteAsync(
                    "UPDATE contracts SET is_active = FALSE, end_date = GREATEST(CURRENT_DATE, start_date + INTERVAL '1 day') WHERE contract_id = @ContractId",
                    new { activeContract.ContractId }, tx);
            }

            var transfer = await conn.QuerySingleAsync<Transfer>(@"
                INSERT INTO transfers (player_id, from_club_id, to_club_id, fee, transfer_date, status)
                VALUES (@playerId, @fromClubId, @toClubId, @fee, CURRENT_DATE, 'completed')
                RETURNING transfer_id AS TransferId, player_id AS PlayerId, from_club_id AS FromClubId,
                          to_club_id AS ToClubId, fee AS Fee, transfer_date AS TransferDate, status AS Status;",
                new { playerId, fromClubId, toClubId, fee }, tx);

            await conn.ExecuteAsync(@"
                INSERT INTO contracts (player_id, club_id, weekly_wage, start_date, end_date, is_active)
                VALUES (@playerId, @toClubId, @newWeeklyWage, CURRENT_DATE, @contractEndDate, TRUE);",
                new { playerId, toClubId, newWeeklyWage, contractEndDate }, tx);

            await conn.ExecuteAsync(
                "UPDATE clubs SET budget = budget - @fee, version = version + 1 WHERE club_id = @toClubId",
                new { fee, toClubId }, tx);

            if (fromClubId.HasValue)
            {
                await conn.ExecuteAsync(
                    "UPDATE clubs SET budget = budget + @fee, version = version + 1 WHERE club_id = @fromClubId",
                    new { fee, fromClubId }, tx);
            }

            tx.Commit();
            return transfer;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public async Task UpdateContractWageAsync(int contractId, decimal newWeeklyWage, int expectedClubVersion)
    {
        if (newWeeklyWage <= 0)
            throw new ArgumentException("Weekly wage must be greater than zero.");

        using var conn = _dbFactory.CreateConnection();
        conn.Open();
        using var tx = conn.BeginTransaction();

        try
        {
            var contract = await conn.QuerySingleOrDefaultAsync<Contract>(
                "SELECT contract_id AS ContractId, club_id AS ClubId, weekly_wage AS WeeklyWage, is_active AS IsActive FROM contracts WHERE contract_id = @contractId",
                new { contractId }, tx);

            if (contract == null || !contract.IsActive)
                throw new InvalidOperationException("Active contract not found.");

            var club = await conn.QuerySingleAsync<Club>(
                "SELECT club_id AS ClubId, wage_cap AS WageCap FROM clubs WHERE club_id = @ClubId",
                new { contract.ClubId }, tx);

            var currentPayroll = await conn.ExecuteScalarAsync<decimal>(
                "SELECT COALESCE(SUM(weekly_wage), 0) FROM contracts WHERE club_id = @ClubId AND is_active = TRUE",
                new { contract.ClubId }, tx);

            if (currentPayroll - contract.WeeklyWage + newWeeklyWage > club.WageCap)
                throw new InvalidOperationException("New weekly wage exceeds club wage cap.");

            var rowsAffected = await conn.ExecuteAsync(
                "UPDATE clubs SET version = version + 1 WHERE club_id = @ClubId AND version = @expectedClubVersion",
                new { contract.ClubId, expectedClubVersion }, tx);

            if (rowsAffected == 0)
                throw new InvalidOperationException("Concurrency conflict: club data was modified by another transaction.");

            await conn.ExecuteAsync(
                "UPDATE contracts SET weekly_wage = @newWeeklyWage WHERE contract_id = @contractId",
                new { newWeeklyWage, contractId }, tx);

            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    public async Task<bool> CancelPendingTransferAsync(int transferId)
    {
        using var conn = _dbFactory.CreateConnection();
        var status = await conn.QuerySingleOrDefaultAsync<string>(
            "SELECT status FROM transfers WHERE transfer_id = @transferId",
            new { transferId });

        if (status == null)
            return false;
        if (status != "pending")
            throw new InvalidOperationException("Only transfers with 'pending' status can be deleted.");

        var deleted = await conn.ExecuteAsync(
            "DELETE FROM transfers WHERE transfer_id = @transferId AND status = 'pending'",
            new { transferId });

        return deleted > 0;
    }

    public async Task<IEnumerable<Player>> GetPlayersByPositionAsync(string position, int limit = 10, int offset = 0)
    {
        using var conn = _dbFactory.CreateConnection();
        return await conn.QueryAsync<Player>(@"
            SELECT player_id AS PlayerId, full_name AS FullName, birth_date AS BirthDate,
                   position AS Position, market_value AS MarketValue, is_retired AS IsRetired
            FROM players
            WHERE position = @position AND is_retired = FALSE
            ORDER BY market_value DESC
            LIMIT @limit OFFSET @offset;",
            new { position, limit, offset });
    }

    public async Task<IEnumerable<ClubContractDto>> GetActiveClubContractsAsync(int clubId)
    {
        using var conn = _dbFactory.CreateConnection();
        return await conn.QueryAsync<ClubContractDto>(@"
            SELECT c.contract_id AS ContractId,
                   p.full_name AS PlayerName,
                   p.position AS Position,
                   c.weekly_wage AS WeeklyWage,
                   c.end_date AS EndDate
            FROM contracts c
            JOIN players p ON c.player_id = p.player_id
            WHERE c.club_id = @clubId AND c.is_active = TRUE
            ORDER BY c.weekly_wage DESC;",
            new { clubId });
    }

    public async Task<IEnumerable<TopPositionPlayerDto>> GetTop3ExpensivePlayersPerPositionAsync()
    {
        using var conn = _dbFactory.CreateConnection();
        return await conn.QueryAsync<TopPositionPlayerDto>(@"
            WITH ranked_players AS (
                SELECT 
                    position AS Position,
                    full_name AS FullName,
                    market_value AS MarketValue,
                    ROW_NUMBER() OVER (PARTITION BY position ORDER BY market_value DESC) AS RankInPosition,
                    ROUND(
                        market_value * 100.0 / NULLIF(SUM(market_value) OVER (PARTITION BY position), 0),
                        2
                    ) AS SharePercent
                FROM players
                WHERE is_retired = FALSE
            )
            SELECT Position, FullName, MarketValue, RankInPosition, SharePercent
            FROM ranked_players
            WHERE RankInPosition <= 3
            ORDER BY Position, RankInPosition;");
    }
}