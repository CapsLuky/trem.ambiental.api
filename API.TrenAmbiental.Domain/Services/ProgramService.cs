using Microsoft.Extensions.Localization;
using API.TrenAmbiental.DTO;
using System;
using System.Threading.Tasks;
using API.TrenAmbiental.Data.Mysql.Repositories;

namespace API.TrenAmbiental.Domain.Services;

public sealed class ProgramService(ProgramRepository data, IStringLocalizer<Messages> text)
{
    public Task<object> Impact(int id) => data.Impact(id);
    public Task<object> Goal(int id) => data.Goal(id);
    public Task<bool> Change(int id, int? product) => data.Change(id,product);

    public async Task<object> Badges(int id)
    {
        var t = await data.Totals(id);
        return new[] {
            new Badge(text["Primeiro passo"],t.Visitas,1,text["pesagem"]),
            new Badge(text["Eco iniciante"],t.Kg,5,"kg"),
            new Badge(text["Eco participante"],t.Kg,25,"kg"),
            new Badge(text["Eco especialista"],t.Kg,50,"kg"),
            new Badge(text["Guardião ambiental"],t.Kg,100,"kg"),
            new Badge(text["Reciclador versátil"],t.Tipos,3,text["materiais"]),
            new Badge(text["Participante frequente"],t.Meses,3,text["meses consecutivos"]),
            new Badge(text["Primeira recompensa"],t.Entregues,1,text["pedido entregue"])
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
