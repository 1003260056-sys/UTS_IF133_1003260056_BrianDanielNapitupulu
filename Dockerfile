FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["UTS_IF133_1003260056.csproj", "./"]
RUN dotnet restore "UTS_IF133_1003260056.csproj"

COPY . .
RUN dotnet publish "UTS_IF133_1003260056.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

ENV ASPNETCORE_URLS=http://0.0.0.0:8080
ENV ASPNETCORE_ENVIRONMENT=Development
ENV ConnectionStrings__DefaultConnection="Data Source=/app/data/inventory.db"

RUN mkdir -p /app/data && chmod 777 /app/data

EXPOSE 8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "UTS_IF133_1003260056.dll"]
