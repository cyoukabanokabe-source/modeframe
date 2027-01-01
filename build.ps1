$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
New-Item build -ItemType Directory -Force | Out-Null
& "$fx\csc.exe" /nologo /target:winexe /optimize+ /codepage:65001 /win32icon:mode.ico /out:build\ModeFrame.exe /lib:"$fx\WPF" /r:System.IO.Compression.dll,System.Runtime.Serialization.dll,UIAutomationClient.dll,UIAutomationTypes.dll,WindowsBase.dll ModeFrame.cs Labels.cs LocalFiles.cs Target.cs Settings.cs Support.cs Overlay.cs UpdateKey.cs UpdatePackage.cs UpdateTransport.cs Updater.cs UpdateUI.cs
if($LASTEXITCODE){throw 'Build failed'}
