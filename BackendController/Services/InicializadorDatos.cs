using BackendController.Configuracion;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Modelo.Entidades;
using Repositorio;
using Repositorio.Configuracion;
using Repositorio.Importacion;
using Repositorio.RepositorioEF;
using Repositorio.Seguridad;

namespace BackendController.Services
{
    /*
     Prepara cada persistencia la primera vez que se usa:
       - Conectado: aplica las migraciones de EF (crea la BBDD y las tablas en MySQL).
       - Las dos: crea el usuario inicial si no existe.
    */
    public class InicializadorDatos
    {
        private readonly SelectorRepositorio _selector;
        private readonly IDbContextFactory<PokedexDbContext> _fabrica;
        private readonly UsuarioInicialOptions _usuarioInicial;
        private readonly PersistenciaOptions _persistencia;
        private readonly ILogger<InicializadorDatos> _logger;
        private readonly HashSet<string> _preparados = new();

        public InicializadorDatos(SelectorRepositorio selector, IDbContextFactory<PokedexDbContext> fabrica,
            IOptions<UsuarioInicialOptions> usuarioInicial, IOptions<PersistenciaOptions> persistencia,
            ILogger<InicializadorDatos> logger)
        {
            _selector = selector;
            _fabrica = fabrica;
            _usuarioInicial = usuarioInicial.Value;
            _persistencia = persistencia.Value;
            _logger = logger;
        }

        public async Task PrepararAsync(string modo)
        {
            if (_preparados.Contains(modo)) return;

            if (modo == PersistenciaOptions.Conectado)
            {
                await using var db = await _fabrica.CreateDbContextAsync();
                _logger.LogInformation("Aplicando migraciones de Entity Framework en MySQL...");
                await db.Database.MigrateAsync();
            }

            // Usuario inicial
            var repoUsuarios = _selector.ObtenerUsuarios(modo);
            if (!string.IsNullOrEmpty(_usuarioInicial.Usuario)
                && await repoUsuarios.ObtenerPorNombreAsync(_usuarioInicial.Usuario) == null)
            {
                await repoUsuarios.CrearAsync(new Usuario
                {
                    NombreUsuario = _usuarioInicial.Usuario,
                    PasswordHash = HashPassword.Crear(_usuarioInicial.Password)
                });
                _logger.LogInformation("Usuario inicial {Usuario} creado en modo {Modo}", _usuarioInicial.Usuario, modo);
            }

            // Si el DataSet esta vacio la primera vez, cargo el CSV de Kaggle para no empezar sin datos
            if (modo == PersistenciaOptions.Desconectado && await _selector.Obtener(modo).ContarAsync() == 0
                && File.Exists(_persistencia.RutaCsvKaggle))
            {
                var datos = await ImportadorCsvKaggle.LeerAsync(_persistencia.RutaCsvKaggle);
                await _selector.Obtener(modo).ImportarAsync(datos);
            }

            _preparados.Add(modo);
        }
    }
}
