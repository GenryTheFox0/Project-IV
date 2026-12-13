param(
    [Parameter(Mandatory)][string]$RuntimeExe,
    [string]$Output = (Join-Path $PSScriptRoot 'dist'),
    [ValidatePattern('^[0-9][a-zA-Z0-9.-]*$')][string]$Version = '0.6.3.12',
    [uri]$PayloadBaseUrl = 'https://github.com/GenryTheFox0/Project-IV/releases/download/'
)

$ErrorActionPreference = 'Stop'
$runtime = (Resolve-Path -LiteralPath $RuntimeExe).ProviderPath
if ((Get-Item -LiteralPath $runtime).PSIsContainer) { throw 'RuntimeExe must point to a built vodka.exe.' }
$shaderRoot = Join-Path $PSScriptRoot 'runtime\target\shader-replace'
$shaders = @(Get-ChildItem -LiteralPath $shaderRoot -File | Where-Object Name -Match '^[0-9a-f]{16}\.(compute|pixel|vertex|mesh)\.(dxil|views|interface)$')
if (($shaders | Where-Object Extension -eq '.dxil').Count -lt 100) { throw 'Build runtime with DXC first.' }
if ((Get-Item $runtime).VersionInfo.FileVersion -ne $Version) { throw 'Unexpected Project IV runtime version.' }
$destination = [IO.Path]::GetFullPath($Output)
$packageName = "Project-IV-$Version-win-x64"
$portable = Join-Path $destination $packageName
if (Test-Path -LiteralPath $portable) { throw "Build destination already exists at $portable." }
[void][IO.Directory]::CreateDirectory($destination)

$buildRoot = Join-Path $destination 'compile'
foreach ($name in 'Launcher\ProjectIV','project-iv-mods\Mods','project-iv-line\IVLine','achievements\PrimeAwards') {
    $project = Join-Path $PSScriptRoot "src\$name.csproj"
    $folder = if ($name -like 'achievements*') {Join-Path $portable 'Achievements 2.1'} else {$portable}
    dotnet publish $project -c Release -r win-x64 --self-contained true -o $folder --artifacts-path $buildRoot `
        -p:NuGetAudit=false -p:DebugType=none -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true
    if ($LASTEXITCODE -ne 0) { throw "Publish failed for $name" }
}
foreach ($file in Get-ChildItem -LiteralPath $portable -Filter 'Microsoft.Web.WebView2.*.xml' -File) {
    Remove-Item -LiteralPath $file.FullName
}
foreach($entry in 'Project IV.exe','Project IV Line.exe','Project IV Mods.exe','Achievements 2.1\Project IV Achievements.exe','Achievements 2.1\Assets\catalog.txt'){
    if(!(Test-Path -LiteralPath (Join-Path $portable $entry) -PathType Leaf)){throw "Missing $entry"}
}
$localFiles=Join-Path $PSScriptRoot 'src\Launcher\Web'
if((Get-FileHash -LiteralPath "$localFiles\media\prime-intro.mp4").Hash -ne '1C53EA9A2097D9600547EB2CBD9896490589169AF2881190EBB1F88335A08782'){throw 'Prime intro mismatch'}
$manifestPath=Join-Path $PSScriptRoot 'assets\prime-source.json'
foreach($item in Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json){
    $path=Join-Path $PSScriptRoot $item.file
    if((Get-FileHash -LiteralPath $path).Hash -ne $item.sha256){throw "Check original Prime resource $path"}
}

$runtimePath = Join-Path $portable 'Runtime'
[void][IO.Directory]::CreateDirectory($runtimePath)
Copy-Item -LiteralPath $runtime -Destination (Join-Path $runtimePath 'vodka.exe')
$shaderDest=Join-Path $runtimePath 'shader-replace'
[void][IO.Directory]::CreateDirectory($shaderDest)
foreach($shader in $shaders){Copy-Item -LiteralPath $shader.FullName -Destination $shaderDest}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'src\bindings.ini') -Destination $runtimePath
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'src\Launcher\Assets\Prime.ico') -Destination (Join-Path $portable 'ProjectIV.ico')

foreach ($file in 'README.md', 'README.ru.md', 'LICENSE', 'THIRD-PARTY.md','RELEASE_NOTES.md') {
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot $file) -Destination $portable
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'licenses') -Destination $portable -Recurse

Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = Join-Path $destination ($packageName + '.zip')
[IO.Compression.ZipFile]::CreateFromDirectory($portable, $zip, [IO.Compression.CompressionLevel]::Optimal, $false)
$setup = Join-Path $destination "Project-IV-Setup-$Version.exe"
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$icon = Join-Path $PSScriptRoot 'src\Launcher\Assets\Prime.ico'
$cover = Join-Path $PSScriptRoot 'assets\cover.png'
$installerLicense = Join-Path $PSScriptRoot 'licenses\Project2099-Installer-BSD-3-Clause.txt'
$source = Join-Path $PSScriptRoot 'src\Installer.cs'
$packageSource = Join-Path $PSScriptRoot 'src\InstallPackage.cs'
$manifest = Join-Path $destination ('.package-' + [Guid]::NewGuid().ToString('N') + '.txt')
$payloadName = Split-Path -Leaf $zip
$payloadUrl = [uri]($PayloadBaseUrl.AbsoluteUri.TrimEnd('/') + "/v$Version/$payloadName")
if ($payloadUrl.Scheme -ne 'https' -and !($payloadUrl.IsLoopback -and $payloadUrl.Scheme -eq 'http')) { throw 'Payload downloads require HTTPS.' }
$expandedBytes = (Get-ChildItem -LiteralPath $portable -Recurse -File | Measure-Object Length -Sum).Sum
$framework = Split-Path -Parent $compiler
try {
    [IO.File]::WriteAllLines($manifest, @($Version, (Get-FileHash -LiteralPath $zip).Hash, $payloadName,
        [string](Get-Item -LiteralPath $zip).Length, [string][long]$expandedBytes, $payloadUrl.AbsoluteUri), [Text.Encoding]::ASCII)
    & $compiler /nologo /target:winexe /platform:x64 /optimize+ /utf8output `
        /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:Microsoft.CSharp.dll `
        /reference:System.IO.Compression.dll /reference:System.Web.Extensions.dll /reference:System.Net.Http.dll `
        "/reference:$framework\WPF\PresentationFramework.dll" "/reference:$framework\WPF\PresentationCore.dll" `
        "/reference:$framework\WPF\WindowsBase.dll" "/reference:$framework\System.Xaml.dll" `
        "/win32icon:$icon" "/resource:$cover,ProjectIV.Cover" "/resource:$manifest,ProjectIV.Package" "/resource:$installerLicense,ProjectIV.InstallerLicense" `
        "/out:$setup" $source $packageSource (Join-Path $PSScriptRoot 'src\SetupLanguage.cs') (Join-Path $PSScriptRoot 'src\PayloadDownload.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Installer build failed.' }
} finally {
    if (Test-Path -LiteralPath $manifest -PathType Leaf) { Remove-Item -LiteralPath $manifest }
}

Get-FileHash -LiteralPath $setup, $zip |
    ForEach-Object { "{0}  {1}" -f $_.Hash.ToLowerInvariant(), (Split-Path -Leaf $_.Path) } |
    Set-Content -LiteralPath (Join-Path $destination 'SHA256SUMS.txt') -Encoding ascii
Write-Output $setup, $zip
