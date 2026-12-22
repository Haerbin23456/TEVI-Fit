[CmdletBinding()]
param(
    [string]$Game = "${env:ProgramFiles(x86)}\Steam\steamapps\common\TEVI",
    [string]$Loader,
    [switch]$Test,
    [switch]$Package
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (!$Loader) {
    $Loader = $Game
    if (!(Test-Path "$Loader\BepInEx\core\BepInEx.dll")) {
        throw 'Specify -Loader with the folder containing BepInEx\core.'
    }
}
$compiler = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$wpf = Join-Path (Split-Path -Parent $compiler) WPF
function Invoke-Checked([string]$Program,[string[]]$Arguments) {
    & $Program @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$Program exited $LASTEXITCODE" }
}
Push-Location $root
try {
    $out = (New-Item -ItemType Directory -Force artifacts\bin).FullName
    $managed = (Resolve-Path -LiteralPath "$Game\TEVI_Data\Managed").Path
    $core = (Resolve-Path -LiteralPath "$Loader\BepInEx\core").Path
    $refs = 'Assembly-CSharp','Assembly-CSharp-firstpass','Unity.TextMeshPro','UnityEngine','UnityEngine.UI','UnityEngine.UIModule','UnityEngine.IMGUIModule','UnityEngine.CoreModule','netstandard','mscorlib','System','System.Core' | ForEach-Object { "/r:$managed\$_.dll" }
    $refs += "/r:$core\BepInEx.dll","/r:$core\0Harmony.dll"
    $render = @(Get-ChildItem src\Rendering -File -Filter *.cs | Sort-Object Name | ForEach-Object FullName)
    $plugin = @(Get-ChildItem src\Plugin -File -Recurse -Filter *.cs | Sort-Object FullName | ForEach-Object FullName)
    Invoke-Checked $compiler (@('/nologo','/noconfig','/nostdlib','/optimize+','/target:library','/define:GAME',"/out:$out\TEVIFit.dll") + $refs + $render + $plugin)
    # Developer-only dependencies. Players never download these separately.
    $deps = (New-Item -ItemType Directory -Force artifacts\deps).FullName
    function Get-VerifiedArchive([string]$Name, [string]$Url, [string]$Hash) {
        $file = Join-Path $deps $Name
        if (!(Test-Path -LiteralPath $file)) {
            Invoke-WebRequest -UseBasicParsing -Uri $Url -OutFile $file
        }
        if ((Get-FileHash -Algorithm SHA256 -LiteralPath $file).Hash -ne $Hash) {
            throw "Invalid archive: $file. Replace it with the original from $Url."
        }
        return "/resource:$file,$Name"
    }
    $loaderResource = Get-VerifiedArchive 'BepInEx_win_x64_5.4.23.6.zip' 'https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.6/BepInEx_win_x64_5.4.23.6.zip' '6C57A714A892EFB4E9E1FEF63D608A3391F30EC984031C465404E4EE381A0755'
    $sourceResource = Get-VerifiedArchive 'UnityDoorstop-4.6.0.zip' 'https://codeload.github.com/NeighTools/UnityDoorstop/zip/refs/tags/v4.6.0' '95A3D62F5CB2FC792F1DFC61E6B09F78E685E0966401E6F9E6FA58540249E0EA'
    Invoke-Checked $compiler @('/nologo','/target:winexe',
        $loaderResource,$sourceResource,"/resource:$out\TEVIFit.dll,TEVIFit.dll",
        '/resource:LICENSE,LICENSE','/resource:THIRD-PARTY-NOTICES.txt,THIRD-PARTY-NOTICES.txt',
        '/win32manifest:src\Installer\Setup.manifest','/resource:src\Installer\Window.xaml,Window.xaml','/r:System.Xaml.dll',"/r:$wpf\WindowsBase.dll","/r:$wpf\PresentationCore.dll","/r:$wpf\PresentationFramework.dll",'/r:System.IO.Compression.dll','/r:System.IO.Compression.FileSystem.dll',"/out:$out\Setup.exe",'src\Installer\Setup.cs','src\Installer\Window.cs')
    Write-Output "Built $out"
    if ($Test -or $Package) {
        $bin = (New-Item -ItemType Directory -Force artifacts\tests).FullName
        foreach ($name in 'Test','TestFx','TestChoices','RenderPlanTests') {
            $files = switch ($name) {
                TestChoices {'src\Plugin\Menu\Choices.cs'}
                RenderPlanTests {'src\Rendering\RenderPlan.cs'}
                TestFx {'/define:GAME'; $render}
                default {$render}
            }
            Invoke-Checked $compiler (@('/nologo',"/out:$bin\$name.exe","tests\$name.cs") + @($files))
            Invoke-Checked "$bin\$name.exe" @() | Tee-Object "$bin\$name.txt" | Select-Object -Last 1
        }
        if (Test-Path -LiteralPath 'archive\v04\testengine\Assembly-CSharp.dll') {
            $lab = (New-Item -ItemType Directory -Force artifacts\menu).FullName
            Copy-Item 'archive\v04\testengine\*.dll' $lab -Exclude 'TEVIFit.dll' -Force
            Copy-Item "$out\TEVIFit.dll" $lab -Force
            Invoke-Checked $compiler @('/nologo',"/r:$lab\BepInEx.dll","/r:$lab\TEVIFit.dll","/r:$lab\Assembly-CSharp.dll","/r:$lab\UnityEngine.CoreModule.dll","/r:$lab\UnityEngine.dll","/r:$managed\netstandard.dll","/out:$lab\Menu.exe",'tests\MenuIntegration.cs')
            Push-Location $lab
            try { Invoke-Checked "$lab\Menu.exe" @($managed) | Tee-Object "$bin\Menu.txt" | Select-Object -Last 1 } finally { Pop-Location }
        } else { Write-Warning 'Local engine fixture unavailable. Menu integration skipped.' }
    }
    if ($Package) {
        # Only ship reviewed file types from these paths. Never recurse over the project root.
        $bundle = Join-Path $root ('artifacts\package-'+[guid]::NewGuid().ToString('N'))
        New-Item -ItemType Directory -Path "$bundle\tools","$bundle\docs" | Out-Null
        Copy-Item "$out\TEVIFit.dll","$out\Setup.exe" $bundle
        Copy-Item docs\*.txt "$bundle\docs"
        Copy-Item LICENSE,THIRD-PARTY-NOTICES.txt $bundle
        Copy-Item tools\build.ps1 "$bundle\tools"
        foreach($file in Get-ChildItem src,tests -Recurse -File -Filter *.cs) {
            $target=Join-Path $bundle $file.FullName.Substring($root.Length+1)
            New-Item -ItemType Directory -Force (Split-Path -Parent $target) | Out-Null
            Copy-Item -LiteralPath $file.FullName -Destination $target
        }
        Copy-Item src\Installer\Setup.manifest,src\Installer\Window.xaml "$bundle\src\Installer"
        Compress-Archive "$bundle\*" artifacts\TEVI-Fit-dev.zip -Force
        Copy-Item "$bundle\Setup.exe" artifacts\Setup.exe -Force
        Compress-Archive -Path "$bundle\TEVIFit.dll","$bundle\docs","$bundle\LICENSE" -DestinationPath artifacts\TEVI-Fit-plugin.zip -Force
        Write-Output 'Packaged standalone Setup.exe, developer ZIP and plugin ZIP'
    }
} finally { Pop-Location }
