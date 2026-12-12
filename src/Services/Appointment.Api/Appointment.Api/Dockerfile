FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Shared/Registry.Contracts/Registry.Contracts.csproj Shared/Registry.Contracts/
COPY Services/Appointment.Api/Appointment.Api/Appointment.Api.csproj Services/Appointment.Api/Appointment.Api/
RUN dotnet restore Services/Appointment.Api/Appointment.Api/Appointment.Api.csproj
COPY Shared/ Shared/
COPY Services/Appointment.Api/Appointment.Api/ Services/Appointment.Api/Appointment.Api/
RUN dotnet publish Services/Appointment.Api/Appointment.Api/Appointment.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Appointment.Api.dll"]
