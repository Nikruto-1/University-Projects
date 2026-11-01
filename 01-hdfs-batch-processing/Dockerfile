FROM maven:3.9.9-eclipse-temurin-11 AS hadoop
WORKDIR /resolve
COPY pom.xml ./
RUN mvn -B org.apache.maven.plugins:maven-dependency-plugin:3.6.1:copy-dependencies -DincludeScope=runtime -DoutputDirectory=/vendor

FROM mcr.microsoft.com/dotnet/sdk:8.0-jammy AS build
WORKDIR /src
COPY HdfsBatch.csproj ./
RUN dotnet restore HdfsBatch.csproj
COPY *.cs ./
COPY wwwroot ./wwwroot
RUN dotnet publish HdfsBatch.csproj -c Release --no-restore -o /publish

FROM eclipse-temurin:11-jre-jammy AS java
FROM mcr.microsoft.com/dotnet/aspnet:8.0-jammy AS runtime
COPY --from=java /opt/java/openjdk /opt/java/openjdk
ENV JAVA_HOME=/opt/java/openjdk
ENV PATH=/opt/java/openjdk/bin:$PATH
ENV ASPNETCORE_URLS=http://0.0.0.0:80
ENV HDFS_WORKSPACE=/tmp/hdfs-runtime
ENV HADOOP_VENDOR_DIR=/app/vendor
ENV HDFS_PATH_BASE=/apps/hdfs-batch-processing
WORKDIR /app
COPY --from=build /publish ./
COPY --from=hadoop /vendor ./vendor
RUN mkdir -p /tmp/hdfs-runtime
EXPOSE 80
ENTRYPOINT ["dotnet", "HdfsBatch.dll"]
CMD ["serve"]

FROM runtime AS verification
RUN dotnet HdfsBatch.dll --verify
RUN dotnet --info > /app/runtime.txt && java -version >> /app/runtime.txt 2>&1 && cat /etc/os-release >> /app/runtime.txt

FROM runtime AS final
COPY --from=verification /app/result.json /app/test-results.json /app/runtime.txt /app/evidence/
