FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish API.TrenAmbiental.WebApi -c Release -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -r /var/lib/apt/lists/* && mkdir /photos /mail && chown app:app /photos /mail
COPY --from=build /out .
COPY demo/photos demo/photos
USER app
ENTRYPOINT ["dotnet","API.TrenAmbiental.WebApi.dll"]
