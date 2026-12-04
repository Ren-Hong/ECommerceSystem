using System.Data.Common;
using Microsoft.Data.SqlClient;

namespace ECommerceSystem.Infrastructure.Persistence;

public sealed class DbConnectionFactory(string connectionString) : IDbConnectionFactory
{
    public DbConnection CreateEcsConnection()
        => new SqlConnection(connectionString);
}


