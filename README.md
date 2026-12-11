# Pokédex PIA – Proyecto final RA1

**Alumno:** Diego Martínez Barranco · **Módulo:** Programación de Inteligencia Artificial (CE IA y Big Data)

Aplicación .NET 8 para gestionar una Pokédex a partir del dataset de Kaggle **[Pokemon with stats](https://www.kaggle.com/datasets/abcsds/pokemon)** (800 Pokémon).

Tiene:
- Una **API REST protegida con JWT**.
- **Dos sistemas de persistencia** (DataSet desconectado y Entity Framework Code First con MySQL).
- Un **cliente y un servidor MCP** para hacer preguntas en lenguaje natural, con dos enrutadores (reglas y LLM).
- **Tres frontends**: consola, WPF y .NET MAUI.

---

## Arquitectura

```
PokedexPIA.sln
│
├── Modelo              → Entidades (Pokemon, Usuario), DTOs y utilidades (traductor de tipos)
├── Repositorio         → Capa de datos
│   ├── Interfaces/            IRepositorioPokemon, IRepositorioUsuarios
│   ├── RepositorioDataSet/    Modo DESCONECTADO (DataSet en memoria + XML)
│   ├── RepositorioEF/         Modo CONECTADO (EF Core Code First + MySQL + migraciones)
│   ├── Importacion/           Lectura del CSV de Kaggle
│   └── SelectorRepositorio    Elige la persistencia (principio Open/Closed)
├── MCPServer           → Servidor MCP por stdio
│   ├── Tools/                 contar, top, buscar, por tipo, media, legendarios, comparar
│   ├── Resources/             pokedex://tipos, pokedex://resumen
│   └── Prompts/               analizar_tipo, enrutador
├── BackendController   → API REST ASP.NET Core
│   ├── Controllers/           Auth (JWT), Pokemon (CRUD), Configuracion (importar / persistencia), Mcp
│   ├── MCPClient/             Cliente MCP + enrutadores (Reglas, LLM, Híbrido)
│   └── Program.cs
├── ClienteApi          → Cliente HTTP común a los 3 frontends (guarda el token)
├── FrontendConsola     → App de consola
├── FrontendWPF         → App de escritorio WPF (MDI)
└── FrontendMAUI        → App multiplataforma .NET MAUI (Windows)
```

```
 FRONTEND (V)                 BACKEND                                          
┌──────────────┐  HTTP    ┌───────────────────────────────┐    ┌──────────────────────────┐
│ Consola      │◄────────►│ Controladores (C)             │    │ Repositorio              │
│ WPF          │ API REST │  Auth JWT · Pokemon · Config  │───►│  Interfaz IRepositorio   │
│ MAUI         │  + JWT   │  Mcp ──► Cliente MCP          │    │   ├─ DataSet (desconect.)│
└──────────────┘          │           │ stdio              │    │   └─ EF + MySQL (conect.)│
                          │       Servidor MCP ───────────────►│                          │
                          │  Modelo (M): entidades        │    └──────────────────────────┘
                          └───────────────────────────────┘
```

### Por qué esta arquitectura

- **Separación por capas (MVC + repositorio).** Los frontends (vista) solo hablan con la API por HTTP. No saben nada de la base de datos. La API (controladores) tiene la lógica y el acceso a datos está en el proyecto Repositorio. Así cada parte se puede cambiar sin tocar las demás.
- **Open/Closed.** La API y el servidor MCP usan siempre la interfaz `IRepositorioPokemon`.
  - Las dos implementaciones (`RepositorioPokemonDataSet` y `RepositorioPokemonEF`) se registran en el contenedor de dependencias.
  - `SelectorRepositorio` elige la que diga la configuración.
  - Para añadir otra persistencia (por ejemplo SQLite) basta con crear otra clase que implemente la interfaz y registrarla, sin modificar los controladores.
- **El servidor MCP usa la misma capa de datos** que la API, por eso en el diagrama va al bloque Repositorio a través de la interfaz.
  - El cliente MCP lo arranca como proceso hijo y le pasa por variables de entorno el modo de persistencia actual.
  - Si cambia el modo, lo vuelve a lanzar.
- **Un proyecto `ClienteApi` compartido.** Los tres frontends usan el mismo código para llamar a la API, que es asíncrono y guarda el token. Así no se repite.

---

## Requisitos y dónde están

| Requisito | Cómo se ha hecho |
|---|---|
| **API REST + JWT** | `AuthController` (`/api/auth/login` y `/api/auth/registro`) genera un token con `TokenService`, con fecha de expiración (60 min, configurable). El resto de controladores llevan `[Authorize]`. Las contraseñas se guardan con hash PBKDF2. |
| **Persistencia en memoria (desconectado)** | `RepositorioDataSet`: un `DataSet` con las `DataTable` Pokemons y Usuarios. Las consultas se hacen con LINQ to DataSet. Se guarda en un XML para no perder los datos al cerrar. |
| **Persistencia relacional (conectado)** | `RepositorioEF`: Entity Framework Core **Code First** con Pomelo MySQL y **migraciones** (`RepositorioEF/Migraciones`). Se aplican solas con `MigrateAsync()`. |
| **LINQ** | Todas las consultas: filtros, ordenaciones, `GroupBy`, `Average`, `Take`, etc. (controladores, repositorios y tools MCP). |
| **Open/Closed** | `IRepositorioPokemon` + `SelectorRepositorio` (ver arriba). |
| **Importación Kaggle** | `ImportadorCsvKaggle` lee `Datos/Pokemon.csv`. La opción está en la GUI: en **WPF › Configuración** hay botones para importar a memoria o a MySQL, y en la consola es la opción 6. Endpoint: `POST /api/configuracion/importar/{destino}`. |
| **Configuración + patrón Options** | `appsettings.json` con las secciones `Persistencia` (cadena de conexión y modo inicial Conectado/Desconectado), `Mcp` (enrutador y LLM), `Jwt` y `UsuarioInicial`. Cada sección se mapea a su clase (`PersistenciaOptions`, `McpOptions`, `JwtOptions`) con `services.Configure<>()` y se inyecta con `IOptions<>`. |
| **MCP: cliente y servidor** | Servidor con la librería `ModelContextProtocol` (tools, resources y prompts) por **stdio**. Cliente en `BackendController/MCPClient`. |
| **Enrutador por reglas** | `EnrutadorReglas`: expresiones regulares y palabras clave ("cuántos", "más ataque", "media de", "compara X y Y", "busca X", tipos en español…). |
| **Enrutador por LLM** | `EnrutadorLLM`: manda al modelo (Ollama con **qwen2.5:3b** en local, API compatible con OpenAI) la lista de herramientas MCP con su esquema y le pide un JSON `{name, arguments}`. |
| **Selección del enrutador** | `"Mcp": { "Enrutador": "Hibrido" }`. Puede ser `Reglas`, `LLM` o `Hibrido`: primero reglas y, si la pregunta no encaja, el LLM, como pide el enunciado. |
| **Consola** | Login JWT, importar Kaggle, CRUD completo, chatbot MCP y cambiar la persistencia. |
| **WPF** | MDI (menú + `ContentControl` con UserControls), Login (Login/Registrarse), Configuración (importar a memoria o MySQL), Master (lista, búsqueda, filtro y eliminar), Detail (alta/edición) y Chatbot. |
| **.NET MAUI** | Menú de navegación (Shell con pestañas), Login, Master (con eliminar), Detail (insertar/editar) y Chatbot. |
| **Async / await** | Todas las llamadas HTTP, al repositorio y al MCP son asíncronas. Las interfaces no se bloquean. |
| **Lazy Loading (MAUI)** | La lista pide páginas de 20 (`?pagina=&tamano=`) y carga la siguiente al llegar al final (`RemainingItemsThreshold`). |

### Puntos extra

- **Docker**:
  - `BackendController/Dockerfile` (multi-etapa: compila la API y el servidor MCP).
  - `docker-compose.yml` con 3 contenedores: **MySQL**, **Ollama** (LLM con GPU) y la **API**.
- **Logging**: Serilog en consola y en fichero diario (`BackendController/Logs/pokedex-AAAAMMDD.log`). Registra logins, CRUD, importaciones y cada pregunta MCP con el enrutador y la herramienta que se ha usado.
- **Respuesta por voz**: en el chatbot WPF, la casilla "🔊 Leer en voz alta" lee la respuesta con la síntesis de voz de Windows (`System.Speech`).
- **Registro de usuarios** con contraseña cifrada (hash PBKDF2), además del login.
- **Cambio de persistencia en caliente** desde la app, sin reiniciar la API.
- **Swagger** con botón *Authorize* para probar la API con el token.

---

## Cómo ejecutarlo

1. **MySQL y Ollama** (Docker):
   ```bash
   docker compose up -d mysql ollama
   docker exec pokedex-ollama ollama pull qwen2.5:3b
   ```
2. **API** (desde la carpeta de la solución):
   ```bash
   dotnet build
   dotnet run --project BackendController      # http://localhost:5080/swagger
   ```
3. **Frontends**:
   ```bash
   dotnet run --project FrontendConsola
   dotnet run --project FrontendWPF
   dotnet run --project FrontendMAUI -f net8.0-windows10.0.19041.0
   ```
   Usuario de prueba: `diego` / `1234` (se crea solo al arrancar; también se puede registrar uno nuevo).

**Todo en Docker** (API + MySQL + Ollama): `docker compose up -d --build`

Migraciones (ya incluidas):
```bash
dotnet ef migrations add Inicial --project Repositorio --output-dir RepositorioEF/Migraciones
dotnet ef database update --project Repositorio
```

---

## Capturas de pantalla

### WPF
| Login | Master |
|---|---|
| ![](capturas/01_wpf_login.png) | ![](capturas/02_wpf_master.png) |

| Búsqueda | Detail (editar) |
|---|---|
| ![](capturas/03_wpf_master_busqueda.png) | ![](capturas/04_wpf_detail_editar.png) |

| Detail (nuevo) | Configuración |
|---|---|
| ![](capturas/05_wpf_detail_nuevo.png) | ![](capturas/06_wpf_configuracion.png) |

| Importar Kaggle a memoria y MySQL | Chatbot MCP (reglas y LLM) |
|---|---|
| ![](capturas/07_wpf_configuracion_importar.png) | ![](capturas/08_wpf_chatbot.png) |

### Consola
| Login y menú | Listar |
|---|---|
| ![](capturas/10_consola_login_menu.png) | ![](capturas/11_consola_listar.png) |

| Importar Kaggle | Chatbot MCP |
|---|---|
| ![](capturas/12_consola_importar.png) | ![](capturas/13_consola_chatbot.png) |

| Estado / persistencia | Crear |
|---|---|
| ![](capturas/14_consola_estado.png) | ![](capturas/15_consola_crear.png) |

### .NET MAUI
| Login | Master | Lazy loading | Detail | Chatbot |
|---|---|---|---|---|
| ![](capturas/20_maui_login.png) | ![](capturas/21_maui_master.png) | ![](capturas/22_maui_lazy_loading.png) | ![](capturas/23_maui_detail.png) | ![](capturas/24_maui_chatbot.png) |

### API (Swagger) y Docker
![](capturas/30_swagger.jpg)
![](capturas/31_docker.png)
