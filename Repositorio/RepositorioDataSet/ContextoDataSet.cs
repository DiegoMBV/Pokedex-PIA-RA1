using System.Data;
using Microsoft.Extensions.Options;
using Repositorio.Configuracion;

namespace Repositorio.RepositorioDataSet
{
    /*
     Modo DESCONECTADO: los datos viven en memoria dentro de un DataSet (con sus DataTable),
     como en los ejemplos de clase. No hay conexion abierta con ninguna base de datos.
     Para no perder los datos al cerrar la API, el DataSet se guarda en un XML
     (WriteXml) y se vuelve a leer al arrancar (ReadXml). Ese XML tambien lo lee el
     servidor MCP, que es otro proceso.
    */
    public class ContextoDataSet
    {
        private readonly string _ruta;
        private readonly object _cerrojo = new();
        private DateTime _ultimaLectura = DateTime.MinValue;

        public DataSet Datos { get; private set; } = new("Pokedex");

        public ContextoDataSet(IOptions<PersistenciaOptions> opciones)
        {
            _ruta = opciones.Value.RutaDataSet;
            Datos = CrearEstructura();
            Recargar();
        }

        // Define las tablas y columnas del DataSet
        private static DataSet CrearEstructura()
        {
            var ds = new DataSet("Pokedex");

            var pokemons = new DataTable("Pokemons");
            var id = pokemons.Columns.Add("Id", typeof(int));
            id.AutoIncrement = true;
            id.AutoIncrementSeed = 1;
            id.AutoIncrementStep = 1;
            pokemons.Columns.Add("Numero", typeof(int));
            pokemons.Columns.Add("Nombre", typeof(string));
            pokemons.Columns.Add("Tipo1", typeof(string));
            pokemons.Columns.Add("Tipo2", typeof(string)).AllowDBNull = true;
            pokemons.Columns.Add("Total", typeof(int));
            pokemons.Columns.Add("PS", typeof(int));
            pokemons.Columns.Add("Ataque", typeof(int));
            pokemons.Columns.Add("Defensa", typeof(int));
            pokemons.Columns.Add("AtaqueEspecial", typeof(int));
            pokemons.Columns.Add("DefensaEspecial", typeof(int));
            pokemons.Columns.Add("Velocidad", typeof(int));
            pokemons.Columns.Add("Generacion", typeof(int));
            pokemons.Columns.Add("Legendario", typeof(bool));
            pokemons.PrimaryKey = new[] { id };
            ds.Tables.Add(pokemons);

            var usuarios = new DataTable("Usuarios");
            var idUsuario = usuarios.Columns.Add("Id", typeof(int));
            idUsuario.AutoIncrement = true;
            idUsuario.AutoIncrementSeed = 1;
            usuarios.Columns.Add("NombreUsuario", typeof(string));
            usuarios.Columns.Add("PasswordHash", typeof(string));
            usuarios.Columns.Add("FechaAlta", typeof(DateTime));
            usuarios.PrimaryKey = new[] { idUsuario };
            ds.Tables.Add(usuarios);

            return ds;
        }

        public DataTable Pokemons => Datos.Tables["Pokemons"]!;
        public DataTable Usuarios => Datos.Tables["Usuarios"]!;

        // Vuelve a leer el XML si otro proceso lo ha cambiado
        public void Recargar()
        {
            lock (_cerrojo)
            {
                if (!File.Exists(_ruta)) return;
                var fecha = File.GetLastWriteTimeUtc(_ruta);
                if (fecha <= _ultimaLectura) return;

                var nuevo = CrearEstructura();
                nuevo.ReadXml(_ruta, XmlReadMode.IgnoreSchema);
                AjustarAutoIncremento(nuevo.Tables["Pokemons"]!);
                AjustarAutoIncremento(nuevo.Tables["Usuarios"]!);
                nuevo.AcceptChanges();
                Datos = nuevo;
                _ultimaLectura = fecha;
            }
        }

        // Guarda los cambios del DataSet en el XML
        public void Guardar()
        {
            lock (_cerrojo)
            {
                Datos.AcceptChanges();
                string? carpeta = Path.GetDirectoryName(Path.GetFullPath(_ruta));
                if (!string.IsNullOrEmpty(carpeta)) Directory.CreateDirectory(carpeta);
                Datos.WriteXml(_ruta, XmlWriteMode.IgnoreSchema);
                _ultimaLectura = File.GetLastWriteTimeUtc(_ruta);
            }
        }

        public object Cerrojo => _cerrojo;

        // Despues de leer el XML, el siguiente Id tiene que ser el maximo + 1
        private static void AjustarAutoIncremento(DataTable tabla)
        {
            var columna = tabla.Columns["Id"]!;
            int maximo = tabla.AsEnumerable().Select(f => f.Field<int>("Id")).DefaultIfEmpty(0).Max();
            columna.AutoIncrementSeed = maximo + 1;
        }
    }
}
