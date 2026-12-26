using System.Linq;
using API.TrenAmbiental.DTO.DomainObjects;
using API.TrenAmbiental.DTO.Enum;
using Microsoft.AspNetCore.Mvc;
using API.TrenAmbiental.Data.Mysql.Repositories;
using Microsoft.Extensions.DependencyInjection;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace API.TrenAmbiental.WebApi.Bases
{
    [ApiController]
    public class MainController : ControllerBase
    {
        private readonly INotificador _notificador;

        public MainController(INotificador notificador)
        {
            _notificador = notificador;
        }

        protected int CurrentId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
        protected bool OtherConsumer(int id) => User.IsInRole("3") && CurrentId != id;

        protected bool OperacaoValida()
        {
            return !_notificador.TemNotificacao(ETipoNotificacao.error.ToString());
        }

        protected ActionResult CustomResponse(object result = null)
        {
            if (result is false) HttpContext.RequestServices.GetRequiredService<DatabaseSession>().Failed = true;
            if (OperacaoValida())
                return Ok(new
                {
                    success = true,
                    errors = System.Array.Empty<Notificacao>(),
                    payload = result,
                    messages = _notificador.ObterNotificacoes()
                });

            return OperacaoInvalida();
        }

        protected ActionResult OperacaoInvalida()
        {
            var result = new
            {
                success = false,
                messages = _notificador.ObterNotificacoes(),
                errors = _notificador.ObterNotificacoes(),
                erro = _notificador.ObterNotificacoes()
            };

            return new ObjectResult(result)
            {
                StatusCode = (int)_notificador.ObterStatusCode()
            };
        }

        protected ActionResult CustomResponse(ModelStateDictionary modelState)
        {
            if (!modelState.IsValid) NotificarErroModelInvalida(modelState);
            return CustomResponse();
        }

        protected void NotificarErroModelInvalida(ModelStateDictionary modalState)
        {
            foreach (var entry in modalState)
            {
                if (entry.Value.Errors.Count == 0) continue;
                var message = entry.Key switch
                {
                    "Email" => "O campo Email é obrigatório",
                    "Senha" => "O campo Senha é obrigatório",
                    _ => "Valor inválido."
                };
                NotificarErro("Erro", message);
            }
        }

        protected void NotificarErro(string titulo, string mensagem)
        {
            _notificador.Handle(new Notificacao(titulo, mensagem, ETipoNotificacao.error.ToString()));
        }
    }
}