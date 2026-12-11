using Microsoft.Extensions.Options;
using Repositorio.Configuracion;
using Repositorio.Interfaces;

namespace Repositorio
{
    /*
     Elige que implementacion de persistencia se usa en cada momento.
     Recibe TODAS las implementaciones registradas en el contenedor de dependencias
     (IEnumerable<IRepositorioPokemon>) y se queda con la del modo configurado.
     El modo inicial sale del appsettings.json (patron Options) y se puede cambiar
     en caliente desde la pantalla de configuracion.
    */
    public class SelectorRepositorio
    {
        private readonly IEnumerable<IRepositorioPokemon> _repositorios;
        private readonly IEnumerable<IRepositorioUsuarios> _repositoriosUsuarios;

        public string ModoActual { get; private set; }

        public SelectorRepositorio(IEnumerable<IRepositorioPokemon> repositorios,
                                   IEnumerable<IRepositorioUsuarios> repositoriosUsuarios,
                                   IOptions<PersistenciaOptions> opciones)
        {
            _repositorios = repositorios;
            _repositoriosUsuarios = repositoriosUsuarios;
            ModoActual = opciones.Value.Modo;
        }

        public IEnumerable<string> ModosDisponibles => _repositorios.Select(r => r.Modo);

        public IRepositorioPokemon Pokemon => Obtener(ModoActual);

        public IRepositorioUsuarios Usuarios => ObtenerUsuarios(ModoActual);

        public IRepositorioUsuarios ObtenerUsuarios(string modo) =>
            _repositoriosUsuarios.FirstOrDefault(r => r.Modo.Equals(modo, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"No hay repositorio de usuarios para el modo {modo}");

        public IRepositorioPokemon Obtener(string modo) =>
            _repositorios.FirstOrDefault(r => r.Modo.Equals(modo, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"No existe la persistencia '{modo}'");

        public void CambiarModo(string modo)
        {
            // Comprueba que existe antes de cambiar
            ModoActual = Obtener(modo).Modo;
        }
    }
}
