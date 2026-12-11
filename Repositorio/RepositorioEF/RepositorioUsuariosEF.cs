using Microsoft.EntityFrameworkCore;
using Modelo.Entidades;
using Repositorio.Configuracion;
using Repositorio.Interfaces;

namespace Repositorio.RepositorioEF
{
    public class RepositorioUsuariosEF : IRepositorioUsuarios
    {
        private readonly IDbContextFactory<PokedexDbContext> _fabrica;

        public string Modo => PersistenciaOptions.Conectado;

        public RepositorioUsuariosEF(IDbContextFactory<PokedexDbContext> fabrica)
        {
            _fabrica = fabrica;
        }

        public async Task<Usuario?> ObtenerPorNombreAsync(string nombreUsuario)
        {
            await using var db = await _fabrica.CreateDbContextAsync();
            return await db.Usuarios.AsNoTracking()
                .FirstOrDefaultAsync(u => u.NombreUsuario == nombreUsuario);
        }

        public async Task<Usuario> CrearAsync(Usuario usuario)
        {
            await using var db = await _fabrica.CreateDbContextAsync();
            db.Usuarios.Add(usuario);
            await db.SaveChangesAsync();
            return usuario;
        }
    }
}
