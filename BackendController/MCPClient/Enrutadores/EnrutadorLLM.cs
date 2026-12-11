using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using BackendController.Configuracion;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Client;

namespace BackendController.MCPClient.Enrutadores
{
    /*
     ENRUTADOR BASADO EN UN LLM
     Le pasa al modelo de lenguaje (Ollama con qwen2.5 en local) la lista de herramientas
     del servidor MCP con su descripcion y sus parametros, y le pide que devuelva SOLO un JSON:
         {"name": "<herramienta>", "arguments": { ... }}
     Usa la API compatible con OpenAI (/v1/chat/completions), igual que el ejemplo de clase con LM Studio.
    */
    public class EnrutadorLLM : IEnrutador
    {
        private readonly McpOptions _opciones;
        private readonly HttpClient _http;
        private readonly ILogger<EnrutadorLLM> _logger;

        public string Nombre => "LLM";

        public EnrutadorLLM(IOptions<McpOptions> opciones, HttpClient http, ILogger<EnrutadorLLM> logger)
        {
            _opciones = opciones.Value;
            _http = http;
            _http.Timeout = TimeSpan.FromSeconds(120);
            _logger = logger;
        }

        public async Task<LlamadaHerramienta?> EnrutarAsync(string pregunta, IList<McpClientTool> herramientas)
        {
            // Descripcion de las herramientas sacada del propio servidor MCP (nombre, descripcion y esquema JSON)
            var listado = new StringBuilder();
            foreach (var h in herramientas)
                listado.AppendLine($"- {h.Name}: {h.Description}. Parametros: {h.JsonSchema.GetRawText()}");

            string sistema =
$@"Eres el enrutador de herramientas de una Pokedex (dataset de Kaggle con 800 Pokemon, en ingles).
Tu trabajo es elegir UNA herramienta y sus argumentos para responder a la pregunta del usuario.
Devuelve EXCLUSIVAMENTE un JSON con esta forma exacta, sin texto extra:
{{""name"": ""<nombre_herramienta>"", ""arguments"": {{ ... }}}}

Herramientas disponibles:
{listado}
Notas:
- Los tipos se pueden pasar en español (fuego, agua, planta, electrico, dragon, psiquico...).
- Las estadisticas son: ataque, defensa, ps, velocidad, total, ataque especial, defensa especial.
- 'mas rapido' es velocidad, 'mas fuerte' es total, 'mas vida' es ps.

Ejemplos:
Usuario: cual es el pokemon mas rapido de todos
Respuesta: {{""name"": ""top_pokemon"", ""arguments"": {{""estadistica"": ""velocidad"", ""cantidad"": 1}}}}
Usuario: enseñame algun pokemon de agua
Respuesta: {{""name"": ""listar_por_tipo"", ""arguments"": {{""tipo"": ""agua"", ""cantidad"": 10}}}}
Usuario: que tal es gengar
Respuesta: {{""name"": ""buscar_pokemon"", ""arguments"": {{""nombre"": ""Gengar""}}}}";

            var cuerpo = new
            {
                model = _opciones.LlmModelo,
                temperature = 0,
                response_format = new { type = "json_object" },
                messages = new object[]
                {
                    new { role = "system", content = sistema },
                    new { role = "user", content = pregunta }
                }
            };

            try
            {
                using var peticion = new HttpRequestMessage(HttpMethod.Post, _opciones.LlmUrl)
                {
                    Content = new StringContent(JsonSerializer.Serialize(cuerpo), Encoding.UTF8, "application/json")
                };
                if (!string.IsNullOrWhiteSpace(_opciones.LlmApiKey))
                    peticion.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _opciones.LlmApiKey);

                using var respuesta = await _http.SendAsync(peticion);
                string json = await respuesta.Content.ReadAsStringAsync();
                if (!respuesta.IsSuccessStatusCode)
                {
                    _logger.LogWarning("El LLM ha devuelto {Codigo}: {Cuerpo}", (int)respuesta.StatusCode, json);
                    return null;
                }

                using var doc = JsonDocument.Parse(json);
                string contenido = doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString() ?? "";
                return Interpretar(contenido, herramientas);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException)
            {
                _logger.LogWarning("No se pudo usar el LLM: {Mensaje}", ex.Message);
                return null;
            }
        }

        // Saca el JSON de la respuesta del modelo y comprueba que la herramienta existe
        private LlamadaHerramienta? Interpretar(string contenido, IList<McpClientTool> herramientas)
        {
            int inicio = contenido.IndexOf('{');
            int fin = contenido.LastIndexOf('}');
            if (inicio < 0 || fin <= inicio) return null;

            using var doc = JsonDocument.Parse(contenido[inicio..(fin + 1)]);
            var raiz = doc.RootElement;
            string? nombre = raiz.TryGetProperty("name", out var n) ? n.GetString() : null;
            if (string.IsNullOrWhiteSpace(nombre) || !herramientas.Any(h => h.Name == nombre)) return null;

            var argumentos = new Dictionary<string, object?>();
            if (raiz.TryGetProperty("arguments", out var a) && a.ValueKind == JsonValueKind.Object)
            {
                foreach (var p in a.EnumerateObject())
                {
                    argumentos[p.Name] = p.Value.ValueKind switch
                    {
                        JsonValueKind.Number => p.Value.TryGetInt32(out int i) ? i : p.Value.GetDouble(),
                        JsonValueKind.True => true,
                        JsonValueKind.False => false,
                        JsonValueKind.Null => null,
                        _ => p.Value.ToString()
                    };
                }
            }
            return new LlamadaHerramienta
            {
                Herramienta = nombre,
                Argumentos = argumentos.Where(x => x.Value != null).ToDictionary(x => x.Key, x => x.Value),
                Enrutador = Nombre
            };
        }
    }
}
