using System.ComponentModel;
using ModelContextProtocol.Server;
using Modelo.Utilidades;
using Repositorio;

namespace MCPServer.Resources
{
    // Recursos (resources) de solo lectura que el servidor MCP ofrece al cliente
    [McpServerResourceType]
    public class RecursosPokedex
    {
        private readonly SelectorRepositorio _selector;

        public RecursosPokedex(SelectorRepositorio selector)
        {
            _selector = selector;
        }

        [McpServerResource(UriTemplate = "pokedex://tipos", Name = "tipos"), Description("Lista de tipos de Pokemon en español y su nombre en el dataset")]
        public static string Tipos() =>
            string.Join(Environment.NewLine, Traductor.Tipos.Select(t => $"{t.Key} = {t.Value}"));

        [McpServerResource(UriTemplate = "pokedex://resumen", Name = "resumen"), Description("Resumen de la Pokedex: total, legendarios y Pokemon por generacion")]
        public async Task<string> Resumen()
        {
            var lista = await _selector.Pokemon.ObtenerTodosAsync();
            var porGeneracion = lista.GroupBy(p => p.Generacion).OrderBy(g => g.Key)
                .Select(g => $"Generacion {g.Key}: {g.Count()}");
            return $"Persistencia: {_selector.ModoActual}{Environment.NewLine}" +
                   $"Total: {lista.Count}{Environment.NewLine}" +
                   $"Legendarios: {lista.Count(p => p.Legendario)}{Environment.NewLine}" +
                   string.Join(Environment.NewLine, porGeneracion);
        }
    }
}
