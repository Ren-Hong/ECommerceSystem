using ECommerceSystem.Application.Dtos;
using Dapper;
using ECommerceSystem.Application.Abstractions.Persistence;
using ECommerceSystem.Application.Abstractions.Repositories;
using ECommerceSystem.Domain.Accounts;
using Microsoft.Data.SqlClient;

namespace ECommerceSystem.Infrastructure.Repositories;

public sealed class AccountRepository(IUnitOfWork unitOfWork) : IAccountRepository
{
    public async Task<Account?> FindByUsernameAsync(string username, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT a.UIDACCTID AS AccountId, a.NVCHUSERNAME AS Username,
                   a.VCHPASSWORDHASH AS PasswordHash, a.NVCHLEVEL AS [Level]
            FROM dbo.ECSACCTBL AS a
            WHERE a.NVCHUSERNAME = @Username;
            """;
        var command = new CommandDefinition(sql, new { Username = username }, transaction: unitOfWork.Transaction, cancellationToken: cancellationToken);
        return await unitOfWork.Connection.QuerySingleOrDefaultAsync<Account>(command);
    }

    public async Task<AccountPresentation?> FindPresentationAsync(Guid accountId, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT NVCHLEVEL AS [Level], NULLIF(TRIM(NVCHDISPLAYNAME), N'') AS DisplayName
            FROM dbo.ECSACCTBL
            WHERE UIDACCTID = @AccountId;
            """;
        var command = new CommandDefinition(sql, new { AccountId = accountId }, transaction: unitOfWork.Transaction, cancellationToken: cancellationToken);
        return await unitOfWork.Connection.QuerySingleOrDefaultAsync<AccountPresentation>(command);
    }

    public async Task<bool> RecordSuccessfulLoginAsync(Account account, CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE dbo.ECSACCTBL
            SET DTMLASTLOGINAT = SYSUTCDATETIME()
            WHERE UIDACCTID = @AccountId
              AND VCHPASSWORDHASH = @PasswordHash;
            """;
        var parameters = new
        {
            account.AccountId,
            PasswordHash = new DbString { Value = account.PasswordHash, IsAnsi = true, Length = 255 }
        };
        var command = new CommandDefinition(sql, parameters, transaction: unitOfWork.Transaction, cancellationToken: cancellationToken);
        return await unitOfWork.Connection.ExecuteAsync(command) == 1;
    }

    public async Task<bool> TryCreateAsync(
        string username, string displayName, string passwordHash, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO dbo.ECSACCTBL (NVCHUSERNAME, NVCHDISPLAYNAME, VCHPASSWORDHASH)
            VALUES (@Username, @DisplayName, @PasswordHash);
            """;
        var command = new CommandDefinition(sql, new { username, displayName, passwordHash },
            transaction: unitOfWork.Transaction, cancellationToken: cancellationToken);
        try
        {
            return await unitOfWork.Connection.ExecuteAsync(command) == 1;
        }
        catch (SqlException exception) when (exception.Number is 2601 or 2627)
        {
            return false;
        }
    }
}
