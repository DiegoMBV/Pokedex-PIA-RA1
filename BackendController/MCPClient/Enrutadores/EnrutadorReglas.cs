using System.Text.RegularExpressions;
using ModelContextProtocol.Client;
using Modelo.Utilidades;

namespace BackendController.MCPClient.Enrutadores
{
    /*
     ENRUTADOR BASADO EN REGLAS
     Mira la pregunta con reglas escritas a mano (palabras clave y expresiones regulares).
     Si alguna regla encaja, sabe directamente que herramienta llamar sin usar la IA.
     Si ninguna encaja devuelve null.
    */
    public class EnrutadorReglas : IEnrutador
    {
        public string Nombre => "Reglas";

        public Task<LlamadaHerramienta?> EnrutarAsync(string pregunta, IList<McpClientTool> herramientas)
            => Task.FromResult(Enrutar(pregunta));

        public LlamadaHerramienta? Enrutar(string pregunta)
        {
            string t = Traductor.QuitarTildes(pregunta);
            string? tipo = BuscarTipo(t);
            string? estadistica = BuscarEstadistica(t);
            int? numero = BuscarNumero(t);

            // 1) Comparar dos pokemon: "compara pikachu y raichu"
            var compara = Regex.Match(t, @"compar\w*\s+(?:a\s+)?(.+?)\s+(?:y|con|vs)\s+(.+?)[\?\.!]*$");
            if (compara.Success)
                return Crear("comparar_pokemon", new() { ["nombre1"] = compara.Groups[1].Value.Trim(), ["nombre2"] = compara.Groups[2].Value.Trim() });

            // 2) Contar: "cuantos pokemon de tipo fuego hay", "cuantos legendarios hay"
            if (Regex.IsMatch(t, @"\bcuant[oa]s\b|\bnumero de\b|\bcontar\b"))
                return Crear("contar_pokemon", new() { ["tipo"] = tipo, ["soloLegendarios"] = t.Contains("legendari") });

            // 3) Media: "media de ataque de los dragon"
            if (estadistica != null && Regex.IsMatch(t, @"\bmedia\b|\bpromedio\b"))
                return Crear("media_estadistica", new() { ["estadistica"] = estadistica, ["tipo"] = tipo });

            // 4) Ranking: "el que mas ataque tiene", "top 5 mas rapidos", "menos defensa"
            if (estadistica != null && Regex.IsMatch(t, @"\bmas\b|\bmayor\b|\bmejor(es)?\b|\btop\b|\bmenos\b|\bmenor\b|\bpeor(es)?\b|\bmax"))
            {
                // "el mas lento" o "el mas debil" es pedir el valor MAS BAJO
                bool menos = Regex.IsMatch(t, @"\bmenos\b|\bmenor\b|\bpeor(es)?\b|\blent|\bdebil");
                int cantidad = numero ?? (Regex.IsMatch(t, @"\bel\b|\bla\b|\bcual\b|\bquien\b") ? 1 : 5);
                return Crear("top_pokemon", new() { ["estadistica"] = estadistica, ["cantidad"] = cantidad, ["orden"] = menos ? "menor" : "mayor", ["tipo"] = tipo });
            }

            // 5) Legendarios: "dime los legendarios de la generacion 1"
            if (t.Contains("legendari"))
                return Crear("listar_legendarios", new() { ["generacion"] = BuscarGeneracion(t) ?? 0 });

            // 6) Listar un tipo: "pokemon de tipo agua", "lista los de fuego"
            if (tipo != null && Regex.IsMatch(t, @"\btipo\b|\blista\w*\b|\bdime\b|\bmuestra\w*\b|\bque pokemon\b"))
                return Crear("listar_por_tipo", new() { ["tipo"] = tipo, ["cantidad"] = numero ?? 10 });

            // 7) Buscar uno: "busca pikachu", "informacion de charizard", "datos de mewtwo"
            var busca = Regex.Match(t, @"(?:busca\w*|info\w*|datos|estadisticas|stats|quien es|dime sobre|ficha)\s+(?:de\s+|del\s+|sobre\s+|a\s+)?(?:el\s+|la\s+)?(?:pokemon\s+)?([a-z0-9\.\-' ]+?)[\?\.!]*$");
            if (busca.Success && busca.Groups[1].Value.Trim().Length > 1)
                return Crear("buscar_pokemon", new() { ["nombre"] = busca.Groups[1].Value.Trim() });

            return null;
        }

        private LlamadaHerramienta Crear(string herramienta, Dictionary<string, object?> args) => new()
        {
            Herramienta = herramienta,
            // quito los argumentos vacios para que el servidor use sus valores por defecto
            Argumentos = args.Where(a => a.Value != null).ToDictionary(a => a.Key, a => a.Value),
            Enrutador = Nombre
        };

        private static string? BuscarTipo(string t)
        {
            foreach (var tipo in Traductor.Tipos.Keys)
                if (Regex.IsMatch(t, $@"\b{tipo}s?\b")) return tipo;
            foreach (var ingles in Traductor.Tipos.Values)
                if (Regex.IsMatch(t, $@"\b{ingles.ToLowerInvariant()}\b")) return ingles;
            return null;
        }

        private static string? BuscarEstadistica(string t)
        {
            if (t.Contains("ataque especial") || t.Contains("at. esp")) return "ataque especial";
            if (t.Contains("defensa especial") || t.Contains("def. esp")) return "defensa especial";
            if (Regex.IsMatch(t, @"\bataque\b|\bfuerza de ataque\b|\batacan\b")) return "ataque";
            if (Regex.IsMatch(t, @"\bdefensa\b|\bresistente")) return "defensa";
            if (Regex.IsMatch(t, @"\bvelocidad\b|\brapid|\blent")) return "velocidad";
            if (Regex.IsMatch(t, @"\bps\b|\bvida\b|\bsalud\b|\bhp\b")) return "ps";
            if (Regex.IsMatch(t, @"\btotal\b|\bfuerte|\bpoderos|\bdebil")) return "total";
            return null;
        }

        private static int? BuscarNumero(string t)
        {
            var m = Regex.Match(t, @"\b(\d{1,2})\b");
            if (m.Success && !Regex.IsMatch(t, $@"generacion\s+{m.Groups[1].Value}")) return int.Parse(m.Groups[1].Value);
            return null;
        }

        private static int? BuscarGeneracion(string t)
        {
            var m = Regex.Match(t, @"generacion\s+(\d)");
            return m.Success ? int.Parse(m.Groups[1].Value) : null;
        }
    }
}
