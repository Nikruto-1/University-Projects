FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY RetailCategoryAnalytics.csproj ./
RUN dotnet restore
COPY . .
RUN dotnet run -c Release -- verify --output /evidence/verification.json
RUN dotnet publish -c Release -o /publish
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /publish ./
COPY --from=build /evidence ./evidence
ENV ASPNETCORE_URLS=http://0.0.0.0:80
EXPOSE 80
ENTRYPOINT ["dotnet", "RetailCategoryAnalytics.dll"]
CMD ["serve"]
