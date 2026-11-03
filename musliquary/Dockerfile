FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

#Copy project files
COPY musliquary.csproj ./

#restore dependencies from NuGet
RUN dotnet restore

#Copy any missing source information
COPY . ./

#Create compiled docker information
RUN dotnet publish -c Release -o /app/publish --no-restore

#Run the application on the container

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime

WORKDIR /app

#Copy compiled app
COPY --from=build /app/publish .

#Configure ASP.NET Core
ENV ASPNETCORE_HTTP_PORTS=8080

EXPOSE 8080

#Start app
ENTRYPOINT ["dotnet", "musliquary.dll"]