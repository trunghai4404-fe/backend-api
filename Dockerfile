FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src

COPY NuGet.Config ./
COPY src/Backend.Domain/Backend.Domain.csproj src/Backend.Domain/
COPY src/Backend.Application/Backend.Application.csproj src/Backend.Application/
COPY src/Backend.Infrastructure/Backend.Infrastructure.csproj src/Backend.Infrastructure/
COPY src/Backend.Api/Backend.Api.csproj src/Backend.Api/

RUN dotnet restore src/Backend.Api/Backend.Api.csproj

COPY . .
RUN dotnet publish src/Backend.Api/Backend.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS runtime
WORKDIR /app

# Cài ICU libraries để hỗ trợ Globalization (culture en-us, vi-vn, ...)
# Alpine mặc định không có ICU → .NET chạy invariant mode → lỗi khi format số/ngày theo locale
RUN apk add --no-cache icu-libs

ENV ASPNETCORE_URLS=http://0.0.0.0:8080
ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false
EXPOSE 8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Backend.Api.dll"]
