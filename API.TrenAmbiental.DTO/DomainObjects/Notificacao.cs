namespace API.TrenAmbiental.DTO.DomainObjects
{
    public class Notificacao
    {
        public string Code { get; }
        internal object[] Arguments { get; }
        public string Titulo { get; internal set; }
        public string Mensagem { get; internal set; }
        public string Tipo { get; }

        public Notificacao(string titulo, string mensagem, string tipo, params object[] arguments)
        {
            Arguments = arguments;
            Code = Messages.Code(mensagem);
            Tipo = tipo;
            Titulo = titulo;
            Mensagem = mensagem;
        }
    }
}