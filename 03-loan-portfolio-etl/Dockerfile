FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY LoanPortfolioEtl.csproj ./
RUN dotnet restore
COPY *.cs ./
COPY wwwroot ./wwwroot
RUN dotnet publish -c Release --no-restore -o /publish
RUN dotnet /publish/LoanPortfolioEtl.dll verify --output /evidence/verification.json
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /publish ./
COPY --from=build /evidence ./evidence
ENV ASPNETCORE_URLS=http://0.0.0.0:80
ENV PORTFOLIO_PATH_BASE=/apps/loan-portfolio-etl
EXPOSE 80
ENTRYPOINT ["dotnet", "LoanPortfolioEtl.dll"]
CMD ["serve"]
