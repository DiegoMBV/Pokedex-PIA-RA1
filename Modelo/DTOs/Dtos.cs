namespace Modelo.DTOs
{
    // Datos que envia el cliente para hacer login o registrarse
    public class CredencialesDto
    {
        public string Usuario { get; set; } = "";
        public string Password { get; set; } = "";
    }

    // Respuesta del login: el token y cuando caduca
    public class TokenDto
    {
        public string Token { get; set; } = "";
        public DateTime Expira { get; set; }
        public string Usuario { get; set; } = "";
    }

    // Pregunta en lenguaje natural para el chatbot (MCP)
    public class ConsultaMcpDto
    {
        public string Pregunta { get; set; } = "";
    }

    // Respuesta del chatbot: el texto y por donde ha ido (reglas o LLM)
    public class RespuestaMcpDto
    {
        public string Respuesta { get; set; } = "";
        public string Enrutador { get; set; } = "";
        public string Herramienta { get; set; } = "";
        public string Argumentos { get; set; } = "";
    }

    // Resultado de una importacion del CSV de Kaggle
    public class ResultadoImportacionDto
    {
        public string Destino { get; set; } = "";
        public int Leidos { get; set; }
        public int Importados { get; set; }
        public double Segundos { get; set; }
    }

    // Estado actual del sistema (modo de persistencia, enrutador...)
    public class EstadoSistemaDto
    {
        public string Persistencia { get; set; } = "";
        public string Enrutador { get; set; } = "";
        public int TotalPokemon { get; set; }
        public List<string> PersistenciasDisponibles { get; set; } = new();
    }
}
