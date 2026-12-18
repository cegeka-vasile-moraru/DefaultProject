# Build from the repo root: docker build -f api/Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY global.json Directory.Packages.props Directory.Build.props .editorconfig ./
COPY aspire/ServiceDefaults/ aspire/ServiceDefaults/
COPY api/src/ api/src/
# Wolverine 7 runs pre-generated handler code outside Development (TypeLoadMode.Static).
# Codegen never touches the database, so a placeholder connection string is enough here.
RUN ConnectionStrings__appdb="Host=codegen-only" \
    dotnet run --project api/src/Api/DefaultProject.Api.csproj -c Release --no-launch-profile -- codegen write
RUN dotnet publish api/src/Api/DefaultProject.Api.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "DefaultProject.Api.dll"]
