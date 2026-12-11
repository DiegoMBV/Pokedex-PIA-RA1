using ModelContextProtocol.Client;

namespace BackendController.MCPClient.Enrutadores
{
    // Resultado de enrutar una pregunta: que herramienta del servidor MCP llamar y con que argumentos
    public class LlamadaHerramienta
    {
        public string Herramienta { get; set; } = "";
        public Dictionary<string, object?> Argumentos { get; set; } = new();
        public string Enrutador { get; set; } = "";
    }

    // Cada mecanismo de enrutamiento implementa esta interfaz (reglas, LLM, hibrido...)
    public interface IEnrutador
    {
        string Nombre { get; }
        Task<LlamadaHerramienta?> EnrutarAsync(string pregunta, IList<McpClientTool> herramientas);
    }
}
