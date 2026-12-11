using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Modelo.Entidades;

namespace Repositorio.RepositorioEF
{
    /*
     Contexto de Entity Framework (enfoque Code First).
     Las tablas se crean a partir de las clases Pokemon y Usuario mediante migraciones:
        dotnet ef migrations add Inicial --project Repositorio
        dotnet ef database update  --project Repositorio
    */
    public class PokedexDbContext : DbContext
    {
        public DbSet<Pokemon> Pokemons { get; set; } = default!;
        public DbSet<Usuario> Usuarios { get; set; } = default!;

        // Version de MySQL fija para no necesitar conexion solo por crear el contexto
        public static readonly MySqlServerVersion VersionMySql = new(new Version(8, 0, 36));

        public PokedexDbContext(DbContextOptions<PokedexDbContext> options) : base(options) { }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Pokemon>().ToTable("Pokemons");
            modelBuilder.Entity<Pokemon>().HasIndex(p => p.Nombre);
            modelBuilder.Entity<Usuario>().ToTable("Usuarios");
            modelBuilder.Entity<Usuario>().HasIndex(u => u.NombreUsuario).IsUnique();
        }
    }

    // Lo usa "dotnet ef" en tiempo de diseño para crear las migraciones
    public class PokedexDbContextFactory : IDesignTimeDbContextFactory<PokedexDbContext>
    {
        public PokedexDbContext CreateDbContext(string[] args)
        {
            string cadena = Environment.GetEnvironmentVariable("POKEDEX_MYSQL")
                ?? "server=localhost;port=3306;database=pokedexdb;user=pokedex;password=pokedex123;";
            var options = new DbContextOptionsBuilder<PokedexDbContext>()
                .UseMySql(cadena, PokedexDbContext.VersionMySql)
                .Options;
            return new PokedexDbContext(options);
        }
    }
}
