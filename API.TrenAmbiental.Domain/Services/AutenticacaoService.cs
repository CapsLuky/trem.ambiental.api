using Microsoft.Extensions.Localization;
using System;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using API.TrenAmbiental.Data.Mysql.Interfaces;
using API.TrenAmbiental.Domain.Services.Interfaces;
using API.TrenAmbiental.DTO;
using API.TrenAmbiental.DTO.DomainObjects;
using API.TrenAmbiental.DTO.Enum;
using API.TrenAmbiental.DTO.Model.Autenticacao;
using API.TrenAmbiental.DTO.ViewModel.Cadastro;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace API.TrenAmbiental.Domain.Services
{
    public class AutenticacaoService : IAutenticacaoService
    {
        private readonly INotificador _notificador;
        private readonly IStringLocalizer<Messages> _text;
        private readonly IEmailService _emailService;
        private readonly ILogger<AutenticacaoService> _logger;
        private readonly IAutenticacaoRepository _autenticacaoRepository;
        private readonly ICadastroRepository _cadastroRepository;
        private readonly AppSettings _appSettings;

        public AutenticacaoService(
                                   IStringLocalizer<Messages> text, IEmailService emailService,
                                   INotificador notificador,
                                   ILogger<AutenticacaoService> logger,
                                   IOptions<AppSettings> appSettings,
                                   IAutenticacaoRepository autenticacaoRepository,
                                   ICadastroRepository cadastroRepository)
        {
            _autenticacaoRepository = autenticacaoRepository;
            _cadastroRepository = cadastroRepository;
            _text = text;
            _emailService = emailService;
            _notificador = notificador;
            _logger = logger;
            _appSettings = appSettings.Value;
        }

        public async Task<bool> AlterarSenha(AlterarSenhaModel alterarSenha)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(alterarSenha.SenhaNova)) return false;
                var senhaNovaCriptografada = CriptografarSenha(alterarSenha.SenhaNova);
                
                var senhaAlteradaComSucesso =
                    await _autenticacaoRepository.AtualizarSenha(alterarSenha.Email, senhaNovaCriptografada);
                
                return senhaAlteradaComSucesso;
            }
            catch (Exception e)
            {
                _logger.LogError($"Erro ao alterar senha, Email: {alterarSenha.Email} - {e.Message}", e);
                return false;
            }
        }

        public string CriptografarSenha(string senha)
        {
            var senhaCriptografada = BCrypt.Net.BCrypt.HashPassword(senha, workFactor: 13);
            return senhaCriptografada;
        }

        public async Task<UsuarioInfoViewModel> BuscarInfoUsuario(string email)
        {
            try
            {
                var usuarioInfo = await _cadastroRepository.BuscarUsuarioPorEmail(email);
                return usuarioInfo;
            }
            catch (Exception e)
            {
                _notificador.Handle(new Notificacao("Erro", "Tivemos um erro inesperado",
                    ETipoNotificacao.error.ToString()));
                _logger.LogError($"Erro ao buscar usuario info, Email: {email} - {e.Message}", e);
                throw;
            }
        }

        public async Task<bool> ChecarUsuarioSenha(string email, string senha)
        {
            try
            {
                var senhaAtual = await _autenticacaoRepository.BuscarSenha(email);

                if (string.IsNullOrEmpty(senhaAtual) || string.IsNullOrWhiteSpace(senha))
                    return false;

                return BCrypt.Net.BCrypt.Verify(senha, senhaAtual);
            }
            catch (Exception e)
            {
                _logger.LogError($"Erro ao checar usuario e senha, Email: {email} - {e.Message}", e);
                throw;
            }
        }

        public async Task<bool> ChecarUsuarioAtivo(string email)
        {
            try
            {
                var ativo = await _autenticacaoRepository.ChecarUsuarioAtivo(email);
                
                if (ativo == 0)
                {
                    _notificador.Handle(new Notificacao("Erro", "Email ou senha incorretos",
                        ETipoNotificacao.error.ToString()));
                }

                return Convert.ToBoolean(ativo);
                
            }
            catch (Exception e)
            {
                _notificador.Handle(new Notificacao("Erro", "Erro ao verificar usuário e senha",
                    ETipoNotificacao.error.ToString()));
                _logger.LogError($"Erro ao verificar usuário e senha, Email: {email} - {e.Message}", e);
                throw;
            }
        }

        public UsuarioInfoViewModel GerarJwt(UsuarioInfoViewModel usuarioInfo)
        {
            var subject = new ClaimsIdentity(
                new[]
                {
                    new Claim(JwtRegisteredClaimNames.Sub, usuarioInfo.Id.ToString()),
                    new Claim(JwtRegisteredClaimNames.Email, usuarioInfo.Email),
                    //new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()), //ID do token
                    new(JwtRegisteredClaimNames.Nbf, ConverterParaDataUnix(DateTime.UtcNow)
                        .ToString()), // Não é válido antes de...
                    new Claim(JwtRegisteredClaimNames.Iat, ConverterParaDataUnix(DateTime.UtcNow).ToString(),
                        ClaimValueTypes.Integer64), // Quando foi emitido
                    new Claim(ClaimTypes.Name, usuarioInfo.Nome),
                    new Claim(ClaimTypes.Role, usuarioInfo.IdValorPerfil.ToString())
                });

            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.UTF8.GetBytes(_appSettings.Secret);
            var token = tokenHandler.CreateToken(new SecurityTokenDescriptor
            {
                Issuer = _appSettings.Emissor,
                Audience = _appSettings.ValidoEm,
                Subject = subject,
                Expires = DateTime.UtcNow.AddHours(_appSettings.ExpiracaoHoras),
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key),
                    SecurityAlgorithms.HmacSha256Signature)
            });

            var encodedToken = tokenHandler.WriteToken(token);

            usuarioInfo.AccessToken = encodedToken;
            usuarioInfo.ExpiresIn = TimeSpan.FromHours(_appSettings.ExpiracaoHoras).TotalSeconds;

            return usuarioInfo;
        }
        
        public async Task<string> ValidarToken(string token)
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.UTF8.GetBytes(_appSettings.Secret);

            try
            {
                tokenHandler.ValidateToken(token, new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ValidateIssuer = true, ValidIssuer = _appSettings.Emissor,
                    ValidateAudience = true, ValidAudience = "password-reset",
                    // set clockskew to zero so tokens expire exactly at token expiration time (instead of 5 minutes later)
                    ClockSkew = TimeSpan.Zero
                }, out SecurityToken validatedToken);

                var jwtToken = (JwtSecurityToken)validatedToken;

                var email = jwtToken.Claims.First(x => x.Type == "email").Value;
                var stamp = jwtToken.Claims.First(x => x.Type == "stamp").Value;
                if (stamp != await PasswordStamp(email)) return null;
                return email;
            }
            catch (Exception e)
            {
                _logger.LogError($"Erro ao validar token. {e.Message}", e);
                return null;
            }
        }
        
        private static long ConverterParaDataUnix(DateTime date)
        {
            return (long) Math.Round((date.ToUniversalTime() - new DateTimeOffset(1970, 1, 1, 0, 0, 0, TimeSpan.Zero))
                .TotalSeconds);
        }

        public async Task EnviarEmailComTokenParaResetarSenha(string email)
        {
            try
            {
                var token = GerarJwtRecuperarEmail(email, await PasswordStamp(email));
                var body = _text["Para redefinir sua senha, acesse "].Value +
                    Environment.GetEnvironmentVariable("PORTAL_URL") + "/login/resetar-senha/";
                string assunto = _text["Recuperação de senha Trem Ambiental"];

                _emailService.EnviarEmail(email, assunto, body, token);
            }
            catch (Exception e)
            {
                _notificador.Handle(new Notificacao("Erro", "Erro ao enviar email", ETipoNotificacao.error.ToString()));
                _logger.LogError($"Erro ao enviar email. {email}. {e.Message}", e);
                throw;
            }
        }


        // Changing the stored password invalidates all outstanding recovery links.
        private async Task<string> PasswordStamp(string email)
        {
            var hash = await _autenticacaoRepository.BuscarSenha(email);
            return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(hash)));
        }

        private string GerarJwtRecuperarEmail(string email, string stamp)
        {
            var subject = new ClaimsIdentity(
                new[]
                {
                    new Claim(JwtRegisteredClaimNames.Email, email),
                    new Claim("stamp", stamp),
                    //new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()), //ID do token
                    new(JwtRegisteredClaimNames.Nbf, ConverterParaDataUnix(DateTime.UtcNow)
                        .ToString()), // Não é válido antes de...
                    new Claim(JwtRegisteredClaimNames.Iat, ConverterParaDataUnix(DateTime.UtcNow).ToString(),
                        ClaimValueTypes.Integer64), // Quando foi emitido
                });

            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.UTF8.GetBytes(_appSettings.Secret);
            var token = tokenHandler.CreateToken(new SecurityTokenDescriptor
            {
                Issuer = _appSettings.Emissor,
                Audience = "password-reset",
                Subject = subject,
                Expires = DateTime.UtcNow.AddMinutes(20),
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key),
                    SecurityAlgorithms.HmacSha256Signature)
            });

            var encodedToken = tokenHandler.WriteToken(token);
            return encodedToken;
        }

        public string GerarSenhaAleatoria() =>
            Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(16));
    }
}
