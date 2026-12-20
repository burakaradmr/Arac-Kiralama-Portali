FROM mcr.microsoft.com/dotnet/sdk:8.0 AS derle
WORKDIR /src
COPY . .
RUN dotnet publish src/CarRentalPortal/CarRentalPortal.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=derle /app .
ENV ASPNETCORE_ENVIRONMENT=Production ASPNETCORE_URLS=http://0.0.0.0:5400
# DataProtection anahtarları için yazılabilir dizin (compose'da volume'a bağlanır)
RUN mkdir -p /app/keys && chown app:app /app/keys
USER app
EXPOSE 5400
ENTRYPOINT ["dotnet", "CarRentalPortal.dll"]
