param([Parameter(Mandatory=$true)][string]$GamePath)
$ErrorActionPreference = 'Stop'
$managed = Join-Path $GamePath 'Probably Stolen_Data/Managed'
$compiler = Join-Path (Split-Path (Get-Command dotnet).Source) "sdk/$(dotnet --version)/Roslyn/bincore/csc.dll"
$libraries = 'mscorlib','netstandard','System','System.Core','0Harmony','Assembly-CSharp',
    'UnityEngine.CoreModule','UnityEngine.InputLegacyModule','UnityEngine.UI','Unity.TextMeshPro',
    'UnityEngine.TextRenderingModule','UnityEngine.UIModule','UnityEngine','UnityEngine.JSONSerializeModule'
$references = foreach ($library in $libraries) { "/reference:$managed/$library.dll" }
$target = Join-Path $PSScriptRoot 'dist/TradeJournal'
New-Item -ItemType Directory -Path $target -Force | Out-Null
dotnet $compiler /nologo /nostdlib /target:library /optimize+ /define:TIMELINE "/out:$target/TradeJournal.dll" $references "$PSScriptRoot/src/DeskUI.cs" "$PSScriptRoot/src/TradeJournal.cs" "$PSScriptRoot/src/Dial.cs"
if ($LASTEXITCODE -ne 0) { throw 'Compilation failed' }
Copy-Item -LiteralPath "$PSScriptRoot/manifest.xml" -Destination $target
