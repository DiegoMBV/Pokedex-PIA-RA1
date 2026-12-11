using System.ComponentModel;
using ModelContextProtocol.Server;

namespace MCPServer.Prompts
{
    // Plantillas de prompt (prompts) que el servidor ofrece para el LLM
    [McpServerPromptType]
    public static class PromptsPokedex
    {
        [McpServerPrompt(Name = "analizar_tipo"), Description("Prompt para que el LLM analice un tipo de Pokemon")]
        public static string AnalizarTipo([Description("Tipo de Pokemon")] string tipo) =>
            $"Analiza los Pokemon de tipo {tipo} de la Pokedex: cuantos hay, cual tiene mas ataque y cual es el mas rapido. " +
            "Usa las herramientas contar_pokemon y top_pokemon y responde en español.";

        [McpServerPrompt(Name = "enrutador"), Description("Instrucciones de sistema para el enrutador basado en LLM")]
        public static string Enrutador() =>
            "Eres un enrutador de herramientas de una Pokedex. Devuelve solo un JSON {\"name\": ..., \"arguments\": {...}}.";
    }
}
