FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Shared/Registry.Contracts/Registry.Contracts.csproj Shared/Registry.Contracts/
COPY Services/Patients.Api/Patients.Api/Patients.Api.csproj Services/Patients.Api/Patients.Api/
RUN dotnet restore Services/Patients.Api/Patients.Api/Patients.Api.csproj
COPY Shared/ Shared/
COPY Services/Patients.Api/Patients.Api/ Services/Patients.Api/Patients.Api/
RUN dotnet publish Services/Patients.Api/Patients.Api/Patients.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Patients.Api.dll"]
