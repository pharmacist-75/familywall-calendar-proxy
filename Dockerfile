FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY FamilyWallCalendarProxy/FamilyWallCalendarProxy.csproj FamilyWallCalendarProxy/
RUN dotnet restore FamilyWallCalendarProxy/FamilyWallCalendarProxy.csproj

COPY FamilyWallCalendarProxy/ FamilyWallCalendarProxy/
RUN dotnet publish FamilyWallCalendarProxy/FamilyWallCalendarProxy.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime

WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_HTTP_PORTS=8080

EXPOSE 8080

USER $APP_UID

ENTRYPOINT ["dotnet", "FamilyWallCalendarProxy.dll"]
