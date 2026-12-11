using Modelo.Entidades;

namespace Repositorio.Interfaces
{
    // Igual que con los Pokemon, los usuarios tambien tienen una implementacion por cada persistencia
    public interface IRepositorioUsuarios
    {
        string Modo { get; }
        Task<Usuario?> ObtenerPorNombreAsync(string nombreUsuario);
        Task<Usuario> CrearAsync(Usuario usuario);
    }
}
