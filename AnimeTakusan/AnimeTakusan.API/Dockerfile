# See https://aka.ms/customizecontainer to learn how to customize your debug container and how Visual Studio uses this Dockerfile to build your images for faster debugging.

# Base stage for production (clean, no debugger)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

# Debug stage with vsdbg installed (only for local development)
FROM base AS base-debug
USER root
RUN apt-get update && apt-get install -y curl unzip && rm -rf /var/lib/apt/lists/*
RUN curl -sSL https://aka.ms/getvsdbgsh | bash /dev/stdin -v latest -l /vsdbg
USER $APP_UID

# This stage is used to build the service project.
# Runs on the build machine's platform (no QEMU emulation): the output is portable IL
# (framework-dependent, UseAppHost=false), valid for every target arch.
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

COPY ["AnimeTakusan.API/AnimeTakusan.API.csproj", "AnimeTakusan.API/"]
RUN dotnet restore "./AnimeTakusan.API/AnimeTakusan.API.csproj"
COPY . .
WORKDIR "/src/AnimeTakusan.API"
RUN dotnet build "./AnimeTakusan.API.csproj" -c $BUILD_CONFIGURATION -o /app/build

# This stage is used to publish the service project to be copied to the final stage
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./AnimeTakusan.API.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

# This stage is used in production or when running from VS in regular mode (Default when not using the Debug configuration)
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "AnimeTakusan.API.dll"]

# Debug stage for local development with debugger support
FROM base-debug AS final-debug
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "AnimeTakusan.API.dll"]