# Local test build: replace only dialogs and the login registry with test doubles.
$ErrorActionPreference='Stop'
Set-Location (Split-Path -Parent $PSScriptRoot)
$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$dest=New-Item -ItemType Directory -Force -Path 'build\Security checks'
foreach($unit in 'ModeFrame.cs','Settings.cs','Support.cs','LocalFiles.cs'){
    $text=Get-Content -LiteralPath $unit -Encoding utf8 -Raw
    $text=$text.Replace('MessageBox.Show(', 'TestPrompt.Show(').Replace('Registry.CurrentUser.', 'TestHive.CurrentUser.')
    if($text -match 'Registry\.CurrentUser|MessageBox\.Show'){throw 'Unexpected system access'}
    if($unit -eq 'LocalFiles.cs'){
        $text=$text.Replace('if(File.Exists(path)){','if(SecurityChecks.Interrupt)Environment.Exit(73); if(File.Exists(path)){')
    }
    Set-Content -LiteralPath (Join-Path $dest.FullName $unit) -Value $text -Encoding utf8
}
& "$fx\csc.exe" /nologo /target:exe /main:SecurityChecks /optimize+ /codepage:65001 "/out:$($dest.FullName)\SecurityChecks.exe" /lib:"$fx\WPF" /r:System.IO.Compression.dll,System.Runtime.Serialization.dll,UIAutomationClient.dll,UIAutomationTypes.dll,WindowsBase.dll "$($dest.FullName)\ModeFrame.cs" "$($dest.FullName)\Settings.cs" "$($dest.FullName)\Support.cs" Labels.cs Overlay.cs UpdateKey.cs UpdatePackage.cs UpdateTransport.cs Updater.cs UpdateUI.cs "$($dest.FullName)\LocalFiles.cs" Target.cs tests\SecurityChecks.cs
if($LASTEXITCODE){throw 'Build failed'}
& "$($dest.FullName)\SecurityChecks.exe"
if($LASTEXITCODE){throw 'Test failed'}
