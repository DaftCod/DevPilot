FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 8090

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["src/DevPilot.McpServer/DevPilot.McpServer.csproj", "src/DevPilot.McpServer/"]
RUN dotnet restore "src/DevPilot.McpServer/DevPilot.McpServer.csproj"
COPY . .
WORKDIR "/src/src/DevPilot.McpServer"
RUN dotnet build "DevPilot.McpServer.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "DevPilot.McpServer.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "DevPilot.McpServer.dll"]
