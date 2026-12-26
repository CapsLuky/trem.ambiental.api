using System;
using System.Threading.Tasks;
using API.TrenAmbiental.Domain.Services;
using API.TrenAmbiental.DTO.DomainObjects;
using API.TrenAmbiental.WebApi.Bases;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.TrenAmbiental.WebApi.Controllers;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}")]
public class ProgramController(INotificador notifier, ProgramService service) : MainController(notifier)
{
    [Authorize(Roles="3"),HttpGet("Impacto/meu")]
    public async Task<ActionResult> Impact() => CustomResponse(await service.Impact(CurrentId));

    [Authorize(Roles="1,2"),HttpGet("Impacto/participantes/{id:int}")]
    public async Task<ActionResult> Participant(int id) => CustomResponse(await service.Impact(id));

    [Authorize(Roles="3"),HttpGet("Conquistas/minhas")]
    public async Task<ActionResult> Badges() => CustomResponse(await service.Badges(CurrentId));

    [Authorize(Roles="3"),HttpGet("Metas/atual")]
    public async Task<ActionResult> Goal() => CustomResponse(await service.Goal(CurrentId));

    public record Selection(int IdProduto);

    [Authorize(Roles="3"),HttpPut("Metas/atual")]
    public async Task<ActionResult> Choose([FromBody] Selection selection)
    {
        if (selection == null || !await service.Change(CurrentId, selection.IdProduto))
        {
            NotificarErro("Meta","Produto indisponível.");
            return CustomResponse(false);
        }
        return await Goal();
    }

    [Authorize(Roles="3"),HttpDelete("Metas/atual")]
    public async Task<ActionResult> Remove()
    {
        await service.Change(CurrentId,null);
        return await Goal();
    }

    [Authorize(Roles="1,2"),HttpGet("Dashboard/{section:regex(^(resumo|coletas)$)}")]
    public Task<ActionResult> Operations(string section, DateTime? inicio, DateTime? fim) =>
        Report(section,inicio,fim);

    [Authorize(Roles="1"),HttpGet("Dashboard/{section:regex(^(engajamento|recompensas)$)}")]
    public Task<ActionResult> Management(string section, DateTime? inicio, DateTime? fim) =>
        Report(section,inicio,fim);

    private async Task<ActionResult> Report(string section, DateTime? inicio, DateTime? fim)
    {
        var end = fim?.Date ?? DataHoraAtual.Agora().Date;
        var start = inicio?.Date ?? (end.Year < 1900 ? end : end.AddDays(-29));
        if (!ModelState.IsValid || start > end || start.Year<1900 || end.Year>9998 || (end-start).Days>3650)
        {
            NotificarErro("Período","Confira as datas selecionadas.");
            return CustomResponse(false);
        }
        return CustomResponse(await service.Dashboard(section.ToLowerInvariant(),start,end.AddDays(1),User.IsInRole("1")));
    }
}
