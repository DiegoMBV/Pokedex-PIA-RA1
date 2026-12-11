using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Modelo.DTOs;
using Modelo.Entidades;

namespace ClienteApi
{
    /*
     Cliente HTTP comun para los tres frontends (consola, WPF y MAUI).
     Todas las llamadas son asincronas (async/await) para no bloquear la interfaz.
     Despues del login guarda el token JWT en memoria (la "cache" del esquema del enunciado)
     y lo manda en la cabecera Authorization: Bearer de cada peticion.
    */
    public class ApiCliente
    {
        private readonly HttpClient _http;

        public string? Token { get; private set; }
        public DateTime? Expira { get; private set; }
        public string? Usuario { get; private set; }

        public bool Autenticado => Token != null && Expira > DateTime.UtcNow;

        public ApiCliente(string urlBase)
        {
            _http = new HttpClient { BaseAddress = new Uri(urlBase.TrimEnd('/') + "/"), Timeout = TimeSpan.FromMinutes(3) };
        }

        // ---------- Autenticacion ----------
        public Task LoginAsync(string usuario, string password) => Autenticar("api/auth/login", usuario, password);
        public Task RegistrarAsync(string usuario, string password) => Autenticar("api/auth/registro", usuario, password);

        private async Task Autenticar(string ruta, string usuario, string password)
        {
            var respuesta = await _http.PostAsJsonAsync(ruta, new CredencialesDto { Usuario = usuario, Password = password });
            await ComprobarAsync(respuesta);
            var token = await respuesta.Content.ReadFromJsonAsync<TokenDto>()
                        ?? throw new ApiException("La API no ha devuelto el token.");
            Token = token.Token;
            Expira = token.Expira;
            Usuario = token.Usuario;
            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token);
        }

        public void CerrarSesion()
        {
            Token = null;
            Expira = null;
            Usuario = null;
            _http.DefaultRequestHeaders.Authorization = null;
        }

        // ---------- CRUD Pokemon ----------
        public async Task<List<Pokemon>> ObtenerPokemonAsync(string? buscar = null, string? tipo = null)
        {
            string url = "api/pokemon";
            var parametros = new List<string>();
            if (!string.IsNullOrWhiteSpace(buscar)) parametros.Add($"buscar={Uri.EscapeDataString(buscar)}");
            if (!string.IsNullOrWhiteSpace(tipo)) parametros.Add($"tipo={Uri.EscapeDataString(tipo)}");
            if (parametros.Count > 0) url += "?" + string.Join("&", parametros);
            return await GetAsync<List<Pokemon>>(url) ?? new();
        }

        // Pagina de resultados (para la carga diferida / lazy loading de MAUI)
        public async Task<(List<Pokemon> datos, int total)> ObtenerPaginaAsync(int pagina, int tamano, string? buscar = null)
        {
            string url = $"api/pokemon?pagina={pagina}&tamano={tamano}";
            if (!string.IsNullOrWhiteSpace(buscar)) url += $"&buscar={Uri.EscapeDataString(buscar)}";
            var respuesta = await _http.GetAsync(url);
            await ComprobarAsync(respuesta);
            int total = respuesta.Headers.TryGetValues("X-Total-Count", out var v) ? int.Parse(v.First()) : 0;
            var datos = await respuesta.Content.ReadFromJsonAsync<List<Pokemon>>() ?? new();
            return (datos, total);
        }

        public Task<Pokemon?> ObtenerPokemonAsync(int id) => GetAsync<Pokemon>($"api/pokemon/{id}");

        public async Task<List<string>> ObtenerTiposAsync() => await GetAsync<List<string>>("api/pokemon/tipos") ?? new();

        public async Task<Pokemon> CrearPokemonAsync(Pokemon pokemon)
        {
            var respuesta = await _http.PostAsJsonAsync("api/pokemon", pokemon);
            await ComprobarAsync(respuesta);
            return (await respuesta.Content.ReadFromJsonAsync<Pokemon>())!;
        }

        public async Task ActualizarPokemonAsync(Pokemon pokemon)
        {
            var respuesta = await _http.PutAsJsonAsync($"api/pokemon/{pokemon.Id}", pokemon);
            await ComprobarAsync(respuesta);
        }

        public async Task EliminarPokemonAsync(int id)
        {
            var respuesta = await _http.DeleteAsync($"api/pokemon/{id}");
            await ComprobarAsync(respuesta);
        }

        // ---------- Configuracion e importacion ----------
        public async Task<EstadoSistemaDto> ObtenerEstadoAsync() => (await GetAsync<EstadoSistemaDto>("api/configuracion/estado"))!;

        public async Task<EstadoSistemaDto> CambiarPersistenciaAsync(string modo)
        {
            var respuesta = await _http.PutAsync($"api/configuracion/persistencia/{modo}", null);
            await ComprobarAsync(respuesta);
            return (await respuesta.Content.ReadFromJsonAsync<EstadoSistemaDto>())!;
        }

        // destino: "Desconectado" (DataSet en memoria) o "Conectado" (MySQL)
        public async Task<ResultadoImportacionDto> ImportarKaggleAsync(string destino)
        {
            var respuesta = await _http.PostAsync($"api/configuracion/importar/{destino}", null);
            await ComprobarAsync(respuesta);
            return (await respuesta.Content.ReadFromJsonAsync<ResultadoImportacionDto>())!;
        }

        // ---------- Chatbot MCP ----------
        public async Task<RespuestaMcpDto> PreguntarAsync(string pregunta)
        {
            var respuesta = await _http.PostAsJsonAsync("api/mcp/consulta", new ConsultaMcpDto { Pregunta = pregunta });
            if (respuesta.StatusCode == HttpStatusCode.InternalServerError)
                return await respuesta.Content.ReadFromJsonAsync<RespuestaMcpDto>() ?? new RespuestaMcpDto { Respuesta = "Error en el servidor" };
            await ComprobarAsync(respuesta);
            return (await respuesta.Content.ReadFromJsonAsync<RespuestaMcpDto>())!;
        }

        // ---------- Utilidades ----------
        private async Task<T?> GetAsync<T>(string url)
        {
            var respuesta = await _http.GetAsync(url);
            if (respuesta.StatusCode == HttpStatusCode.NotFound) return default;
            await ComprobarAsync(respuesta);
            return await respuesta.Content.ReadFromJsonAsync<T>();
        }

        private static async Task ComprobarAsync(HttpResponseMessage respuesta)
        {
            if (respuesta.IsSuccessStatusCode) return;
            string cuerpo = await respuesta.Content.ReadAsStringAsync();
            string mensaje = respuesta.StatusCode switch
            {
                HttpStatusCode.Unauthorized => string.IsNullOrWhiteSpace(cuerpo) ? "No autorizado: haz login (o el token ha caducado)." : cuerpo,
                _ => string.IsNullOrWhiteSpace(cuerpo) ? $"Error {(int)respuesta.StatusCode}" : cuerpo
            };
            throw new ApiException(mensaje.Trim('"'), respuesta.StatusCode);
        }
    }

    public class ApiException : Exception
    {
        public HttpStatusCode? Codigo { get; }
        public ApiException(string mensaje, HttpStatusCode? codigo = null) : base(mensaje) { Codigo = codigo; }
    }
}
