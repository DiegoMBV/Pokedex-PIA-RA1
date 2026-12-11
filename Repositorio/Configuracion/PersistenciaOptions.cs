namespace Repositorio.Configuracion
{
    /*
     Clase para el patron Options. Se rellena sola con la seccion "Persistencia"
     del appsettings.json:

     "Persistencia": {
        "Modo": "Desconectado",
        "CadenaConexion": "server=...;database=...;user=...;password=...",
        "RutaDataSet": "Datos/pokedex_dataset.xml",
        "RutaCsvKaggle": "Datos/Pokemon.csv"
     }
    */
    public class PersistenciaOptions
    {
        public const string Seccion = "Persistencia";

        public const string Conectado = "Conectado";       // Entity Framework + MySQL
        public const string Desconectado = "Desconectado"; // DataSet en memoria

        public string Modo { get; set; } = Desconectado;
        public string CadenaConexion { get; set; } = "";
        public string RutaDataSet { get; set; } = "Datos/pokedex_dataset.xml";
        public string RutaCsvKaggle { get; set; } = "Datos/Pokemon.csv";
    }
}
