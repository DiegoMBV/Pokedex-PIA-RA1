# ---------- Etapa 1: compilar la API y el servidor MCP ----------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish BackendController/BackendController.csproj -c Release -o /app/api
RUN dotnet publish MCPServer/MCPServer.csproj -c Release -o /app/mcp

# ---------- Etapa 2: imagen final solo con el runtime ----------
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app/api
COPY --from=build /app/api /app/api
COPY --from=build /app/mcp /app/mcp
# El cliente MCP lanza el servidor con "dotnet /app/mcp/MCPServer.dll"
ENV Mcp__RutaServidor=/app/mcp/MCPServer.dll
EXPOSE 5080
ENTRYPOINT ["dotnet", "BackendController.dll"]
