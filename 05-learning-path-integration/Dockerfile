FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/Pathway.Core/Pathway.Core.csproj src/Pathway.Core/
COPY src/Pathway.Web/Pathway.Web.csproj src/Pathway.Web/
RUN dotnet restore src/Pathway.Web/Pathway.Web.csproj
COPY . .
RUN dotnet run --project src/Pathway.Web -c Release -- verify --output /verified/verification.json
RUN dotnet publish src/Pathway.Web -c Release --no-restore -o /publish
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /publish ./
COPY --from=build /verified/verification.json ./evidence/verification.json
ENV ASPNETCORE_URLS=http://0.0.0.0:8080
EXPOSE 8080
ENTRYPOINT ["dotnet","Pathway.Web.dll","serve"]
