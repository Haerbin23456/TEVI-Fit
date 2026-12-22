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
    Invoke-Checked $compiler @('/nologo','/target:winexe','/r:System.Windows.Forms.dll','/r:System.Drawing.dll','/r:System.IO.Compression.dll','/r:System.IO.Compression.FileSystem.dll',"/out:$out\Setup.exe",'src\Installer\Setup.cs','src\Installer\Window.cs')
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
        Copy-Item LICENSE $bundle
        Copy-Item tools\build.ps1 "$bundle\tools"
        foreach($file in Get-ChildItem src,tests -Recurse -File -Filter *.cs) {
            $target=Join-Path $bundle $file.FullName.Substring($root.Length+1)
            New-Item -ItemType Directory -Force (Split-Path -Parent $target) | Out-Null
            Copy-Item -LiteralPath $file.FullName -Destination $target
        }
        Compress-Archive "$bundle\*" artifacts\TEVI-Fit-dev.zip -Force
        Compress-Archive -Path "$bundle\Setup.exe","$bundle\TEVIFit.dll","$bundle\docs","$bundle\LICENSE" -DestinationPath artifacts\TEVI-Fit-player.zip -Force
        Compress-Archive -Path "$bundle\TEVIFit.dll","$bundle\docs","$bundle\LICENSE" -DestinationPath artifacts\TEVI-Fit-plugin.zip -Force
        Write-Output 'Packaged developer, player and plugin ZIPs'
    }
} finally { Pop-Location }
