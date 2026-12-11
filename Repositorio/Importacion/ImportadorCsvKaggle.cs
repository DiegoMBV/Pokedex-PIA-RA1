using System.Globalization;
using Modelo.Entidades;

namespace Repositorio.Importacion
{
    /*
     Lee el CSV del dataset de Kaggle "Pokemon with stats" (abcsds/pokemon).
     Columnas: #,Name,Type 1,Type 2,Total,HP,Attack,Defense,Sp. Atk,Sp. Def,Speed,Generation,Legendary
    */
    public static class ImportadorCsvKaggle
    {
        public static async Task<List<Pokemon>> LeerAsync(string rutaCsv)
        {
            if (!File.Exists(rutaCsv))
                throw new FileNotFoundException($"No se encuentra el CSV de Kaggle en {Path.GetFullPath(rutaCsv)}");

            string[] lineas = await File.ReadAllLinesAsync(rutaCsv);

            // Me salto la cabecera y las lineas vacias, y convierto cada linea con LINQ
            return lineas
                .Skip(1)
                .Where(l => !string.IsNullOrWhiteSpace(l))
                .Select(SepararCampos)
                .Where(c => c.Length >= 13)
                .Select(c => new Pokemon
                {
                    Numero = int.Parse(c[0]),
                    Nombre = LimpiarNombre(c[1]),
                    Tipo1 = c[2],
                    Tipo2 = string.IsNullOrWhiteSpace(c[3]) ? null : c[3],
                    Total = int.Parse(c[4]),
                    PS = int.Parse(c[5]),
                    Ataque = int.Parse(c[6]),
                    Defensa = int.Parse(c[7]),
                    AtaqueEspecial = int.Parse(c[8]),
                    DefensaEspecial = int.Parse(c[9]),
                    Velocidad = int.Parse(c[10]),
                    Generacion = int.Parse(c[11]),
                    Legendario = bool.Parse(c[12])
                })
                .ToList();
        }

        // Separa por comas respetando los campos entre comillas
        private static string[] SepararCampos(string linea)
        {
            var campos = new List<string>();
            bool entreComillas = false;
            var actual = new System.Text.StringBuilder();
            foreach (char ch in linea)
            {
                if (ch == '"') entreComillas = !entreComillas;
                else if (ch == ',' && !entreComillas) { campos.Add(actual.ToString().Trim()); actual.Clear(); }
                else actual.Append(ch);
            }
            campos.Add(actual.ToString().Trim());
            return campos.ToArray();
        }

        /*
         En el dataset las formas especiales vienen pegadas al nombre base:
           "VenusaurMega Venusaur" -> "Mega Venusaur"
           "DeoxysNormal Forme"    -> "Deoxys Normal Forme"
        */
        private static string LimpiarNombre(string nombre)
        {
            for (int i = 1; i < nombre.Length; i++)
            {
                if (char.IsUpper(nombre[i]) && char.IsLower(nombre[i - 1]))
                {
                    string baseNombre = nombre[..i];
                    string resto = nombre[i..];
                    return resto.Contains(baseNombre) ? resto : $"{baseNombre} {resto}";
                }
            }
            return nombre;
        }
    }
}
