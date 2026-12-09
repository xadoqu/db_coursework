FROM mcr.microsoft.com/dotnet/sdk:10.0
WORKDIR /app
COPY . .
RUN dotnet restore FootballCoursework.slnx
CMD ["dotnet", "test", "--logger:console;verbosity=detailed"]