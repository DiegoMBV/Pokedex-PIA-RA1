using System.Diagnostics;
using BackendController.Configuracion;
using BackendController.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Modelo.DTOs;
using Repositorio;
using Repositorio.Configuracion;
using Repositorio.Importacion;

namespace BackendController.Controllers
{
    // Pantalla de configuracion: estado del sistema, cambio de persistencia e importacion del CSV de Kaggle
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ConfiguracionController : ControllerBase
    {
        private readonly SelectorRepositorio _selector;
        private readonly InicializadorDatos _inicializador;
        private readonly PersistenciaOptions _persistencia;
        private readonly McpOptions _mcp;
        private readonly ILogger<ConfiguracionController> _logger;

        public ConfiguracionController(SelectorRepositorio selector, InicializadorDatos inicializador,
            IOptions<PersistenciaOptions> persistencia, IOptions<McpOptions> mcp, ILogger<ConfiguracionController> logger)
        {
            _selector = selector;
            _inicializador = inicializador;
            _persistencia = persistencia.Value;
            _mcp = mcp.Value;
            _logger = logger;
        }

        [HttpGet("estado")]
        public async Task<ActionResult<EstadoSistemaDto>> Estado()
        {
            await _inicializador.PrepararAsync(_selector.ModoActual);
            return new EstadoSistemaDto
            {
                Persistencia = _selector.ModoActual,
                Enrutador = _mcp.Enrutador,
                TotalPokemon = await _selector.Pokemon.ContarAsync(),
                PersistenciasDisponibles = _selector.ModosDisponibles.ToList()
            };
        }

        // PUT api/configuracion/persistencia/Conectado  -> cambia en caliente el sistema de persistencia
        [HttpPut("persistencia/{modo}")]
        public async Task<ActionResult<EstadoSistemaDto>> CambiarPersistencia(string modo)
        {
            try
            {
                await _inicializador.PrepararAsync(_selector.Obtener(modo).Modo);
                _selector.CambiarModo(modo);
                _logger.LogInformation("Persistencia cambiada a {Modo}", _selector.ModoActual);
                return await Estado();
            }
            catch (InvalidOperationException ex) { return BadRequest(ex.Message); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "No se pudo cambiar a {Modo}", modo);
                return StatusCode(503, $"No se puede usar el modo {modo}: {ex.Message}");
            }
        }

        // POST api/configuracion/importar/Desconectado (o Conectado)
        // Lee el CSV de Kaggle y migra los registros a la persistencia indicada
        [HttpPost("importar/{destino}")]
        public async Task<ActionResult<ResultadoImportacionDto>> Importar(string destino)
        {
            var reloj = Stopwatch.StartNew();
            try
            {
                var repositorio = _selector.Obtener(destino);
                await _inicializador.PrepararAsync(repositorio.Modo);

                var pokemons = await ImportadorCsvKaggle.LeerAsync(_persistencia.RutaCsvKaggle);
                int importados = await repositorio.ImportarAsync(pokemons);
                reloj.Stop();

                _logger.LogInformation("Importados {N} Pokemon del CSV de Kaggle a {Destino} en {Ms} ms", importados, repositorio.Modo, reloj.ElapsedMilliseconds);
                return new ResultadoImportacionDto
                {
                    Destino = repositorio.Modo,
                    Leidos = pokemons.Count,
                    Importados = importados,
                    Segundos = Math.Round(reloj.Elapsed.TotalSeconds, 2)
                };
            }
            catch (InvalidOperationException ex) { return BadRequest(ex.Message); }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error importando a {Destino}", destino);
                return StatusCode(503, $"Error importando a {destino}: {ex.Message}");
            }
        }
    }
}
