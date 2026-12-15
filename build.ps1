$ErrorActionPreference = 'Stop'

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw '.NET 8 SDK is not installed. Install the .NET 8 SDK, then run this script again.'
}

$version = (& dotnet --version).Trim()
if (-not $version.StartsWith('8.')) {
    Write-Warning "Detected .NET SDK $version. The project targets .NET 8."
}

dotnet restore .\DriverMaster.csproj
dotnet publish .\DriverMaster.csproj -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true -p:DebugType=None -p:DebugSymbols=false `
    -o .\publish

if (Test-Path .\DriverMaster-win-x64.zip) { Remove-Item .\DriverMaster-win-x64.zip -Force }
Compress-Archive -Path .\publish\* -DestinationPath .\DriverMaster-win-x64.zip -Force
Write-Host 'Created DriverMaster-win-x64.zip' -ForegroundColor Green
