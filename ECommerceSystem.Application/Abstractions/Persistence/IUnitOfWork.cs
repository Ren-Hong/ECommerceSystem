using System.Data.Common;

namespace ECommerceSystem.Application.Abstractions.Persistence;

/// <summary>
/// 在單一資料庫交易中執行完整的應用程式操作。
/// 操作呼叫的資料存取介面共用同一個資料庫連線與交易。
/// </summary>
public interface IUnitOfWork
{
    /// <summary>取得目前工作單元共用的資料庫連線。</summary>
    DbConnection Connection { get; }

    /// <summary>取得目前交易，未啟用交易時回傳 null。</summary>
    DbTransaction? Transaction { get; }

    /// <summary>確保工作單元共用的資料庫連線已開啟。</summary>
    /// <param name="cancellationToken">用來通知此非同步操作取消的權杖。</param>
    /// <returns>已開啟的共用連線。</returns>
    Task<DbConnection> GetOpenConnectionAsync(CancellationToken cancellationToken);

    /// <summary>在資料庫交易中執行非同步操作。若已有交易，則加入該交易。</summary>
    /// <typeparam name="T">交易內操作的回傳型別。</typeparam>
    /// <param name="operation">在交易中執行的工作，會收到取消權杖。</param>
    /// <param name="cancellationToken">用來通知此非同步操作取消的權杖。</param>
    /// <returns>操作產生的結果。</returns>
    Task<T> ExecuteInTransactionAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken);

    /// <summary>在資料庫交易中執行非同步操作。若已有交易，則加入該交易。</summary>
    /// <param name="operation">在交易中執行的工作，會收到取消權杖。</param>
    /// <param name="cancellationToken">用來通知此非同步操作取消的權杖。</param>
    /// <returns>代表交易內操作的非同步工作。</returns>
    Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> operation,
        CancellationToken cancellationToken);
}

