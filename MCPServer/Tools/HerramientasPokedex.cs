using System.ComponentModel;
using System.Text;
using ModelContextProtocol.Server;
using Modelo.Entidades;
using Modelo.Utilidades;
using Repositorio;

namespace MCPServer.Tools
{
    /*
     Herramientas (tools) que el servidor MCP expone al cliente.
     Cada metodo con [McpServerTool] se publica con su nombre y su descripcion,
     y el cliente (enrutador por reglas o LLM) decide cual llamar.
     Los datos se sacan del repositorio a traves de la interfaz, igual que la API.
    */
    [McpServerToolType]
    public class HerramientasPokedex
    {
        private readonly SelectorRepositorio _selector;

        public HerramientasPokedex(SelectorRepositorio selector)
        {
            _selector = selector;
        }

        private Task<List<Pokemon>> Todos() => _selector.Pokemon.ObtenerTodosAsync();

        [McpServerTool(Name = "contar_pokemon"), Description("Cuenta cuantos Pokemon hay. Se puede filtrar por tipo (fuego, agua...) y por legendarios.")]
        public async Task<string> ContarPokemon(
            [Description("Tipo en español o ingles, opcional")] string? tipo = null,
            [Description("true para contar solo legendarios")] bool soloLegendarios = false)
        {
            var lista = await Todos();
            string? tipoDs = Traductor.TipoDataset(tipo);
            var consulta = lista.AsEnumerable();
            if (tipoDs != null) consulta = consulta.Where(p => p.Tipo1 == tipoDs || p.Tipo2 == tipoDs);
            if (soloLegendarios) consulta = consulta.Where(p => p.Legendario);

            int n = consulta.Count();
            string texto = tipoDs != null ? $" de tipo {Traductor.TipoEspanol(tipoDs)}" : "";
            string leg = soloLegendarios ? " legendarios" : "";
            return $"Hay {n} Pokemon{leg}{texto} en la Pokedex.";
        }

        [McpServerTool(Name = "top_pokemon"), Description("Devuelve los Pokemon con mas (o menos) de una estadistica: ataque, defensa, ps, velocidad, total, ataque especial o defensa especial.")]
        public async Task<string> TopPokemon(
            [Description("Estadistica: ataque, defensa, ps, velocidad, total, ataque especial, defensa especial")] string estadistica,
            [Description("Cuantos Pokemon devolver (por defecto 5)")] int cantidad = 5,
            [Description("'mayor' para los que mas tienen, 'menor' para los que menos")] string orden = "mayor",
            [Description("Tipo para filtrar, opcional")] string? tipo = null)
        {
            string? est = Traductor.NormalizarEstadistica(estadistica);
            if (est == null) return $"No conozco la estadistica '{estadistica}'. Usa: {string.Join(", ", Traductor.Estadisticas.Keys)}.";
            var selector = Traductor.Estadisticas[est];
            cantidad = Math.Clamp(cantidad, 1, 20);

            var lista = await Todos();
            string? tipoDs = Traductor.TipoDataset(tipo);
            var consulta = lista.AsEnumerable();
            if (tipoDs != null) consulta = consulta.Where(p => p.Tipo1 == tipoDs || p.Tipo2 == tipoDs);

            bool menor = Traductor.QuitarTildes(orden).StartsWith("men");
            var top = (menor ? consulta.OrderBy(selector) : consulta.OrderByDescending(selector))
                      .Take(cantidad).ToList();
            if (top.Count == 0) return "No hay Pokemon con esos filtros.";

            var sb = new StringBuilder();
            string textoTipo = tipoDs != null ? $" de tipo {Traductor.TipoEspanol(tipoDs)}" : "";
            sb.AppendLine($"Pokemon{textoTipo} con {(menor ? "menos" : "mas")} {est}:");
            int i = 1;
            foreach (var p in top) sb.AppendLine($"{i++}. {p.Nombre} ({est}: {selector(p)})");
            return sb.ToString().TrimEnd();
        }

        [McpServerTool(Name = "buscar_pokemon"), Description("Busca un Pokemon por su nombre (o parte del nombre) y devuelve sus datos.")]
        public async Task<string> BuscarPokemon([Description("Nombre del Pokemon")] string nombre)
        {
            var lista = await Todos();
            var encontrados = lista
                .Where(p => p.Nombre.Contains(nombre.Trim(), StringComparison.OrdinalIgnoreCase))
                .Take(5).ToList();
            if (encontrados.Count == 0) return $"No he encontrado ningun Pokemon que se llame '{nombre}'.";
            return string.Join(Environment.NewLine, encontrados.Select(p => p.ToString()));
        }

