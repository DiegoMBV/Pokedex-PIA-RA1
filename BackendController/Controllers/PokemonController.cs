using BackendController.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Modelo.Entidades;
using Modelo.Utilidades;
using Repositorio;

namespace BackendController.Controllers
{
    /*
     CONTROLADOR MODELO: CRUD de Pokemon. Todo protegido con JWT ([Authorize]).
     No sabe que persistencia hay debajo: le pide el repositorio al SelectorRepositorio.
    */
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class PokemonController : ControllerBase
    {
        private readonly SelectorRepositorio _selector;
        private readonly InicializadorDatos _inicializador;
        private readonly ILogger<PokemonController> _logger;

        public PokemonController(SelectorRepositorio selector, InicializadorDatos inicializador, ILogger<PokemonController> logger)
        {
            _selector = selector;
            _inicializador = inicializador;
            _logger = logger;
        }

        // GET api/pokemon?buscar=pika&tipo=fuego&pagina=1&tamano=50
        // Si no se pide pagina devuelve todos. La busqueda y el filtrado se hacen con LINQ.
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Pokemon>>> Get(string? buscar = null, string? tipo = null,
            bool? legendario = null, int? pagina = null, int tamano = 50)
        {
            await _inicializador.PrepararAsync(_selector.ModoActual);
            var lista = await _selector.Pokemon.ObtenerTodosAsync();

            IEnumerable<Pokemon> consulta = lista;
            if (!string.IsNullOrWhiteSpace(buscar))
                consulta = consulta.Where(p => p.Nombre.Contains(buscar, StringComparison.OrdinalIgnoreCase)
                                            || p.Numero.ToString() == buscar.Trim());
            string? tipoDs = Traductor.TipoDataset(tipo);
            if (tipoDs != null)
                consulta = consulta.Where(p => p.Tipo1 == tipoDs || p.Tipo2 == tipoDs);
            if (legendario.HasValue)
                consulta = consulta.Where(p => p.Legendario == legendario.Value);

            var resultado = consulta.ToList();
            Response.Headers["X-Total-Count"] = resultado.Count.ToString();

            if (pagina.HasValue)
                resultado = resultado.Skip((pagina.Value - 1) * tamano).Take(tamano).ToList();

            return Ok(resultado);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Pokemon>> Get(int id)
        {
            var pokemon = await _selector.Pokemon.ObtenerPorIdAsync(id);
            if (pokemon == null) return NotFound();
            return pokemon;
        }

        // Lista de tipos que hay en los datos (para los combos de filtro)
        [HttpGet("tipos")]
        public async Task<ActionResult<IEnumerable<string>>> Tipos()
        {
            var lista = await _selector.Pokemon.ObtenerTodosAsync();
            var tipos = lista.Select(p => p.Tipo1)
                .Concat(lista.Where(p => p.Tipo2 != null).Select(p => p.Tipo2!))
                .Distinct().OrderBy(t => t).ToList();
            return Ok(tipos);
        }

        [HttpPost]
        public async Task<ActionResult<Pokemon>> Post([FromBody] Pokemon nuevo)
        {
            if (string.IsNullOrWhiteSpace(nuevo.Nombre) || string.IsNullOrWhiteSpace(nuevo.Tipo1))
                return BadRequest("Nombre y Tipo 1 son obligatorios.");
            nuevo.CalcularTotal();
            var creado = await _selector.Pokemon.InsertarAsync(nuevo);
            _logger.LogInformation("Pokemon creado: {Nombre} (Id {Id})", creado.Nombre, creado.Id);
            return CreatedAtAction(nameof(Get), new { id = creado.Id }, creado);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Put(int id, [FromBody] Pokemon actualizado)
        {
            actualizado.Id = id;
            actualizado.CalcularTotal();
            if (!await _selector.Pokemon.ActualizarAsync(actualizado)) return NotFound();
            _logger.LogInformation("Pokemon actualizado: {Id}", id);
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            if (!await _selector.Pokemon.EliminarAsync(id)) return NotFound();
            _logger.LogInformation("Pokemon eliminado: {Id}", id);
            return NoContent();
        }
    }
}
