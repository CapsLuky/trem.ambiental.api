using System;
using System.Threading.Tasks;

namespace API.TrenAmbiental.Data.Mysql.Repositories;

public sealed class ProgramRepository(DatabaseSession session, API.TrenAmbiental.Data.Mysql.Interfaces.IPontuacaoRepository points) : BaseRepository(session)
{
    internal const string Reach = """
        UPDATE Meta m JOIN Produto p ON p.Id=m.IdProduto SET m.Atingida=NOW(6)
        WHERE m.IdUsuario=@idUsuario AND m.Encerrada IS NULL AND m.Atingida IS NULL
        AND p.ValorPontos <=
          (SELECT COALESCE(SUM(Ponto),0) FROM PesagemHistorico WHERE IdUsuarioCliente=@idUsuario AND Cancelado=0)
          -(SELECT COALESCE(SUM(ValorTotal),0) FROM Pedido WHERE IdUsuario=@idUsuario AND PedidoStatus IN(1,2,3))
        """;

    public async Task<bool> Change(int idUsuario, int? product)
    {
        var args = new { idUsuario, product };
        if (product.HasValue && !await ExecuteScalarAsync<bool>(
            "SELECT EXISTS(SELECT 1 FROM Produto WHERE Id=@product AND Ativo AND QuantidadeEstoque>0)", args))
            return false;
        await ExecuteAsync("""
            UPDATE Meta SET Encerrada=NOW(6),Motivo=IF(@product IS NULL,'removida','substituida')
            WHERE IdUsuario=@idUsuario AND Encerrada IS NULL AND (@product IS NULL OR IdProduto<>@product)
            """,args);
        if (product.HasValue)
        {
            await ExecuteAsync("""
                INSERT INTO Meta(IdUsuario,IdProduto) SELECT @idUsuario,@product WHERE NOT EXISTS
                (SELECT 1 FROM Meta WHERE IdUsuario=@idUsuario AND Encerrada IS NULL)
                """,args);
            await ExecuteAsync(Reach,args);
        }
        return true;
    }

    public async Task<object> Goal(int idUsuario)
    {
        var saldo = await points.BuscarSaldoUsuario(idUsuario);
        var meta = await QueryFirstOrDefaultAsync<dynamic>("""
            SELECT p.Id produto,IF(@english,COALESCE(NULLIF(TRIM(p.NomeEn),''),p.Nome),p.Nome) nome,p.ValorPontos preco,IF(p.Ativo,p.QuantidadeEstoque,0) estoque,
              GREATEST(0,p.ValorPontos-@saldo) faltam,
              LEAST(100,GREATEST(0,FLOOR(100*@saldo/p.ValorPontos))) progresso
            FROM Meta m JOIN Produto p ON p.Id=m.IdProduto WHERE IdUsuario=@idUsuario AND Encerrada IS NULL
            """,new { idUsuario,saldo });
        var materiais = meta == null ? null : await QueryAsync<dynamic>("""
            SELECT IF(@english,COALESCE(NULLIF(TRIM(NomeEn),''),Nome),Nome) nome,CEILING(@rest*1000/Ponto)/1000 kg FROM Reciclavel WHERE Ativo ORDER BY Id
            """,new { rest=(decimal)meta.faltam });
        return new { saldo, meta, materiais };
    }

    public Task<Stats> Totals(int id) => QueryFirstOrDefaultAsync<Stats>("""
        WITH months AS (SELECT DISTINCT YEAR(DataLancamento)*12+MONTH(DataLancamento) n
          FROM PesagemHistorico WHERE IdUsuarioCliente=@id AND Cancelado=0),
        streak AS (SELECT n-ROW_NUMBER() OVER(ORDER BY n) grp FROM months),
        runs AS (SELECT COUNT(*) length FROM streak GROUP BY grp)
        SELECT COALESCE(SUM(Peso),0) Kg, COUNT(*) Visitas,COALESCE(SUM(Ponto),0) Pontos,
          COUNT(DISTINCT IdReciclavel) Tipos,(SELECT COALESCE(MAX(length),0) FROM runs) Meses,
          (SELECT COUNT(*) FROM Pedido WHERE IdUsuario=@id AND PedidoStatus=3) Entregues
        FROM PesagemHistorico WHERE IdUsuarioCliente=@id AND Cancelado=0
        """,new {id});

