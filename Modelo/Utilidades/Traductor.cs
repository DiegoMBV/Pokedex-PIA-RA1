using System.Globalization;
using System.Text;
using Modelo.Entidades;

namespace Modelo.Utilidades
{
    // El dataset de Kaggle esta en ingles; aqui se traducen tipos y estadisticas para poder preguntar en español
    public static class Traductor
    {
        public static readonly Dictionary<string, string> Tipos = new()
        {
            ["fuego"] = "Fire", ["agua"] = "Water", ["planta"] = "Grass", ["electrico"] = "Electric",
            ["psiquico"] = "Psychic", ["hielo"] = "Ice", ["dragon"] = "Dragon", ["siniestro"] = "Dark",
            ["hada"] = "Fairy", ["normal"] = "Normal", ["lucha"] = "Fighting", ["volador"] = "Flying",
            ["veneno"] = "Poison", ["tierra"] = "Ground", ["roca"] = "Rock", ["bicho"] = "Bug",
            ["fantasma"] = "Ghost", ["acero"] = "Steel"
        };

        // Nombre de la estadistica en español -> funcion que la saca del Pokemon
        public static readonly Dictionary<string, Func<Pokemon, int>> Estadisticas = new()
        {
            ["ataque especial"] = p => p.AtaqueEspecial,
            ["defensa especial"] = p => p.DefensaEspecial,
            ["ataque"] = p => p.Ataque,
            ["defensa"] = p => p.Defensa,
            ["velocidad"] = p => p.Velocidad,
            ["ps"] = p => p.PS,
            ["vida"] = p => p.PS,
            ["total"] = p => p.Total,
        };

        public static string QuitarTildes(string texto)
        {
            var normal = texto.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (char c in normal)
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
            return sb.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant();
        }

        // Acepta el tipo en español o en ingles y devuelve el del dataset (en ingles)
        public static string? TipoDataset(string? tipo)
        {
            if (string.IsNullOrWhiteSpace(tipo)) return null;
            string t = QuitarTildes(tipo.Trim());
            if (Tipos.TryGetValue(t, out var ingles)) return ingles;
            var directo = Tipos.Values.FirstOrDefault(v => v.Equals(t, StringComparison.OrdinalIgnoreCase));
            return directo;
        }

        public static string TipoEspanol(string tipoIngles) =>
            Tipos.FirstOrDefault(kv => kv.Value.Equals(tipoIngles, StringComparison.OrdinalIgnoreCase)).Key ?? tipoIngles;

        public static string? NormalizarEstadistica(string? estadistica)
        {
            if (string.IsNullOrWhiteSpace(estadistica)) return null;
            string e = QuitarTildes(estadistica.Trim());
            if (e is "hp" or "salud") e = "ps";
            if (e is "attack") e = "ataque";
            if (e is "defense") e = "defensa";
            if (e is "speed") e = "velocidad";
            if (e is "sp. atk" or "ataque esp") e = "ataque especial";
            if (e is "sp. def" or "defensa esp") e = "defensa especial";
            return Estadisticas.ContainsKey(e) ? e : null;
        }
    }
}
