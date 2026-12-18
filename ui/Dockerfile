# Build from the repo root: docker build -f ui/Dockerfile .
# One image: the BFF, serving Angular's built bundle from wwwroot.
FROM node:24-alpine AS web
WORKDIR /web
COPY ui/web/package.json ui/web/package-lock.json ./
RUN npm ci
COPY ui/web/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS bff
WORKDIR /src
COPY global.json Directory.Packages.props Directory.Build.props .editorconfig ./
COPY aspire/ServiceDefaults/ aspire/ServiceDefaults/
COPY ui/bff/ ui/bff/
RUN dotnet publish ui/bff/DefaultProject.Bff.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=bff /app .
COPY --from=web /web/dist/web/browser ./wwwroot
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "DefaultProject.Bff.dll"]
