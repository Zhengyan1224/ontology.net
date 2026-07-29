FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["src/OntologyPlatform/OntologyPlatform.Api.csproj", "src/OntologyPlatform/"]
RUN dotnet restore "src/OntologyPlatform/OntologyPlatform.Api.csproj"
COPY . .
RUN dotnet publish "src/OntologyPlatform/OntologyPlatform.Api.csproj" -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
COPY --from=build /app/publish .
COPY --from=build /src/prompts ./prompts
ENTRYPOINT ["dotnet", "OntologyPlatform.Api.dll"]
