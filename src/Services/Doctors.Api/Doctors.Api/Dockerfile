FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Shared/Registry.Contracts/Registry.Contracts.csproj Shared/Registry.Contracts/
COPY Services/Doctors.Api/Doctors.Api/Doctors.Api.csproj Services/Doctors.Api/Doctors.Api/
RUN dotnet restore Services/Doctors.Api/Doctors.Api/Doctors.Api.csproj
COPY Shared/ Shared/
COPY Services/Doctors.Api/Doctors.Api/ Services/Doctors.Api/Doctors.Api/
RUN dotnet publish Services/Doctors.Api/Doctors.Api/Doctors.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Doctors.Api.dll"]
