FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/TemplateApi.Api/TemplateApi.Api.csproj src/TemplateApi.Api/
RUN dotnet restore src/TemplateApi.Api/TemplateApi.Api.csproj

COPY src/ src/
# O openapi.json é gerado e conferido no CI; na imagem não precisa.
RUN dotnet publish src/TemplateApi.Api/TemplateApi.Api.csproj -c Release -o /app/publish --no-restore -p:OpenApiGenerateDocuments=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_ENVIRONMENT=Production
ENV PORT=8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "TemplateApi.Api.dll"]
