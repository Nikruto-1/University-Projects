FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/ src/
COPY data/ data/
COPY evidence/ evidence/
RUN dotnet run --project src/VideoRanking.Web -c Release -- verify --output evidence/verification.json
RUN dotnet publish src/VideoRanking.Web -c Release -o /publish
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /publish .
ENV ASPNETCORE_URLS=http://0.0.0.0:80
EXPOSE 80
ENTRYPOINT ["dotnet","VideoRanking.Web.dll"]
