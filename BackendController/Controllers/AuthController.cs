using BackendController.Services;
using Microsoft.AspNetCore.Mvc;
using Modelo.DTOs;
using Modelo.Entidades;
using Repositorio;
using Repositorio.Seguridad;

namespace BackendController.Controllers
{
    // CONTROLADOR LOGIN JWT: login y registro. Es el unico controlador que no pide token.
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly TokenService _tokenService;
        private readonly SelectorRepositorio _selector;
        private readonly InicializadorDatos _inicializador;
        private readonly ILogger<AuthController> _logger;

        public AuthController(TokenService tokenService, SelectorRepositorio selector,
            InicializadorDatos inicializador, ILogger<AuthController> logger)
        {
            _tokenService = tokenService;
            _selector = selector;
            _inicializador = inicializador;
            _logger = logger;
        }

        // POST api/auth/login  -> devuelve el token JWT y su fecha de caducidad
        [HttpPost("login")]
        public async Task<ActionResult<TokenDto>> Login([FromBody] CredencialesDto credenciales)
        {
            await _inicializador.PrepararAsync(_selector.ModoActual);
            var usuario = await _selector.Usuarios.ObtenerPorNombreAsync(credenciales.Usuario);

            if (usuario == null || !HashPassword.Verificar(credenciales.Password, usuario.PasswordHash))
            {
                _logger.LogWarning("Login fallido para {Usuario}", credenciales.Usuario);
                return Unauthorized("Usuario o contraseña incorrectos.");
            }

            var (token, expira) = _tokenService.GenerarToken(usuario.NombreUsuario);
            _logger.LogInformation("Login correcto de {Usuario}", usuario.NombreUsuario);
            return Ok(new TokenDto { Token = token, Expira = expira, Usuario = usuario.NombreUsuario });
        }

        // POST api/auth/registro -> crea un usuario nuevo y devuelve ya su token
        [HttpPost("registro")]
        public async Task<ActionResult<TokenDto>> Registro([FromBody] CredencialesDto credenciales)
        {
            if (string.IsNullOrWhiteSpace(credenciales.Usuario) || credenciales.Password.Length < 4)
                return BadRequest("El usuario es obligatorio y la contraseña debe tener al menos 4 caracteres.");

            await _inicializador.PrepararAsync(_selector.ModoActual);
            if (await _selector.Usuarios.ObtenerPorNombreAsync(credenciales.Usuario) != null)
                return Conflict("Ese usuario ya existe.");

            await _selector.Usuarios.CrearAsync(new Usuario
            {
                NombreUsuario = credenciales.Usuario.Trim(),
                PasswordHash = HashPassword.Crear(credenciales.Password)
            });

            var (token, expira) = _tokenService.GenerarToken(credenciales.Usuario.Trim());
            _logger.LogInformation("Usuario registrado: {Usuario}", credenciales.Usuario);
            return Ok(new TokenDto { Token = token, Expira = expira, Usuario = credenciales.Usuario.Trim() });
        }
    }
}
