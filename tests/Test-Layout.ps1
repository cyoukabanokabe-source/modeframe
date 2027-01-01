$ErrorActionPreference='Stop'
Set-Location (Split-Path -Parent $PSScriptRoot)
$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
New-Item -ItemType Directory -Force -Path build\layout|Out-Null
& "$fx\csc.exe" /nologo /target:exe /main:LayoutChecks /optimize+ /codepage:65001 /win32icon:mode.ico /out:build\layout\LayoutChecks.exe /lib:"$fx\WPF" /r:System.IO.Compression.dll,System.Runtime.Serialization.dll,UIAutomationClient.dll,UIAutomationTypes.dll,WindowsBase.dll ModeFrame.cs Labels.cs LocalFiles.cs Target.cs Settings.cs Support.cs Overlay.cs UpdateKey.cs UpdatePackage.cs UpdateTransport.cs Updater.cs UpdateUI.cs tests\LayoutChecks.cs
if($LASTEXITCODE){throw 'Build failed'}
$bad=0
foreach($lang in 'ja-JP','en-US','zh-CN','zh-TW','ko-KR'){
    & .\build\layout\LayoutChecks.exe $lang
    if($LASTEXITCODE){$bad++}
}
if($bad){throw "$bad layout(s) failed"}
