# syntax=docker/dockerfile:1

# ---------- 1) Build aşaması: SDK imajı (büyük, sadece derleme için) ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Önce yalnızca proje/paket dosyalarını kopyalayıp restore ediyoruz.
# Bu sayede kod değiştiğinde ama paketler değişmediğinde restore katmanı cache'ten gelir.
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/Quizzard.Api/Quizzard.Api.csproj src/Quizzard.Api/
RUN dotnet restore src/Quizzard.Api/Quizzard.Api.csproj

COPY src/ src/
RUN dotnet publish src/Quizzard.Api/Quizzard.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish

# ---------- 2) Runtime aşaması: sadece ASP.NET runtime (küçük) ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

# .NET 8+ imajları varsayılan olarak 8080 portunu dinler ve root olmayan bir kullanıcı sunar.
EXPOSE 8080
USER $APP_UID

ENTRYPOINT ["dotnet", "Quizzard.Api.dll"]
