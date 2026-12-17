# WordStep .NET 10 N-Tier Solution Bootstrap Script
dotnet new sln -n WordStep

# 1. Create Projects
dotnet new classlib -n WordStep.Domain -o src/WordStep.Domain -f net10.0
dotnet new classlib -n WordStep.Application -o src/WordStep.Application -f net10.0
dotnet new classlib -n WordStep.Infrastructure -o src/WordStep.Infrastructure -f net10.0
dotnet new maui -n WordStep.Mobile -o src/WordStep.Mobile -f net10.0
dotnet new xunit -n WordStep.UnitTests -o tests/WordStep.UnitTests -f net10.0

# 2. Add Projects to Solution
dotnet sln add src/WordStep.Domain/WordStep.Domain.csproj
dotnet sln add src/WordStep.Application/WordStep.Application.csproj
dotnet sln add src/WordStep.Infrastructure/WordStep.Infrastructure.csproj
dotnet sln add src/WordStep.Mobile/WordStep.Mobile.csproj
dotnet sln add tests/WordStep.UnitTests/WordStep.UnitTests.csproj

# 3. Configure Clean Architecture Dependencies
dotnet add src/WordStep.Application/WordStep.Application.csproj reference src/WordStep.Domain/WordStep.Domain.csproj
dotnet add src/WordStep.Infrastructure/WordStep.Infrastructure.csproj reference src/WordStep.Application/WordStep.Application.csproj
dotnet add src/WordStep.Infrastructure/WordStep.Infrastructure.csproj reference src/WordStep.Domain/WordStep.Domain.csproj
dotnet add src/WordStep.Mobile/WordStep.Mobile.csproj reference src/WordStep.Application/WordStep.Application.csproj
dotnet add src/WordStep.Mobile/WordStep.Mobile.csproj reference src/WordStep.Infrastructure/WordStep.Infrastructure.csproj
dotnet add src/WordStep.Mobile/WordStep.Mobile.csproj reference src/WordStep.Domain/WordStep.Domain.csproj
dotnet add tests/WordStep.UnitTests/WordStep.UnitTests.csproj reference src/WordStep.Application/WordStep.Application.csproj
dotnet add tests/WordStep.UnitTests/WordStep.UnitTests.csproj reference src/WordStep.Domain/WordStep.Domain.csproj

# 4. Install Essential NuGet Packages
dotnet add src/WordStep.Application/WordStep.Application.csproj package Microsoft.Extensions.DependencyInjection.Abstractions
dotnet add src/WordStep.Infrastructure/WordStep.Infrastructure.csproj package sqlite-net-pcl
dotnet add src/WordStep.Infrastructure/WordStep.Infrastructure.csproj package SQLitePCLRaw.bundle_green
dotnet add src/WordStep.Mobile/WordStep.Mobile.csproj package CommunityToolkit.Mvvm
dotnet add src/WordStep.Mobile/WordStep.Mobile.csproj package CommunityToolkit.Maui

# 5. Clean default Class1.cs files
Remove-Item src/*/Class1.cs -ErrorAction SilentlyContinue

Write-Host "WordStep .NET 10 Solution initialized successfully!" -ForegroundColor Green
