FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY InterestNeighbors.csproj ./
RUN dotnet restore
COPY *.cs ./
COPY wwwroot ./wwwroot
RUN dotnet publish -c Release --no-restore -o /publish
RUN dotnet /publish/InterestNeighbors.dll prepare --data /dataset
RUN dotnet /publish/InterestNeighbors.dll --verify --data /dataset --output /evidence/verification.json

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /publish ./
COPY --from=build /dataset ./data
COPY --from=build /evidence ./evidence
ENV ASPNETCORE_URLS=http://0.0.0.0:80
ENV INTEREST_DATA_DIR=/app/data
ENV INTEREST_PATH_BASE=/apps/movie-interest-neighbors
EXPOSE 80
ENTRYPOINT ["dotnet", "InterestNeighbors.dll"]
CMD ["serve"]
