# WPF thumbnail cache for the in-app scene chooser, compiled at packaging time.
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore
$dest=Join-Path $PSScriptRoot 'Web\thumbs'
[void][IO.Directory]::CreateDirectory($dest)
function Write-PrimeThumbnail([string]$Source,[int]$Width,[string]$Name){
    $img=[System.Windows.Media.Imaging.BitmapImage]::new()
    $img.BeginInit()
    $img.CacheOption=[System.Windows.Media.Imaging.BitmapCacheOption]::OnLoad
    $img.UriSource=[Uri]::new((Resolve-Path -LiteralPath $Source).Path)
    $img.DecodePixelWidth=$Width
    $img.EndInit()
    $encoder=[System.Windows.Media.Imaging.PngBitmapEncoder]::new()
    $encoder.Frames.Add([System.Windows.Media.Imaging.BitmapFrame]::Create($img))
    $stream=[IO.File]::Create((Join-Path $dest $Name))
    try{$encoder.Save($stream)}finally{$stream.Dispose()}
}
foreach($entry in Get-ChildItem (Join-Path $PSScriptRoot 'Web\cast') -File -Filter '*.png'){
    Write-PrimeThumbnail $entry.FullName 240 $entry.Name
}
foreach($scene in @('keys','city','motel','airport','boulevard')){
    Write-PrimeThumbnail (Join-Path $PSScriptRoot "Web\media\$scene.jpg") 304 "$scene.png"
}
Write-PrimeThumbnail (Join-Path $PSScriptRoot 'Web\media\project-iv.png') 480 'brand.png'
Write-PrimeThumbnail (Join-Path $PSScriptRoot 'Web\media\avatar.png') 104 'avatar.png'

