using System.Data;
using Modelo.Entidades;
using Repositorio.Configuracion;
using Repositorio.Interfaces;

namespace Repositorio.RepositorioDataSet
{
    public class RepositorioUsuariosDataSet : IRepositorioUsuarios
    {
        private readonly ContextoDataSet _contexto;

        public string Modo => PersistenciaOptions.Desconectado;

        public RepositorioUsuariosDataSet(ContextoDataSet contexto)
        {
            _contexto = contexto;
        }

        public Task<Usuario?> ObtenerPorNombreAsync(string nombreUsuario)
        {
            _contexto.Recargar();
            lock (_contexto.Cerrojo)
            {
                var usuario = _contexto.Usuarios.AsEnumerable()
                    .Where(f => f.Field<string>("NombreUsuario") == nombreUsuario)
                    .Select(f => new Usuario
                    {
                        Id = f.Field<int>("Id"),
                        NombreUsuario = f.Field<string>("NombreUsuario") ?? "",
                        PasswordHash = f.Field<string>("PasswordHash") ?? "",
                        FechaAlta = f.Field<DateTime>("FechaAlta")
                    })
                    .FirstOrDefault();
                return Task.FromResult(usuario);
            }
        }

        public Task<Usuario> CrearAsync(Usuario usuario)
        {
            lock (_contexto.Cerrojo)
            {
                DataRow fila = _contexto.Usuarios.NewRow();
                fila["NombreUsuario"] = usuario.NombreUsuario;
                fila["PasswordHash"] = usuario.PasswordHash;
                fila["FechaAlta"] = usuario.FechaAlta;
                _contexto.Usuarios.Rows.Add(fila);
                usuario.Id = fila.Field<int>("Id");
            }
            _contexto.Guardar();
            return Task.FromResult(usuario);
        }
    }
}
