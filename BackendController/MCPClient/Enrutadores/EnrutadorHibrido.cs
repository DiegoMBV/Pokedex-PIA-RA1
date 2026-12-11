using ModelContextProtocol.Client;

namespace BackendController.MCPClient.Enrutadores
{
    /*
     ENRUTADOR HIBRIDO (el que pide el enunciado)
     1. Primero prueba con las reglas definidas a mano.
     2. Si la pregunta no encaja con ninguna regla, interviene el LLM.
    */
    public class EnrutadorHibrido : IEnrutador
    {
        private readonly EnrutadorReglas _reglas;
        private readonly EnrutadorLLM _llm;

        public string Nombre => "Hibrido";

        public EnrutadorHibrido(EnrutadorReglas reglas, EnrutadorLLM llm)
        {
            _reglas = reglas;
            _llm = llm;
        }

        public async Task<LlamadaHerramienta?> EnrutarAsync(string pregunta, IList<McpClientTool> herramientas)
        {
            var porReglas = await _reglas.EnrutarAsync(pregunta, herramientas);
            if (porReglas != null) return porReglas;
            return await _llm.EnrutarAsync(pregunta, herramientas);
        }
    }
}
