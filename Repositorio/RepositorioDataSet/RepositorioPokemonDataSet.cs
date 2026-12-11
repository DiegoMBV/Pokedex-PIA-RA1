using System.Data;
using Modelo.Entidades;
using Repositorio.Configuracion;
using Repositorio.Interfaces;

namespace Repositorio.RepositorioDataSet
{
    // Persistencia en memoria (modo DESCONECTADO) con DataSet. Las consultas se hacen con LINQ to DataSet.
    public class RepositorioPokemonDataSet : IRepositorioPokemon
    {
        private readonly ContextoDataSet _contexto;

        public string Modo => PersistenciaOptions.Desconectado;

        public RepositorioPokemonDataSet(ContextoDataSet contexto)
        {
            _contexto = contexto;
        }

        public Task<List<Pokemon>> ObtenerTodosAsync()
        {
            _contexto.Recargar();
            lock (_contexto.Cerrojo)
            {
                var lista = _contexto.Pokemons.AsEnumerable()
                    .Select(AEntidad)
                    .OrderBy(p => p.Numero).ThenBy(p => p.Id)
                    .ToList();
                return Task.FromResult(lista);
            }
        }

        public Task<Pokemon?> ObtenerPorIdAsync(int id)
        {
            _contexto.Recargar();
            lock (_contexto.Cerrojo)
            {
                var fila = _contexto.Pokemons.AsEnumerable().FirstOrDefault(f => f.Field<int>("Id") == id);
                return Task.FromResult(fila == null ? null : AEntidad(fila));
            }
        }

        public Task<Pokemon> InsertarAsync(Pokemon pokemon)
        {
            lock (_contexto.Cerrojo)
            {
                DataRow fila = _contexto.Pokemons.NewRow(); // el Id lo pone el AutoIncrement
                Rellenar(fila, pokemon);
                _contexto.Pokemons.Rows.Add(fila);
                pokemon.Id = fila.Field<int>("Id");
            }
            _contexto.Guardar();
            return Task.FromResult(pokemon);
        }

        public Task<bool> ActualizarAsync(Pokemon pokemon)
        {
            lock (_contexto.Cerrojo)
            {
                var fila = _contexto.Pokemons.AsEnumerable().FirstOrDefault(f => f.Field<int>("Id") == pokemon.Id);
                if (fila == null) return Task.FromResult(false);
                Rellenar(fila, pokemon);
            }
            _contexto.Guardar();
            return Task.FromResult(true);
        }

        public Task<bool> EliminarAsync(int id)
        {
            lock (_contexto.Cerrojo)
            {
                var fila = _contexto.Pokemons.AsEnumerable().FirstOrDefault(f => f.Field<int>("Id") == id);
                if (fila == null) return Task.FromResult(false);
                fila.Delete();
            }
            _contexto.Guardar();
            return Task.FromResult(true);
        }

        public Task<int> ContarAsync()
        {
            _contexto.Recargar();
            return Task.FromResult(_contexto.Pokemons.Rows.Count);
        }

        public Task<int> ImportarAsync(IEnumerable<Pokemon> pokemons)
        {
            int contador = 0;
            lock (_contexto.Cerrojo)
            {
                _contexto.Pokemons.Clear();
                _contexto.Pokemons.Columns["Id"]!.AutoIncrementSeed = 1;
                foreach (var p in pokemons)
                {
                    DataRow fila = _contexto.Pokemons.NewRow();
                    Rellenar(fila, p);
                    _contexto.Pokemons.Rows.Add(fila);
                    contador++;
                }
            }
            _contexto.Guardar();
            return Task.FromResult(contador);
        }

        // DataRow -> entidad
        private static Pokemon AEntidad(DataRow f) => new()
        {
            Id = f.Field<int>("Id"),
            Numero = f.Field<int>("Numero"),
            Nombre = f.Field<string>("Nombre") ?? "",
            Tipo1 = f.Field<string>("Tipo1") ?? "",
            Tipo2 = f.Field<string?>("Tipo2"),
            Total = f.Field<int>("Total"),
            PS = f.Field<int>("PS"),
            Ataque = f.Field<int>("Ataque"),
            Defensa = f.Field<int>("Defensa"),
            AtaqueEspecial = f.Field<int>("AtaqueEspecial"),
            DefensaEspecial = f.Field<int>("DefensaEspecial"),
            Velocidad = f.Field<int>("Velocidad"),
            Generacion = f.Field<int>("Generacion"),
            Legendario = f.Field<bool>("Legendario")
        };

        // entidad -> DataRow
        private static void Rellenar(DataRow f, Pokemon p)
        {
            f["Numero"] = p.Numero;
            f["Nombre"] = p.Nombre;
            f["Tipo1"] = p.Tipo1;
            f["Tipo2"] = string.IsNullOrWhiteSpace(p.Tipo2) ? DBNull.Value : p.Tipo2;
            f["Total"] = p.Total;
            f["PS"] = p.PS;
            f["Ataque"] = p.Ataque;
            f["Defensa"] = p.Defensa;
            f["AtaqueEspecial"] = p.AtaqueEspecial;
            f["DefensaEspecial"] = p.DefensaEspecial;
            f["Velocidad"] = p.Velocidad;
            f["Generacion"] = p.Generacion;
            f["Legendario"] = p.Legendario;
        }
    }
}
