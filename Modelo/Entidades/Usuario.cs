using System.ComponentModel.DataAnnotations;

namespace Modelo.Entidades
{
    // Usuarios que pueden hacer login en la API
    public class Usuario
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(50)]
        public string NombreUsuario { get; set; } = "";

        // Nunca se guarda la contraseña en claro, solo su hash
        [Required, MaxLength(200)]
        public string PasswordHash { get; set; } = "";

        public DateTime FechaAlta { get; set; } = DateTime.Now;
    }
}