        [McpServerTool(Name = "listar_por_tipo"), Description("Lista Pokemon de un tipo (fuego, agua, planta, electrico, dragon...).")]
        public async Task<string> ListarPorTipo(
            [Description("Tipo en español o ingles")] string tipo,
            [Description("Cuantos mostrar (por defecto 10)")] int cantidad = 10)
        {
            string? tipoDs = Traductor.TipoDataset(tipo);
            if (tipoDs == null) return $"El tipo '{tipo}' no existe. Tipos: {string.Join(", ", Traductor.Tipos.Keys)}.";
            var lista = (await Todos()).Where(p => p.Tipo1 == tipoDs || p.Tipo2 == tipoDs).ToList();
            var nombres = lista.Take(Math.Clamp(cantidad, 1, 50)).Select(p => p.Nombre);
            return $"Hay {lista.Count} Pokemon de tipo {Traductor.TipoEspanol(tipoDs)}. Algunos: {string.Join(", ", nombres)}.";
        }

        [McpServerTool(Name = "media_estadistica"), Description("Calcula la media de una estadistica, de todos los Pokemon o de un tipo.")]
        public async Task<string> MediaEstadistica(
            [Description("Estadistica: ataque, defensa, ps, velocidad, total...")] string estadistica,
            [Description("Tipo para filtrar, opcional")] string? tipo = null)
        {
            string? est = Traductor.NormalizarEstadistica(estadistica);
            if (est == null) return $"No conozco la estadistica '{estadistica}'.";
            var lista = await Todos();
            string? tipoDs = Traductor.TipoDataset(tipo);
            var consulta = tipoDs == null ? lista : lista.Where(p => p.Tipo1 == tipoDs || p.Tipo2 == tipoDs).ToList();
            if (consulta.Count == 0) return "No hay Pokemon con esos filtros.";
            double media = consulta.Average(Traductor.Estadisticas[est]);
            string textoTipo = tipoDs != null ? $" de los Pokemon de tipo {Traductor.TipoEspanol(tipoDs)}" : " de todos los Pokemon";
            return $"La media de {est}{textoTipo} es {media:F2} ({consulta.Count} Pokemon).";
        }

        [McpServerTool(Name = "listar_legendarios"), Description("Lista los Pokemon legendarios, opcionalmente de una generacion (1 a 6).")]
        public async Task<string> ListarLegendarios([Description("Generacion 1-6, opcional (0 = todas)")] int generacion = 0)
        {
            var lista = (await Todos()).Where(p => p.Legendario);
            if (generacion > 0) lista = lista.Where(p => p.Generacion == generacion);
            var nombres = lista.Select(p => p.Nombre).ToList();
            string gen = generacion > 0 ? $" de la generacion {generacion}" : "";
            return nombres.Count == 0
                ? $"No hay legendarios{gen}."
                : $"Hay {nombres.Count} legendarios{gen}: {string.Join(", ", nombres)}.";
        }

        [McpServerTool(Name = "comparar_pokemon"), Description("Compara las estadisticas de dos Pokemon por su nombre.")]
        public async Task<string> CompararPokemon(
            [Description("Nombre del primer Pokemon")] string nombre1,
            [Description("Nombre del segundo Pokemon")] string nombre2)
        {
            var lista = await Todos();
            var a = lista.FirstOrDefault(p => p.Nombre.Equals(nombre1.Trim(), StringComparison.OrdinalIgnoreCase))
                    ?? lista.FirstOrDefault(p => p.Nombre.Contains(nombre1.Trim(), StringComparison.OrdinalIgnoreCase));
            var b = lista.FirstOrDefault(p => p.Nombre.Equals(nombre2.Trim(), StringComparison.OrdinalIgnoreCase))
                    ?? lista.FirstOrDefault(p => p.Nombre.Contains(nombre2.Trim(), StringComparison.OrdinalIgnoreCase));
            if (a == null || b == null) return "No he encontrado alguno de los dos Pokemon.";

            var sb = new StringBuilder();
            sb.AppendLine($"{a.Nombre} vs {b.Nombre}:");
            foreach (var (nombre, f) in Traductor.Estadisticas.Where(e => e.Key != "vida"))
                sb.AppendLine($"- {nombre}: {f(a)} vs {f(b)}");
            string ganador = a.Total == b.Total ? "Empatan en total." : $"Gana {(a.Total > b.Total ? a.Nombre : b.Nombre)} por total de estadisticas.";
            sb.Append(ganador);
            return sb.ToString();
        }
    }
}
