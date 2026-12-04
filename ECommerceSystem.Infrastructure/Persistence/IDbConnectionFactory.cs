using System.Data.Common;

namespace ECommerceSystem.Infrastructure.Persistence;

/// <summary>集中建立 ECS 資料庫連線。</summary>
public interface IDbConnectionFactory
{
    /// <summary>建立 ECS 資料庫連線。</summary>
    /// <returns>尚未開啟的資料庫連線。</returns>
    DbConnection CreateEcsConnection();
}



