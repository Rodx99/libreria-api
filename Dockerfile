FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/Libreria.Domain/*.csproj src/Libreria.Domain/
COPY src/Libreria.Application/*.csproj src/Libreria.Application/
COPY src/Libreria.Infrastructure/*.csproj src/Libreria.Infrastructure/
COPY src/Libreria.Api/*.csproj src/Libreria.Api/
RUN dotnet restore src/Libreria.Api
COPY src/ src/
RUN dotnet publish src/Libreria.Api -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Libreria.Api.dll"]
