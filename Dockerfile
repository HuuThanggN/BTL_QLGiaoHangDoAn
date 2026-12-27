# ============================================================
# Stage 1: Build & Publish (.NET 9 SDK)
# Chỉ build 4 project Backend, không đưa UnitTests/IntegrationTests
# ============================================================
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy riêng các file .csproj trước để tối ưu Docker layer cache cho NuGet restore
COPY BTL_QLGiaoHangDoAn/BTL_QLGiaoHangDoAn.csproj BTL_QLGiaoHangDoAn/
COPY BTL_QLGiaoHangDoAn.Application/BTL_QLGiaoHangDoAn.Application.csproj BTL_QLGiaoHangDoAn.Application/
COPY BTL_QLGiaoHangDoAn.Domain/BTL_QLGiaoHangDoAn.Domain.csproj BTL_QLGiaoHangDoAn.Domain/
COPY BTL_QLGiaoHangDoAn.Infrastructure/BTL_QLGiaoHangDoAn.Infrastructure.csproj BTL_QLGiaoHangDoAn.Infrastructure/

RUN dotnet restore BTL_QLGiaoHangDoAn/BTL_QLGiaoHangDoAn.csproj

# Copy mã nguồn 4 project Backend
COPY BTL_QLGiaoHangDoAn/ BTL_QLGiaoHangDoAn/
COPY BTL_QLGiaoHangDoAn.Application/ BTL_QLGiaoHangDoAn.Application/
COPY BTL_QLGiaoHangDoAn.Domain/ BTL_QLGiaoHangDoAn.Domain/
COPY BTL_QLGiaoHangDoAn.Infrastructure/ BTL_QLGiaoHangDoAn.Infrastructure/

RUN dotnet publish BTL_QLGiaoHangDoAn/BTL_QLGiaoHangDoAn.csproj \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false \
    --no-restore

# ============================================================
# Stage 2: Runtime (ASP.NET Core 9 Runtime - non-root user 'app')
# ============================================================
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app

# Tạo thư mục Logs và cấp quyền cho non-root user 'app'
RUN mkdir -p /app/Logs && chown -R app:app /app

COPY --from=build --chown=app:app /app/publish .

USER app

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "BTL_QLGiaoHangDoAn.dll"]
