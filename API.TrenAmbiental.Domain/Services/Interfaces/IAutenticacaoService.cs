using System.Threading.Tasks;
using API.TrenAmbiental.DTO.Model.Autenticacao;
using API.TrenAmbiental.DTO.ViewModel.Cadastro;

namespace API.TrenAmbiental.Domain.Services.Interfaces
{
    public interface IAutenticacaoService
    {
        Task<bool> ChecarUsuarioAtivo(string email);
        Task<UsuarioInfoViewModel> BuscarInfoUsuario(string email);
        Task<bool> ChecarUsuarioSenha(string email, string senha);
        string CriptografarSenha(string senha);
        Task<bool> AlterarSenha(AlterarSenhaModel alterarSenha);
        UsuarioInfoViewModel GerarJwt(UsuarioInfoViewModel usuarioInfo);
        Task EnviarEmailComTokenParaResetarSenha(string email);
        Task<string> ValidarToken(string token);
        string GerarSenhaAleatoria();
    }
}