    public async Task<object> Impact(int id) => new {
        total = await Totals(id), objetivo = await Goal(id),
        perfil = await QueryFirstOrDefaultAsync<dynamic>("""
            SELECT Nome nome,Email email,(SELECT pos FROM
              (SELECT IdUsuario,ROW_NUMBER() OVER(ORDER BY Pontos DESC,IdUsuario) pos FROM Ranking
               WHERE EXTRACT(YEAR_MONTH FROM DataAtualizacao)=EXTRACT(YEAR_MONTH FROM NOW())) ranked
               WHERE IdUsuario=@id) ranking FROM Usuario WHERE Id=@id
            """,new {id}),
        atividades = await QueryAsync<dynamic>("""
            SELECT IF(@english,COALESCE(NULLIF(TRIM(r.NomeEn),''),r.Nome),r.Nome) nome,h.Peso kg,h.Ponto pontos,h.DataLancamento data FROM PesagemHistorico h
            JOIN Reciclavel r ON r.Id=h.IdReciclavel WHERE IdUsuarioCliente=@id AND Cancelado=0 ORDER BY h.Id DESC
            """, new {id}),
        pedidos = await QueryAsync<dynamic>("""
            SELECT p.Id codigo,p.ValorTotal pontos,p.DataPedido data,p.Validade validade,p.DataFechamento fim,
              IF(@english,ELT(p.PedidoStatus+1,'Draft','Ready for Pickup','Reversed','Delivered','Canceled','Expired'),s.Nome) situacao,p.PedidoStatus estado,GROUP_CONCAT(CONCAT(i.Quantidade,' × ',IF(@english,COALESCE(NULLIF(TRIM(i.ProdutoNomeEn),''),i.ProdutoNome),i.ProdutoNome)) ORDER BY i.Id) itens
            FROM Pedido p JOIN PedidoStatus s ON s.Valor=p.PedidoStatus JOIN PedidoItem i ON i.IdPedido=p.Id
            WHERE p.IdUsuario=@id AND p.PedidoStatus<>0 GROUP BY p.Id,s.Nome ORDER BY p.DataPedido DESC
            """,new {id})
    };

    public async Task<object> Summary(DateTime start, DateTime end, bool admin)
    {
        async Task<object> Period(DateTime a,DateTime b) => await QueryFirstOrDefaultAsync<dynamic>("""
            SELECT COALESCE(SUM(Peso),0) kg,COUNT(DISTINCT IdUsuarioCliente) ativos,COALESCE(SUM(Ponto),0) pontos,
              (SELECT COUNT(*) FROM Pedido WHERE PedidoStatus=3 AND DataFechamento>=@a AND DataFechamento<@b) entregas
            FROM PesagemHistorico WHERE Cancelado=0 AND DataLancamento>=@a AND DataLancamento<@b
            """,new {a,b});
        return new {
            atual=await Period(start,end), anterior=await Period(start-(end-start),start),
            pendentes=await ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Pedido WHERE PedidoStatus=1",null),
            estoque=admin ? await QueryAsync<dynamic>("""
                SELECT IF(@english,COALESCE(NULLIF(TRIM(NomeEn),''),Nome),Nome) nome,QuantidadeEstoque qtd FROM Produto WHERE Ativo AND QuantidadeEstoque<=QuantidadeEstoqueBaixo
                ORDER BY QuantidadeEstoque
                """,null) : null,
            vencimentos=await QueryAsync<dynamic>("""
                SELECT p.Id codigo,u.Nome nome,p.Validade validade FROM Pedido p JOIN Usuario u ON u.Id=p.IdUsuario
                WHERE PedidoStatus=1 AND Validade<NOW()+INTERVAL 3 DAY ORDER BY Validade
                """,null),
            ultimas=await QueryAsync<dynamic>("""
                SELECT u.Nome nome,IF(@english,COALESCE(NULLIF(TRIM(r.NomeEn),''),r.Nome),r.Nome) material,h.Peso kg,h.DataLancamento data FROM PesagemHistorico h
                JOIN Usuario u ON u.Id=h.IdUsuarioCliente JOIN Reciclavel r ON r.Id=h.IdReciclavel
                WHERE Cancelado=0 AND DataLancamento>=@start AND DataLancamento<@end ORDER BY DataLancamento DESC LIMIT 6
                """,new {start,end})
        };
    }

