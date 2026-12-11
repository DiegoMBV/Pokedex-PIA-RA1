using Modelo.Entidades;

namespace Repositorio.Interfaces
{
    /*
     Interfaz comun para cualquier sistema de persistencia (principio Open/Closed).
     El backend y el servidor MCP solo conocen esta interfaz, no saben si por debajo
     hay un DataSet en memoria o MySQL con Entity Framework.
     Si mañana queremos otra persistencia (SQLite, MongoDB...) se crea otra clase que
     implemente la interfaz y se registra, sin tocar el codigo que la usa.
    */
    public interface IRepositorioPokemon
    {
        // Nombre del modo: "Desconectado" (DataSet) o "Conectado" (EF + MySQL)
        string Modo { get; }

        Task<List<Pokemon>> ObtenerTodosAsync();
        Task<Pokemon?> ObtenerPorIdAsync(int id);
        Task<Pokemon> InsertarAsync(Pokemon pokemon);
        Task<bool> ActualizarAsync(Pokemon pokemon);
        Task<bool> EliminarAsync(int id);
        Task<int> ContarAsync();

        // Borra lo que haya y carga los registros importados del CSV
        Task<int> ImportarAsync(IEnumerable<Pokemon> pokemons);
    }
}
