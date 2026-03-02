FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["Barbershop.sln", "."]
COPY ["src/Barbershop.Domain/Barbershop.Domain.csproj", "src/Barbershop.Domain/"]
COPY ["src/Barbershop.Application/Barbershop.Application.csproj", "src/Barbershop.Application/"]
COPY ["src/Barbershop.Infrastructure/Barbershop.Infrastructure.csproj", "src/Barbershop.Infrastructure/"]
COPY ["src/Barbershop.Api/Barbershop.Api.csproj", "src/Barbershop.Api/"]

RUN dotnet restore "src/Barbershop.Api/Barbershop.Api.csproj"

COPY . .
WORKDIR /src/src/Barbershop.Api
RUN dotnet publish "Barbershop.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "Barbershop.Api.dll"]
