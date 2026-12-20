FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY LocalCamViewer.sln ./
COPY src/LocalCamViewer.Core/LocalCamViewer.Core.csproj src/LocalCamViewer.Core/
COPY src/LocalCamViewer.Web/LocalCamViewer.Web.csproj src/LocalCamViewer.Web/
RUN dotnet restore src/LocalCamViewer.Web/LocalCamViewer.Web.csproj
COPY src/ src/
RUN dotnet publish src/LocalCamViewer.Web/LocalCamViewer.Web.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
RUN apt-get update \
    && apt-get install -y --no-install-recommends ffmpeg \
    && rm -rf /var/lib/apt/lists/*
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080
VOLUME ["/app/App_Data"]
ENTRYPOINT ["dotnet", "LocalCamViewer.Web.dll"]
