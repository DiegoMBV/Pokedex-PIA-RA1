using Microsoft.EntityFrameworkCore;
using Modelo.Entidades;
using Repositorio.Configuracion;
using Repositorio.Interfaces;

namespace Repositorio.RepositorioEF
{
    // Persistencia en modo CONECTADO: Entity Framework Code First sobre MySQL
    public class RepositorioPokemonEF : IRepositorioPokemon
    {
        private readonly IDbContextFactory<PokedexDbContext> _fabrica;

        public string Modo => PersistenciaOptions.Conectado;

        public RepositorioPokemonEF(IDbContextFactory<PokedexDbContext> fabrica)
        {
            _fabrica = fabrica;
        }

        public async Task<List<Pokemon>> ObtenerTodosAsync()
        {
            await using var db = await _fabrica.CreateDbContextAsync();
            // LINQ to Entities: se traduce a SELECT ... ORDER BY
            return await db.Pokemons.AsNoTracking().OrderBy(p => p.Numero).ThenBy(p => p.Id).ToListAsync();
        }

        public async Task<Pokemon?> ObtenerPorIdAsync(int id)
        {
            await using var db = await _fabrica.CreateDbContextAsync();
            return await db.Pokemons.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        }

        public async Task<Pokemon> InsertarAsync(Pokemon pokemon)
        {
            await using var db = await _fabrica.CreateDbContextAsync();
            pokemon.Id = 0; // lo genera MySQL (AUTO_INCREMENT)
            db.Pokemons.Add(pokemon);
            await db.SaveChangesAsync();
            return pokemon;
        }

        public async Task<bool> ActualizarAsync(Pokemon pokemon)
        {
            await using var db = await _fabrica.CreateDbContextAsync();
            var existente = await db.Pokemons.FirstOrDefaultAsync(p => p.Id == pokemon.Id);
            if (existente == null) return false;
            db.Entry(existente).CurrentValues.SetValues(pokemon);
            await db.SaveChangesAsync();
            return true;
        }

        public async Task<bool> EliminarAsync(int id)
        {
            await using var db = await _fabrica.CreateDbContextAsync();
            var existente = await db.Pokemons.FirstOrDefaultAsync(p => p.Id == id);
            if (existente == null) return false;
            db.Pokemons.Remove(existente);
            await db.SaveChangesAsync();
            return true;
        }

        public async Task<int> ContarAsync()
        {
            await using var db = await _fabrica.CreateDbContextAsync();
            return await db.Pokemons.CountAsync();
        }

        public async Task<int> ImportarAsync(IEnumerable<Pokemon> pokemons)
        {
            await using var db = await _fabrica.CreateDbContextAsync();
            // Vacio la tabla y meto todos los registros del CSV en una transaccion
            await using var transaccion = await db.Database.BeginTransactionAsync();
            await db.Pokemons.ExecuteDeleteAsync();
            var lista = pokemons.Select(p => { p.Id = 0; return p; }).ToList();
            await db.Pokemons.AddRangeAsync(lista);
            await db.SaveChangesAsync();
            await transaccion.CommitAsync();
            return lista.Count;
        }
    }
}
