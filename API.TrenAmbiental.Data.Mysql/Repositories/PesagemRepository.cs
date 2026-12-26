using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using API.TrenAmbiental.Data.Mysql.Interfaces;
using API.TrenAmbiental.DTO.Model.Pesagem;
using API.TrenAmbiental.DTO.ViewModel.Pesagem;

namespace API.TrenAmbiental.Data.Mysql.Repositories
{
    public class PesagemRepository : BaseRepository, IPesagemRepository
    {
        public PesagemRepository(DatabaseSession config) : base(config)
        {
        }

        public async Task<List<ItemReciclavelViewModel>> BuscarReciclavelList()
        {
            var sql = "SELECT Id, IF(@english,COALESCE(NULLIF(TRIM(NomeEn),''),Nome),Nome) AS Nome, Ponto FROM Reciclavel WHERE Ativo = 1";

            var resposta = await QueryAsync<ItemReciclavelViewModel>(sql, new { });
            return resposta.ToList();
        }
        public async Task<List<PesquisaUsuarioViewModel>> PesquisarUsuario(string textoPesquisa)
        {
            const string sql = @"SELECT Id, Nome, Email, Apelido FROM Usuario WHERE Ativo = 1 AND IdValorPerfil IN (3,4)
                AND (Id = @id OR Nome LIKE @term OR Email LIKE @term) ORDER BY Nome LIMIT 5";
            int.TryParse(textoPesquisa, out var id);
            var resposta = await QueryAsync<PesquisaUsuarioViewModel>(sql, new { id, term = $"%{textoPesquisa}%" });
            return resposta.ToList();
        }

        public async Task<bool> GravarHistoricoPesagem(PesagemHistoricoModel pesagemLancamento)
        {
            // DatabaseSession serializes writes before this read. A replay must match the original input.
            if (pesagemLancamento.Operacao.HasValue)
            {
                var prior = await QueryFirstOrDefaultAsync<PesagemHistoricoModel>("""
                    SELECT IdUsuarioCliente,IdReciclavel,Peso,Ponto,Cancelado FROM PesagemHistorico
                    WHERE IdUsuarioOperador=@IdUsuarioOperador AND Operacao=@Operacao
                    """, pesagemLancamento);
                if (prior != null)
                {
                    pesagemLancamento.Ponto = prior.Ponto;
                    return !prior.Cancelado && prior.IdUsuarioCliente == pesagemLancamento.IdUsuarioCliente
                        && prior.IdReciclavel == pesagemLancamento.IdReciclavel && prior.Peso == pesagemLancamento.Peso;
                }
            }
            const string sql = """
                INSERT INTO PesagemHistorico(IdUsuarioOperador,IdUsuarioCliente,IdReciclavel,Peso,Ponto,DataLancamento,Operacao)
                SELECT @IdUsuarioOperador,Id,@IdReciclavel,@Peso,@Ponto,@DataLancamento,@Operacao
                FROM Usuario WHERE Id=@IdUsuarioCliente AND Ativo AND IdValorPerfil IN (3,4)
                """;
            var linhasAfetadas = await ExecuteAsync(sql, pesagemLancamento);
            if (linhasAfetadas > 0)
                await ExecuteAsync(ProgramRepository.Reach, new { idUsuario = pesagemLancamento.IdUsuarioCliente });

            return linhasAfetadas > 0;
        }

        public async Task<bool> AtualizarHistoricoPesagem(PesagemHistoricoModel pesagemLancamento)
        {
            const string sql = @"UPDATE PesagemHistorico
                                 SET
                                    Cancelado = @Cancelado,
                                    DataCancelado = @DataCancelado
                                 WHERE Id = @Id AND Cancelado=0";

            var linhasAfetadas = await ExecuteAsync(sql, pesagemLancamento);

            return linhasAfetadas > 0;
        }

        public async Task<List<PesagemHistoricoViewModel>> BuscarHistoricoPesagemList()
        {
            const string sql =
                @"SELECT P.Id, UO.Nome AS Operador, UC.Nome AS Cliente, IF(@english,COALESCE(NULLIF(TRIM(R.NomeEn),''),R.Nome),R.Nome) AS Reciclavel, Peso, P.Ponto, DataLancamento, Cancelado, DataCancelado
                                FROM PesagemHistorico AS P
                                INNER JOIN Usuario AS UO ON UO.Id = P.IdUsuarioOperador
                                INNER JOIN Usuario AS UC ON UC.Id = P.IdUsuarioCliente
                                INNER JOIN Reciclavel R ON R.Id = P.IdReciclavel
                                ORDER BY DataLancamento DESC";

            var pesagemHistoricos = await QueryAsync<PesagemHistoricoViewModel>(sql, new { });

            return pesagemHistoricos.ToList();
        }

        public async Task<List<PesagemHistoricoViewModel>> BuscarHistoricoPesagemList(int idUsuarioCliente)
        {
            const string sql =
                @"SELECT P.Id, UO.Nome AS Operador, UC.Nome AS Cliente, IF(@english,COALESCE(NULLIF(TRIM(R.NomeEn),''),R.Nome),R.Nome) AS Reciclavel, Peso, P.Ponto, DataLancamento, Cancelado, DataCancelado
                                FROM PesagemHistorico AS P
                                INNER JOIN Usuario AS UO ON UO.Id = P.IdUsuarioOperador
                                INNER JOIN Usuario AS UC ON UC.Id = P.IdUsuarioCliente
                                INNER JOIN Reciclavel R ON R.Id = P.IdReciclavel
                                WHERE P.IdUsuarioCliente = @idUsuarioCliente
                                AND Cancelado = 0
                                ORDER BY DataLancamento DESC";

            var pesagemHistoricos =
                await QueryAsync<PesagemHistoricoViewModel>(sql, new { idUsuarioCliente });

            return pesagemHistoricos.ToList();
        }

        public async Task<List<PesagemHistoricoViewModel>> BuscarHistoricoPesagemPorDataList(
            PesagemFiltroHistoricoModel filtro)
        {
            var sql =
                @"SELECT P.Id, UO.Nome AS Operador, UC.Nome AS Cliente, IF(@english,COALESCE(NULLIF(TRIM(R.NomeEn),''),R.Nome),R.Nome) AS Reciclavel, Peso, P.Ponto, DataLancamento, Cancelado, DataCancelado
                                FROM PesagemHistorico AS P
                                INNER JOIN Usuario AS UO ON UO.Id = P.IdUsuarioOperador
                                INNER JOIN Usuario AS UC ON UC.Id = P.IdUsuarioCliente
                                INNER JOIN Reciclavel R ON R.Id = P.IdReciclavel
                                WHERE (DataLancamento BETWEEN @dataInicio AND @dataFim)";

            if (filtro.idUsuario is not null)
                sql += " AND P.IdUsuarioCliente = @idUsuario AND Cancelado = 0";

            sql += " ORDER BY DataLancamento DESC";

            var pesagemHistoricos =
                await QueryAsync<PesagemHistoricoViewModel>(sql, filtro);

            return pesagemHistoricos.ToList();
        }

        public async Task<int> BuscarPesoUsuario(PesoFiltroModel filtro)
        {
            string sql =
                @"SELECT IFNULL(SUM(Peso),0) FROM PesagemHistorico
                  WHERE idUsuarioCliente = @idUsuario
                    AND Cancelado = 0";

            if (filtro.dataInicio is not null && filtro.dataFim is not null)
            {
                sql += " AND (DataLancamento BETWEEN @dataInicio AND @dataFim)";
            }

            return await QueryFirstOrDefaultAsync<int>(sql, filtro);
        }
    }
}