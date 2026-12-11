using BackendController.Configuracion;
using BackendController.MCPClient.Enrutadores;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Modelo.DTOs;
using Repositorio;
using Repositorio.Configuracion;
using System.Text.Json;

namespace BackendController.MCPClient
{
    /*
     CLIENTE MCP
     Arranca el servidor MCP como un proceso hijo ("dotnet MCPServer.dll") y habla con el por STDIO.
     Cuando llega una pregunta en lenguaje natural:
       1. El enrutador elegido en el appsettings.json decide que herramienta llamar y con que argumentos.
       2. Se llama a esa herramienta del servidor MCP (CallToolAsync).
       3. Se devuelve el texto de la respuesta al cliente (consola, WPF o MAUI).
    */
    public class ClienteMcpService : IAsyncDisposable
    {
        private readonly McpOptions _opciones;
        private readonly PersistenciaOptions _persistencia;
        private readonly SelectorRepositorio _selector;
        private readonly IEnumerable<IEnrutador> _enrutadores;
        private readonly ILogger<ClienteMcpService> _logger;
        private readonly SemaphoreSlim _semaforo = new(1, 1);

        private McpClient? _cliente;
        private IList<McpClientTool> _herramientas = new List<McpClientTool>();
        private string _modoServidor = "";

        public ClienteMcpService(IOptions<McpOptions> opciones, IOptions<PersistenciaOptions> persistencia,
            SelectorRepositorio selector, IEnumerable<IEnrutador> enrutadores, ILogger<ClienteMcpService> logger)
        {
            _opciones = opciones.Value;
            _persistencia = persistencia.Value;
            _selector = selector;
            _enrutadores = enrutadores;
            _logger = logger;
        }

        // Arranca (o rearranca si ha cambiado el modo de persistencia) el servidor MCP
        private async Task<McpClient> ConectarAsync()
        {
            if (_cliente != null && _modoServidor == _selector.ModoActual) return _cliente;

            if (_cliente != null) await _cliente.DisposeAsync();

            string ruta = Path.GetFullPath(_opciones.RutaServidor);
            if (!File.Exists(ruta))
                throw new FileNotFoundException($"No se encuentra el servidor MCP en {ruta}. Compila el proyecto MCPServer.");

            _logger.LogInformation("Lanzando servidor MCP por stdio ({Ruta}) en modo {Modo}", ruta, _selector.ModoActual);

            var transporte = new StdioClientTransport(new StdioClientTransportOptions
            {
                Name = "MCPServer",
                Command = "dotnet",
                Arguments = new[] { ruta },
                // Le paso la misma configuracion de datos que esta usando la API
                EnvironmentVariables = new Dictionary<string, string?>
                {
                    ["Persistencia__Modo"] = _selector.ModoActual,
                    ["Persistencia__CadenaConexion"] = _persistencia.CadenaConexion,
                    ["Persistencia__RutaDataSet"] = Path.GetFullPath(_persistencia.RutaDataSet)
                }
            });

            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
            _cliente = await McpClient.CreateAsync(transporte, cancellationToken: timeout.Token);
            _herramientas = await _cliente.ListToolsAsync();
            _modoServidor = _selector.ModoActual;
            _logger.LogInformation("Servidor MCP conectado. Herramientas: {Tools}", string.Join(", ", _herramientas.Select(t => t.Name)));
            return _cliente;
        }

        public async Task<List<string>> ListarHerramientasAsync()
        {
            await _semaforo.WaitAsync();
            try
            {
                await ConectarAsync();
                return _herramientas.Select(t => $"{t.Name}: {t.Description}").ToList();
            }
            finally { _semaforo.Release(); }
        }

        public async Task<RespuestaMcpDto> ConsultarAsync(string pregunta)
        {
            await _semaforo.WaitAsync();
            try
            {
                var cliente = await ConectarAsync();

                // El enrutador se elige con la clave "Mcp:Enrutador" del appsettings.json
                var enrutador = _enrutadores.FirstOrDefault(e => e.Nombre.Equals(_opciones.Enrutador, StringComparison.OrdinalIgnoreCase))
                                ?? _enrutadores.First();

                var llamada = await enrutador.EnrutarAsync(pregunta, _herramientas);
                if (llamada == null)
                {
                    return new RespuestaMcpDto
                    {
                        Enrutador = enrutador.Nombre,
                        Respuesta = "No he entendido la pregunta. Prueba con: \"¿cuántos pokémon de tipo fuego hay?\", " +
                                    "\"top 5 con más ataque\", \"busca Pikachu\", \"media de velocidad de los dragón\" o \"compara Charizard y Blastoise\"."
                    };
                }

                _logger.LogInformation("[{Router}] {Pregunta} -> {Tool} {Args}", llamada.Enrutador, pregunta, llamada.Herramienta,
                    JsonSerializer.Serialize(llamada.Argumentos));

                CallToolResult resultado = await cliente.CallToolAsync(llamada.Herramienta, llamada.Argumentos);
                string texto = string.Join(Environment.NewLine,
                    resultado.Content.OfType<TextContentBlock>().Select(b => b.Text));

                return new RespuestaMcpDto
                {
                    Respuesta = texto,
                    Enrutador = llamada.Enrutador,
                    Herramienta = llamada.Herramienta,
                    Argumentos = JsonSerializer.Serialize(llamada.Argumentos)
                };
            }
            finally { _semaforo.Release(); }
        }

        public async ValueTask DisposeAsync()
        {
            if (_cliente != null) await _cliente.DisposeAsync();
        }
    }
}
