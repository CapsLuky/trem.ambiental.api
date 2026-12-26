using System.Collections.Generic;
using System.Threading.Tasks;
using Dapper;

namespace API.TrenAmbiental.Data.Mysql.Repositories;

public abstract class BaseRepository(DatabaseSession session)
{
    protected Task<T> QueryFirstOrDefaultAsync<T>(string sql, object param) =>
        session.Connection.QueryFirstOrDefaultAsync<T>(sql, WithCulture(sql, param), session.Transaction);

    protected T QueryFirstOrDefault<T>(string sql, object param) =>
        session.Connection.QueryFirstOrDefault<T>(sql, param, session.Transaction);

    protected Task<int> ExecuteAsync(string sql, object param) =>
        session.Connection.ExecuteAsync(sql, param, session.Transaction);

    protected int Execute(string sql, object param) =>
        session.Connection.Execute(sql, param, session.Transaction);

    protected Task<T> ExecuteScalarAsync<T>(string sql, object param) =>
        session.Connection.ExecuteScalarAsync<T>(sql, WithCulture(sql, param), session.Transaction);

    protected Task<IEnumerable<T>> QueryAsync<T>(string sql, object param) =>
        session.Connection.QueryAsync<T>(sql, WithCulture(sql, param), session.Transaction);

    private static object WithCulture(string sql, object param)
    {
        if (!sql.Contains("@english")) return param;
        var parameters = new DynamicParameters(param);
        parameters.Add("english", DTO.Messages.English);
        return parameters;
    }
}
