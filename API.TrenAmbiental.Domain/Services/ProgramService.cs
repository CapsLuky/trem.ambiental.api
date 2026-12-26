using System;
using System.Threading.Tasks;
using API.TrenAmbiental.Data.Mysql.Repositories;

namespace API.TrenAmbiental.Domain.Services;

public sealed class ProgramService(ProgramRepository data)
{
    public Task<object> Impact(int id) => data.Impact(id);
    public Task<object> Goal(int id) => data.Goal(id);
    public Task<bool> Change(int id, int? product) => data.Change(id,product);

    public async Task<object> Badges(int id)
    {
        var t = await data.Totals(id);
        return new[] {
            new Badge("Primeiro passo",t.Visitas,1,"pesagem"),
            new Badge("Eco iniciante",t.Kg,5,"kg"),
            new Badge("Eco participante",t.Kg,25,"kg"),
            new Badge("Eco especialista",t.Kg,50,"kg"),
            new Badge("Guardião ambiental",t.Kg,100,"kg"),
            new Badge("Reciclador versátil",t.Tipos,3,"materiais"),
            new Badge("Participante frequente",t.Meses,3,"meses consecutivos"),
            new Badge("Primeira recompensa",t.Entregues,1,"pedido entregue")
        };
    }
    public record Badge(string Nome, decimal Atual, int Alvo, string Unidade);

    public async Task<object> Dashboard(string section,DateTime start,DateTime end,bool admin) =>
        section switch {
            "resumo" => await data.Summary(start,end,admin),
            "coletas" => await data.Collections(start,end),
            "engajamento" when admin => await data.Engagement(start,end),
            "recompensas" when admin => await data.Rewards(start,end),
            _ => throw new ArgumentException(nameof(section))
        };
}
