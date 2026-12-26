using Microsoft.Extensions.Localization;
using System.Collections.Generic;
using System.Linq;
using System.Net;

namespace API.TrenAmbiental.DTO.DomainObjects
{
    public class Notificador : INotificador
    {
        private readonly List<Notificacao> _notificacoes;
        private HttpStatusCode _statusCode;

        private readonly IStringLocalizer<Messages> _text;

        public Notificador(IStringLocalizer<Messages> text)
        {
            _text = text;
            _notificacoes = new List<Notificacao>();
        }

        public void Handle(Notificacao notificacao, HttpStatusCode statusCode = HttpStatusCode.OK)
        {
            if (!string.IsNullOrEmpty(notificacao.Titulo)) notificacao.Titulo = _text[notificacao.Titulo];
            notificacao.Mensagem = _text[notificacao.Mensagem, notificacao.Arguments];
            _notificacoes.Add(notificacao);
            _statusCode = statusCode;
        }

        public void ApagarNotificacoes()
        {
            _notificacoes.Clear();
        }

        public List<Notificacao> ObterNotificacoes()
        {
            return _notificacoes;
        }

        public HttpStatusCode ObterStatusCode()
        {
            return _statusCode;
        }

        public bool TemNotificacao(string tipo)
        {
            return _notificacoes.Any(notificacao => notificacao.Tipo == tipo);
        }
    }
}