    public async Task<object> Collections(DateTime start, DateTime end) => new {
        serie=await QueryAsync<dynamic>("""
            SELECT DATE_FORMAT(DataLancamento,'%Y-%m-%d') dia,SUM(Peso) kg,COUNT(DISTINCT IdUsuarioCliente) pessoas
            FROM PesagemHistorico WHERE Cancelado=0 AND DataLancamento>=@prior AND DataLancamento<@end GROUP BY dia ORDER BY dia
            """,new {prior=start-(end-start),end}),
        materiais=await QueryAsync<dynamic>("""
            SELECT IF(@english,COALESCE(NULLIF(TRIM(NomeEn),''),Nome),Nome) nome,SUM(Peso) kg FROM PesagemHistorico JOIN Reciclavel r ON r.Id=IdReciclavel
            WHERE Cancelado=0 AND DataLancamento>=@start AND DataLancamento<@end GROUP BY r.Id ORDER BY kg DESC
            """,new {start,end})
    };

    public Task<dynamic> Engagement(DateTime start, DateTime end) => QueryFirstOrDefaultAsync<dynamic>("""
        WITH visitors AS (
          SELECT IdUsuarioCliente,MAX(DataLancamento<@month) antes,MAX(DataLancamento>=@month) depois
          FROM PesagemHistorico WHERE Cancelado=0 AND DataLancamento>=@month-INTERVAL 1 MONTH AND DataLancamento<@end
          GROUP BY IdUsuarioCliente)
        SELECT (SELECT COUNT(*) FROM Meta WHERE Criada<@end AND (Encerrada IS NULL OR Encerrada>=@end)) abertas,
          COUNT(*) atingidas,COUNT(CASE WHEN IdPedido IS NOT NULL AND Encerrada<@end THEN 1 END) convertidas,
          (SELECT ROUND(100*SUM(antes*depois)/NULLIF(SUM(antes),0),1) FROM visitors) retencao,
          (SELECT ROUND(COUNT(*)/NULLIF(COUNT(DISTINCT IdUsuarioCliente),0),2) FROM PesagemHistorico
            WHERE Cancelado=0 AND DataLancamento>=@start AND DataLancamento<@end) frequencia
        FROM Meta WHERE Atingida>=@start AND Atingida<@end
        """,new {start,end,month=end.AddDays(-1).AddDays(1-end.AddDays(-1).Day)});

    public async Task<object> Rewards(DateTime start,DateTime end) => new {
        desejadas=await QueryAsync<dynamic>("""
            SELECT IF(@english,COALESCE(NULLIF(TRIM(NomeEn),''),Nome),Nome) nome,COUNT(*) qtd FROM Meta JOIN Produto ON Produto.Id=IdProduto
            WHERE Criada>=@start AND Criada<@end GROUP BY IdProduto ORDER BY qtd DESC,Nome
            """,new {start,end}),
        entregues=await QueryAsync<dynamic>("""
            SELECT IF(@english,COALESCE(NULLIF(TRIM(ProdutoNomeEn),''),ProdutoNome),ProdutoNome) nome,SUM(Quantidade) qtd FROM PedidoItem JOIN Pedido ON Pedido.Id=IdPedido
            WHERE PedidoStatus=3 AND DataFechamento>=@start AND DataFechamento<@end GROUP BY ProdutoNome,ProdutoNomeEn ORDER BY qtd DESC,nome
            """,new {start,end})
    };
}

public sealed class Stats
{
    public decimal Kg { get; set; }
    public int Visitas { get; set; }
    public int Pontos { get; set; }
    public int Tipos { get; set; }
    public int Meses { get; set; }
    public int Entregues { get; set; }
}
