using System.Text;
using ClienteApi;
using Microsoft.Extensions.Configuration;
using Modelo.Entidades;

namespace FrontendConsola
{
    // Opciones de la consola (patron Options a mano: seccion "Api" del appsettings.json)
    public class ApiOptions
    {
        public string UrlBase { get; set; } = "http://localhost:5080";
    }

    /*
     FRONTEND DE CONSOLA
     Se conecta a la API REST: login con JWT, importar el CSV de Kaggle, CRUD de Pokemon
     y chatbot en lenguaje natural (MCP). Todas las llamadas son asincronas.
    */
    internal class Program
    {
        static ApiCliente api = null!;

        static async Task Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;

            IConfiguration config = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false)
                .Build();
            var opciones = config.GetSection("Api").Get<ApiOptions>() ?? new ApiOptions();
            api = new ApiCliente(opciones.UrlBase);

            Titulo("POKEDEX - Proyecto RA1 (consola)");
            Console.WriteLine($"API: {opciones.UrlBase}\n");

            // Hasta que no hay login no se ve el menu
            while (!api.Autenticado)
            {
                if (!await PantallaLogin()) return;
            }

            bool salir = false;
            while (!salir)
            {
                Console.WriteLine();
                Titulo($"MENU PRINCIPAL  (usuario: {api.Usuario}, token valido hasta las {api.Expira?.ToLocalTime():HH:mm:ss})");
                Console.WriteLine(" 1. Listar Pokemon (con filtro)");
                Console.WriteLine(" 2. Ver un Pokemon por Id");
                Console.WriteLine(" 3. Crear Pokemon");
                Console.WriteLine(" 4. Actualizar Pokemon");
                Console.WriteLine(" 5. Eliminar Pokemon");
                Console.WriteLine(" 6. Importar dataset de Kaggle");
                Console.WriteLine(" 7. Chatbot en lenguaje natural (MCP)");
                Console.WriteLine(" 8. Estado del sistema / cambiar persistencia");
                Console.WriteLine(" 0. Salir");
                Console.Write("Opcion: ");

                try
                {
                    switch (Console.ReadLine())
                    {
                        case "1": await Listar(); break;
                        case "2": await VerPorId(); break;
                        case "3": await Crear(); break;
                        case "4": await Actualizar(); break;
                        case "5": await Eliminar(); break;
                        case "6": await Importar(); break;
                        case "7": await Chatbot(); break;
                        case "8": await Estado(); break;
                        case "0": salir = true; break;
                        default: Error("Opcion no valida"); break;
                    }
                }
                catch (ApiException ex) { Error(ex.Message); }
                catch (HttpRequestException ex) { Error($"No se puede conectar con la API: {ex.Message}"); }
            }
        }

        static async Task<bool> PantallaLogin()
        {
            Console.WriteLine("1. Iniciar sesion   2. Registrarse   0. Salir");
            Console.Write("Opcion: ");
            string? op = Console.ReadLine();
            if (op == "0") return false;

            Console.Write("Usuario: ");
            string usuario = Console.ReadLine() ?? "";
            Console.Write("Password: ");
            string password = LeerPassword();
            try
            {
                if (op == "2") await api.RegistrarAsync(usuario, password);
                else await api.LoginAsync(usuario, password);
                Ok($"Login correcto. Token JWT obtenido (caduca a las {api.Expira?.ToLocalTime():HH:mm:ss}).");
            }
            catch (ApiException ex) { Error(ex.Message); }
            catch (HttpRequestException ex) { Error($"No se puede conectar con la API: {ex.Message}"); }
            return true;
        }

        static async Task Listar()
        {
            Console.Write("Buscar por nombre (Enter = todos): ");
            string? buscar = Console.ReadLine();
            Console.Write("Tipo (fuego, agua... Enter = todos): ");
            string? tipo = Console.ReadLine();

            var lista = await api.ObtenerPokemonAsync(buscar, tipo);
            Console.WriteLine($"\n{"Id",4} {"#",4}  {"Nombre",-26} {"Tipos",-18} {"Total",5} {"PS",4} {"Atq",4} {"Def",4} {"Vel",4}");
            foreach (var p in lista.Take(40))
            {
                string tipos = p.Tipo2 == null ? p.Tipo1 : $"{p.Tipo1}/{p.Tipo2}";
                Console.WriteLine($"{p.Id,4} {p.Numero,4}  {Recortar(p.Nombre, 26),-26} {tipos,-18} {p.Total,5} {p.PS,4} {p.Ataque,4} {p.Defensa,4} {p.Velocidad,4}");
            }
            if (lista.Count > 40) Console.WriteLine($"... y {lista.Count - 40} mas");
            Ok($"{lista.Count} registros");
        }

        static async Task VerPorId()
        {
            int id = LeerEntero("Id: ");
            var p = await api.ObtenerPokemonAsync(id);
            if (p == null) Error("No existe ese Pokemon");
            else Console.WriteLine(p);
        }

        static async Task Crear()
        {
            var p = PedirDatos(new Pokemon());
            var creado = await api.CrearPokemonAsync(p);
            Ok($"Creado con Id {creado.Id}: {creado}");
        }

        static async Task Actualizar()
        {
            int id = LeerEntero("Id del Pokemon a actualizar: ");
            var p = await api.ObtenerPokemonAsync(id);
            if (p == null) { Error("No existe ese Pokemon"); return; }
            Console.WriteLine($"Actual: {p}\n(Enter para dejar el valor actual)");
            await api.ActualizarPokemonAsync(PedirDatos(p));
            Ok("Actualizado");
        }

        static async Task Eliminar()
        {
            int id = LeerEntero("Id del Pokemon a eliminar: ");
            var p = await api.ObtenerPokemonAsync(id);
            if (p == null) { Error("No existe ese Pokemon"); return; }
            Console.Write($"¿Seguro que quieres eliminar a {p.Nombre}? (s/n): ");
            if (Console.ReadLine()?.Trim().ToLower() != "s") return;
            await api.EliminarPokemonAsync(id);
            Ok("Eliminado");
        }

        static async Task Importar()
        {
            Console.WriteLine("Importar el CSV de Kaggle (Pokemon with stats) a:");
            Console.WriteLine(" 1. Memoria (DataSet, modo desconectado)");
            Console.WriteLine(" 2. MySQL (Entity Framework, modo conectado)");
            Console.Write("Opcion: ");
            string destino = Console.ReadLine() == "2" ? "Conectado" : "Desconectado";
            Console.WriteLine("Importando...");
            var r = await api.ImportarKaggleAsync(destino);
            Ok($"Leidos {r.Leidos} registros del CSV e importados {r.Importados} en {r.Destino} ({r.Segundos} s)");
        }

        static async Task Chatbot()
        {
            Titulo("CHATBOT (MCP) - escribe 'salir' para volver");
            Console.WriteLine("Ejemplos: ¿cuántos pokémon de tipo fuego hay? | top 5 con más ataque | compara Pikachu y Raichu");
            while (true)
            {
                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.Write("\nTú: ");
                Console.ResetColor();
                string? pregunta = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(pregunta)) continue;
                if (pregunta.Trim().ToLower() == "salir") break;

                Console.WriteLine("(pensando...)");
                var r = await api.PreguntarAsync(pregunta);
                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.WriteLine($"[enrutador: {r.Enrutador} | herramienta: {r.Herramienta} {r.Argumentos}]");
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"Chatbot: {r.Respuesta}");
                Console.ResetColor();
            }
        }

        static async Task Estado()
        {
            var e = await api.ObtenerEstadoAsync();
            Console.WriteLine($"Persistencia actual: {e.Persistencia}");
            Console.WriteLine($"Enrutador MCP: {e.Enrutador}");
            Console.WriteLine($"Pokemon guardados: {e.TotalPokemon}");
            Console.Write($"¿Cambiar persistencia? ({string.Join("/", e.PersistenciasDisponibles)}, Enter = no): ");
            string? modo = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(modo)) return;
            e = await api.CambiarPersistenciaAsync(modo.Trim());
            Ok($"Ahora se usa {e.Persistencia} ({e.TotalPokemon} Pokemon)");
        }

        // ---------- utilidades ----------
        static Pokemon PedirDatos(Pokemon p)
        {
            p.Nombre = LeerTexto("Nombre", p.Nombre);
            p.Numero = LeerEnteroDefecto("Numero Pokedex", p.Numero);
            p.Tipo1 = LeerTexto("Tipo 1 (ingles, ej. Fire)", p.Tipo1);
            string t2 = LeerTexto("Tipo 2 (vacio = ninguno)", p.Tipo2 ?? "");
            p.Tipo2 = string.IsNullOrWhiteSpace(t2) ? null : t2;
            p.PS = LeerEnteroDefecto("PS", p.PS);
            p.Ataque = LeerEnteroDefecto("Ataque", p.Ataque);
            p.Defensa = LeerEnteroDefecto("Defensa", p.Defensa);
            p.AtaqueEspecial = LeerEnteroDefecto("Ataque especial", p.AtaqueEspecial);
            p.DefensaEspecial = LeerEnteroDefecto("Defensa especial", p.DefensaEspecial);
            p.Velocidad = LeerEnteroDefecto("Velocidad", p.Velocidad);
            p.Generacion = LeerEnteroDefecto("Generacion", p.Generacion == 0 ? 1 : p.Generacion);
            p.Legendario = LeerTexto("¿Legendario? (s/n)", p.Legendario ? "s" : "n").ToLower() == "s";
            return p;
        }

        static string LeerTexto(string campo, string actual)
        {
            Console.Write($"{campo} [{actual}]: ");
            string? valor = Console.ReadLine();
            return string.IsNullOrWhiteSpace(valor) ? actual : valor.Trim();
        }

        static int LeerEnteroDefecto(string campo, int actual)
        {
            while (true)
            {
                Console.Write($"{campo} [{actual}]: ");
                string? valor = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(valor)) return actual;
                if (int.TryParse(valor, out int n)) return n;
                Error("Escribe un numero");
            }
        }

        static int LeerEntero(string mensaje)
        {
            while (true)
            {
                Console.Write(mensaje);
                if (int.TryParse(Console.ReadLine(), out int n)) return n;
                Error("Escribe un numero");
            }
        }

        // Lee la contraseña sin mostrarla (pone asteriscos)
        static string LeerPassword()
        {
            var sb = new StringBuilder();
            while (true)
            {
                var tecla = Console.ReadKey(true);
                if (tecla.Key == ConsoleKey.Enter) { Console.WriteLine(); break; }
                if (tecla.Key == ConsoleKey.Backspace && sb.Length > 0) { sb.Length--; Console.Write("\b \b"); }
                else if (!char.IsControl(tecla.KeyChar)) { sb.Append(tecla.KeyChar); Console.Write("*"); }
            }
            return sb.ToString();
        }

        static string Recortar(string s, int max) => s.Length <= max ? s : s[..(max - 1)] + "…";

        static void Titulo(string texto)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"==== {texto} ====");
            Console.ResetColor();
        }

        static void Ok(string texto)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine(texto);
            Console.ResetColor();
        }

        static void Error(string texto)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"ERROR: {texto}");
            Console.ResetColor();
        }
    }
}
