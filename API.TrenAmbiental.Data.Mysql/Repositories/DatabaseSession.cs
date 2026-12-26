using System;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Extensions.Configuration;
using MySqlConnector;

namespace API.TrenAmbiental.Data.Mysql.Repositories;

public sealed class DatabaseSession(IConfiguration configuration) : IAsyncDisposable
{
    internal MySqlConnection Connection { get; } = new(configuration.GetConnectionString("BaseTremAmbiental"));
    internal MySqlTransaction Transaction { get; private set; }
    public bool Failed { get; set; }

    public async Task BeginAsync(bool write)
    {
        await Connection.OpenAsync();
        Transaction = await Connection.BeginTransactionAsync();
        // Serialize demo mutations across API instances before taking the first consistent snapshot.
        if (write)
            await Connection.QuerySingleAsync<int>("SELECT Valor FROM PedidoStatus WHERE Valor=0 FOR UPDATE",
                transaction: Transaction);
    }

    public Task CommitAsync() => Transaction.CommitAsync();
    public ValueTask DisposeAsync() => Connection.DisposeAsync();
}
