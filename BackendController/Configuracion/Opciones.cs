namespace BackendController.Configuracion
{
    // Patron Options: cada clase se rellena con una seccion del appsettings.json

    // Seccion "Jwt"
    public class JwtOptions
    {
        public const string Seccion = "Jwt";
        public string Key { get; set; } = "";
        public string Issuer { get; set; } = "";
        public string Audience { get; set; } = "";
        public int MinutosExpiracion { get; set; } = 60;
    }

    // Seccion "Mcp"
    public class McpOptions
    {
        public const string Seccion = "Mcp";

        // "Reglas", "LLM" o "Hibrido" (primero reglas y, si no encaja, el LLM)
        public string Enrutador { get; set; } = "Hibrido";
        public string RutaServidor { get; set; } = "";
        public string LlmUrl { get; set; } = "http://localhost:11434/v1/chat/completions";
        public string LlmModelo { get; set; } = "qwen2.5:3b";
        public string LlmApiKey { get; set; } = "";
    }

    // Seccion "UsuarioInicial": usuario que se crea al arrancar si no existe
    public class UsuarioInicialOptions
    {
        public const string Seccion = "UsuarioInicial";
        public string Usuario { get; set; } = "";
        public string Password { get; set; } = "";
    }
}
