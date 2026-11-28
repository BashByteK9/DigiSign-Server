FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY global.json .
COPY src/Digisign.Server/Digisign.Server.csproj src/Digisign.Server/
RUN dotnet restore src/Digisign.Server/Digisign.Server.csproj

COPY src/Digisign.Server/ src/Digisign.Server/
# No --no-restore: skipping it here drops the Blazor _framework static web assets
# (blazor.web.js etc.) from the publish output even though the earlier restore succeeded.
RUN dotnet publish src/Digisign.Server/Digisign.Server.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

RUN useradd --uid 5678 --create-home appuser \
    && mkdir -p /data/keys \
    && chown -R appuser:appuser /data
USER appuser

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
ENV DataProtectionKeysPath=/data/keys
EXPOSE 8080

ENTRYPOINT ["dotnet", "Digisign.Server.dll"]
