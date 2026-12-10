# Contexto de build: a pasta mocks/ (precisa do projeto comum).
#   docker build -f OpenChatAgents.Lab.Shop/Dockerfile -t lab-shop .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY OpenChatAgents.Lab.Common/OpenChatAgents.Lab.Common.csproj OpenChatAgents.Lab.Common/
COPY OpenChatAgents.Lab.Shop/OpenChatAgents.Lab.Shop.csproj OpenChatAgents.Lab.Shop/
RUN dotnet restore OpenChatAgents.Lab.Shop/OpenChatAgents.Lab.Shop.csproj
COPY OpenChatAgents.Lab.Common/ OpenChatAgents.Lab.Common/
COPY OpenChatAgents.Lab.Shop/ OpenChatAgents.Lab.Shop/
RUN dotnet publish OpenChatAgents.Lab.Shop/OpenChatAgents.Lab.Shop.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080 \
    Lab__DbPath=/data/shop.db
VOLUME /data
EXPOSE 8080
ENTRYPOINT ["dotnet", "OpenChatAgents.Lab.Shop.dll"]
