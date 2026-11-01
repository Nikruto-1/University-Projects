FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY SensorAnalytics.csproj ./
RUN dotnet restore
COPY *.cs ./
COPY wwwroot ./wwwroot
RUN dotnet publish -c Release --no-restore -o /publish
RUN dotnet /publish/SensorAnalytics.dll verify --output /evidence/verification.json
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /publish ./
COPY --from=build /evidence ./evidence
ENV ASPNETCORE_URLS=http://0.0.0.0:80
ENV SENSOR_PATH_BASE=/apps/iot-sensor-analytics
EXPOSE 80
ENTRYPOINT ["dotnet", "SensorAnalytics.dll"]
CMD ["serve"]
