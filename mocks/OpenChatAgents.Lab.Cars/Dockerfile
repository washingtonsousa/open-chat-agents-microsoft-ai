# Contexto de build: a pasta mocks/ (precisa do projeto comum).
#   docker build -f OpenChatAgents.Lab.Cars/Dockerfile -t lab-cars .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY OpenChatAgents.Lab.Common/OpenChatAgents.Lab.Common.csproj OpenChatAgents.Lab.Common/
COPY OpenChatAgents.Lab.Cars/OpenChatAgents.Lab.Cars.csproj OpenChatAgents.Lab.Cars/
RUN dotnet restore OpenChatAgents.Lab.Cars/OpenChatAgents.Lab.Cars.csproj
COPY OpenChatAgents.Lab.Common/ OpenChatAgents.Lab.Common/
COPY OpenChatAgents.Lab.Cars/ OpenChatAgents.Lab.Cars/
RUN dotnet publish OpenChatAgents.Lab.Cars/OpenChatAgents.Lab.Cars.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080 \
    Lab__DbPath=/data/cars.db
VOLUME /data
EXPOSE 8080
ENTRYPOINT ["dotnet", "OpenChatAgents.Lab.Cars.dll"]
