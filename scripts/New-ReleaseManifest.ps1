[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string] $Executable,

    [string] $OutputPath = (Join-Path $PSScriptRoot '../version.json')
)

$ErrorActionPreference = 'Stop'
$executableFile = Get-Item -LiteralPath $Executable
if ($executableFile.PSIsContainer -or $executableFile.Name -ne 'Programmka.exe') {
    throw 'Expected the published file Programmka.exe.'
}

$buildProperties = [xml](Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot '../Directory.Build.props'))
$releaseVersion = [string]$buildProperties.Project.PropertyGroup.Version
if ($releaseVersion -notmatch '^\d+\.\d+\.\d+$') {
    throw 'Expected a release version in major.minor.patch format.'
}

$fileVersion = $executableFile.VersionInfo
$publishedVersion = '{0}.{1}.{2}' -f $fileVersion.FileMajorPart, $fileVersion.FileMinorPart, $fileVersion.FileBuildPart
if ($publishedVersion -ne $releaseVersion) {
    throw "Executable version $publishedVersion differs from build version $releaseVersion."
}

$manifest = [ordered]@{
    version = $releaseVersion
    downloadUrl = "https://github.com/Cazumy/Programmka/releases/download/v$releaseVersion/Programmka.exe"
    sha256 = (Get-FileHash -LiteralPath $executableFile.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
}
$json = $manifest | ConvertTo-Json
[IO.File]::WriteAllText($ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputPath), $json + [Environment]::NewLine)
