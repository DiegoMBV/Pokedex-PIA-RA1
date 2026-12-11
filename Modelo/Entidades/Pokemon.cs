using System.ComponentModel.DataAnnotations;

namespace Modelo.Entidades
{
    // Entidad principal de la aplicacion. Cada fila del dataset de Kaggle es un Pokemon.
    public class Pokemon
    {
        [Key]
        public int Id { get; set; }

        // Numero de la Pokedex (se repite en las megaevoluciones, por eso no es la clave)
        public int Numero { get; set; }

        [Required, MaxLength(80)]
        public string Nombre { get; set; } = "";

        [Required, MaxLength(20)]
        public string Tipo1 { get; set; } = "";

        [MaxLength(20)]
        public string? Tipo2 { get; set; }

        public int Total { get; set; }
        public int PS { get; set; }
        public int Ataque { get; set; }
        public int Defensa { get; set; }
        public int AtaqueEspecial { get; set; }
        public int DefensaEspecial { get; set; }
        public int Velocidad { get; set; }
        public int Generacion { get; set; }
        public bool Legendario { get; set; }

        // Recalcula el total a partir de las estadisticas
        public void CalcularTotal()
        {
            Total = PS + Ataque + Defensa + AtaqueEspecial + DefensaEspecial + Velocidad;
        }

        public override string ToString()
        {
            string tipos = string.IsNullOrEmpty(Tipo2) ? Tipo1 : $"{Tipo1}/{Tipo2}";
            return $"#{Numero} {Nombre} ({tipos}) - Total: {Total}, PS: {PS}, Ataque: {Ataque}, Defensa: {Defensa}, " +
                   $"At.Esp: {AtaqueEspecial}, Def.Esp: {DefensaEspecial}, Velocidad: {Velocidad}, Gen: {Generacion}" +
                   (Legendario ? ", Legendario" : "");
        }
    }
}
