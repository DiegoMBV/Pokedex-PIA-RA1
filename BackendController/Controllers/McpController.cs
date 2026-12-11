using BackendController.MCPClient;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Modelo.DTOs;

namespace BackendController.Controllers
{
    // CONTROLADOR MCP: recibe las preguntas en lenguaje natural del chatbot y se las pasa al cliente MCP
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class McpController : ControllerBase
    {
        private readonly ClienteMcpService _clienteMcp;
        private readonly ILogger<McpController> _logger;

        public McpController(ClienteMcpService clienteMcp, ILogger<McpController> logger)
        {
            _clienteMcp = clienteMcp;
            _logger = logger;
        }

        // POST api/mcp/consulta  { "pregunta": "¿qué pokémon tiene más ataque?" }
        [HttpPost("consulta")]
        public async Task<ActionResult<RespuestaMcpDto>> Consulta([FromBody] ConsultaMcpDto consulta)
        {
            if (string.IsNullOrWhiteSpace(consulta.Pregunta)) return BadRequest("La pregunta está vacía.");
            try
            {
                return await _clienteMcp.ConsultarAsync(consulta.Pregunta);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error en la consulta MCP");
                return StatusCode(500, new RespuestaMcpDto { Respuesta = $"Error en el servidor MCP: {ex.Message}", Enrutador = "Error" });
            }
        }

        // GET api/mcp/herramientas -> herramientas que publica el servidor MCP
        [HttpGet("herramientas")]
        public async Task<ActionResult<List<string>>> Herramientas() => await _clienteMcp.ListarHerramientasAsync();
    }
}
