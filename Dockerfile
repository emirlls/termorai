# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first so the package layer is cached until a project file changes.
COPY common.props ./
COPY src/Termorai.Domain.Shared/Termorai.Domain.Shared.csproj src/Termorai.Domain.Shared/
COPY src/Termorai.Domain/Termorai.Domain.csproj src/Termorai.Domain/
COPY src/Termorai.Application.Contracts/Termorai.Application.Contracts.csproj src/Termorai.Application.Contracts/
COPY src/Termorai.Application/Termorai.Application.csproj src/Termorai.Application/
COPY src/Termorai.EntityFrameworkCore/Termorai.EntityFrameworkCore.csproj src/Termorai.EntityFrameworkCore/
COPY src/Termorai.HttpApi/Termorai.HttpApi.csproj src/Termorai.HttpApi/
COPY host/Termorai.HttpApi.Host/Termorai.HttpApi.Host.csproj host/Termorai.HttpApi.Host/
RUN dotnet restore host/Termorai.HttpApi.Host/Termorai.HttpApi.Host.csproj

COPY . .
RUN dotnet publish host/Termorai.HttpApi.Host/Termorai.HttpApi.Host.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
# Mount points for resumes and data-protection keys; a fresh named volume takes over this ownership.
RUN mkdir -p /app/data/blobs /app/data/keys && chown -R "$APP_UID" /app/data
# The image's built-in unprivileged user; it writes only to the mounted blob and data-protection directories.
USER $APP_UID
ENTRYPOINT ["dotnet", "Termorai.HttpApi.Host.dll"]
