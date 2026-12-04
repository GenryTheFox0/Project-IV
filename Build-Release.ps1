param(
    [Parameter(Mandatory)][string]$RuntimeExe,
    [string]$Output = (Join-Path $PSScriptRoot 'dist'),
    [ValidatePattern('^[0-9][a-zA-Z0-9.-]*$')][string]$Version = '0.1.0-preview.2'
)

$ErrorActionPreference = 'Stop'
$runtime = (Resolve-Path -LiteralPath $RuntimeExe).ProviderPath
if ((Get-Item -LiteralPath $runtime).PSIsContainer) { throw 'RuntimeExe must point to a built victory.exe.' }
$destination = [IO.Path]::GetFullPath($Output)
$name = "Project-IV-$Version-win-x64"
$portable = Join-Path $destination $name
if (Test-Path -LiteralPath $portable) { throw "Build destination already exists at $portable." }
[void][IO.Directory]::CreateDirectory($destination)

$project = Join-Path $PSScriptRoot 'src\Launcher\ProjectIV.csproj'
dotnet publish $project -c Release -r win-x64 --self-contained true -o $portable `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true
if ($LASTEXITCODE -ne 0) { throw 'Launcher build failed.' }

$runtimePath = Join-Path $portable 'Runtime'
[void][IO.Directory]::CreateDirectory($runtimePath)
Copy-Item -LiteralPath $runtime -Destination (Join-Path $runtimePath 'victory.exe')
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'src\bindings.ini') -Destination $runtimePath
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'src\Launcher\Assets\ProjectIV.ico') -Destination (Join-Path $portable 'ProjectIV.ico')
foreach ($file in 'README.md', 'README.ru.md', 'LICENSE', 'THIRD-PARTY.md') {
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot $file) -Destination $portable
}

Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = Join-Path $destination ($name + '.zip')
[IO.Compression.ZipFile]::CreateFromDirectory($portable, $zip, [IO.Compression.CompressionLevel]::Optimal, $false)
$setup = Join-Path $destination "Project-IV-Setup-$Version.exe"
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$icon = Join-Path $PSScriptRoot 'src\Launcher\Assets\ProjectIV.ico'
$source = Join-Path $PSScriptRoot 'src\Installer.cs'
& $compiler /nologo /target:winexe /platform:x64 /optimize+ /utf8output `
    /reference:System.Drawing.dll /reference:System.Windows.Forms.dll `
    /reference:System.IO.Compression.dll /reference:System.IO.Compression.FileSystem.dll `
    "/win32icon:$icon" "/resource:$zip,ProjectIV.Payload" "/out:$setup" $source
if ($LASTEXITCODE -ne 0) { throw 'Installer build failed.' }

Get-FileHash -LiteralPath $setup, $zip, (Join-Path $runtimePath 'victory.exe') |
    ForEach-Object { "{0}  {1}" -f $_.Hash.ToLowerInvariant(), (Split-Path -Leaf $_.Path) } |
    Set-Content -LiteralPath (Join-Path $destination 'SHA256SUMS.txt') -Encoding ascii
Write-Output $setup, $zip
