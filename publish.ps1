Write-Host $env:GITHUB_ACTIONS $env:GITHUB_EVENT_NUMBER

if ($env:GITHUB_ACTIONS -eq "true" -and $env:GITHUB_EVENT_NAME -eq "pull_request") {
    exit 0
}

$fileversion = "$env:SEMVER.0"
$version = $env:VERSION
$sourceRevision = $env:GITHUB_SHA
$path = (Get-Location).Path

dotnet pack -c Release -o $path\artifacts\build -p:Version=$version -p:FileVersion=$fileversion -p:SourceRevisionId=$sourceRevision
if ($LASTEXITCODE -ne 0) { throw "Package build failed" }

dotnet publish src\Aguacongas.TheIdServer.Duende\Aguacongas.TheIdServer.Duende.csproj -c Release -o $path\artifacts\Aguacongas.TheIdServer.Duende -p:Version=$version -p:FileVersion=$fileversion -p:SourceRevisionId=$sourceRevision
if ($LASTEXITCODE -ne 0) {
    throw "publis failed src/Aguacongas.TheIdServer/Aguacongas.TheIdServer.Duende.csproj"
}

dotnet publish src\Aguacongas.TheIdServer.BlazorApp\Aguacongas.TheIdServer.BlazorApp.csproj -c Release -o $path\artifacts\Aguacongas.TheIdServer.BlazorApp -p:Version=$version -p:FileVersion=$fileversion -p:SourceRevisionId=$sourceRevision
if ($LASTEXITCODE -ne 0) {
    throw "publish failed src/Aguacongas.TheIdServer.BlazorApp/Aguacongas.TheIdServer.BlazorApp.csproj"
}

7z a $path\artifacts\build\Aguacongas.TheIdServer.Duende.$version.zip $path\artifacts\Aguacongas.TheIdServer.Duende
7z a $path\artifacts\build\Aguacongas.TheIdServer.BlazorApp$version.zip $path\artifacts\Aguacongas.TheIdServer.BlazorApp

$runtimes = "win-x86", "win-x64", "linux-x64", "osx-x64"

foreach($r in $runtimes) {
    dotnet publish src\Aguacongas.TheIdServer.Duende\Aguacongas.TheIdServer.Duende.csproj -c Release -o $path\artifacts\Aguacongas.TheIdServer.Duende-$r -r $r  -p:Version=$version -p:FileVersion=$fileversion -p:SourceRevisionId=$sourceRevision
    if ($LASTEXITCODE -ne 0) { throw "Publish failed for runtime $r" }
    7z a $path\artifacts\build\Aguacongas.TheIdServer.Duende-$r.$version.zip $path\artifacts\Aguacongas.TheIdServer.Duende-$r
}
