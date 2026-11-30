FROM eclipse-temurin:21-jre AS coordination-runtime
RUN apt-get update && apt-get install -y --no-install-recommends curl ca-certificates && \
    curl -fsSL https://downloads.apache.org/zookeeper/zookeeper-3.9.7/apache-zookeeper-3.9.7-bin.tar.gz -o /tmp/zk.tgz && \
    echo '69ce6bf0b6df9a9ecdf080bdc15758eef97ef176a88f1408214f2327fe6e5349fedf738031977e6fc2f52cb636b45779653389a6bfda75be9c82dd3e72f24f25  /tmp/zk.tgz' | sha512sum -c - && \
    mkdir /opt/zookeeper && tar -xzf /tmp/zk.tgz --strip-components=1 -C /opt/zookeeper
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ClusterCoordination.csproj ./
RUN dotnet restore
COPY . .
RUN dotnet publish -c Release -o /publish
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=coordination-runtime /opt/java/openjdk /opt/java/openjdk
COPY --from=coordination-runtime /opt/zookeeper /opt/zookeeper
COPY --from=build /publish ./
ENV JAVA_HOME=/opt/java/openjdk ZOOKEEPER_HOME=/opt/zookeeper ASPNETCORE_URLS=http://0.0.0.0:80
EXPOSE 80
ENTRYPOINT ["dotnet","ClusterCoordination.dll"]
CMD ["serve"]
