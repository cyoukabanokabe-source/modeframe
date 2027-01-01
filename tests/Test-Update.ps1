# Compile an isolated update client. No production credentials, user settings, network or startup registration.
$ErrorActionPreference='Stop'
Set-Location (Split-Path -Parent $PSScriptRoot)
$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$dest=New-Item -ItemType Directory -Force -Path ("build\update-"+[Guid]::NewGuid().ToString("N"))
$code=Get-Content Updater.cs -Raw -Encoding utf8
$code=$code.Replace('Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)','AppDomain.CurrentDomain.BaseDirectory').Replace('Local\ModeFrame-26B0131E','Local\ModeFrame-Test-'+[Guid]::NewGuid().ToString("N"))
if($code -match 'SpecialFolder.LocalApplicationData|Local\\ModeFrame-26B0131E'){throw 'Isolation failed'}
Set-Content "$dest\Updater.cs" -Value $code -Encoding utf8
'using System.IO; static partial class Updates { internal static string PublicKey=File.Exists("fixture-key.txt")?File.ReadAllText("fixture-key.txt"):File.Exists("../fixture-key.txt")?File.ReadAllText("../fixture-key.txt"):null; }'|Set-Content "$dest\Key.cs" -Encoding utf8
(Get-Content ModeFrame.cs -Raw -Encoding utf8).Replace('AssemblyVersion("0.9.0.0")','AssemblyVersion("0.9.1.0")')|Set-Content "$dest\Next.cs" -Encoding utf8
$common=@('/nologo','/optimize+','/codepage:65001',"/lib:$fx\WPF",'/r:System.IO.Compression.dll,System.Runtime.Serialization.dll,UIAutomationClient.dll,UIAutomationTypes.dll,WindowsBase.dll','Labels.cs','LocalFiles.cs','Target.cs','Settings.cs','Support.cs','Overlay.cs','UpdateUI.cs','UpdateTransport.cs','UpdatePackage.cs',"$dest\Updater.cs","$dest\Key.cs")
& "$fx\csc.exe" /target:winexe "/out:$dest\fixture.exe" @common "$dest\Next.cs"
if($LASTEXITCODE){throw 'fixture build failed'}
& "$fx\csc.exe" /target:exe /main:UpdateChecks "/out:$dest\ModeFrame.exe" @common ModeFrame.cs tests\UpdateChecks.cs
if($LASTEXITCODE){throw 'test build failed'}
New-Item -ItemType Directory "$dest\ModeFrame"|Out-Null
$settings="$dest\ModeFrame\caption.txt"
'44659','15890966','1','1','0'|Set-Content $settings -Encoding ascii
$hash=(Get-FileHash $settings).Hash
$old=(Get-FileHash "$dest\ModeFrame.exe").Hash
& "$dest\ModeFrame.exe"
if($LASTEXITCODE){throw 'test failed'}
if((Get-Content "$dest\ModeFrame\update-mode.txt" -Raw) -ne '3'){throw 'fixture policy outside sandbox'}
for($i=0;$i -lt 100;$i++){
    if(Test-Path "$dest\.ModeFrame-update\ModeFrame\update-history.txt"){break}
    Start-Sleep -Milliseconds 100
}
if((Get-FileHash $settings).Hash -ne $hash -or (Get-FileHash "$dest\ModeFrame.exe").Hash -ne (Get-FileHash "$dest\fixture.exe").Hash -or (Get-FileHash "$dest\.ModeFrame-update\previous.exe").Hash -ne $old){throw 'update or backup failed'}
$next=Start-Process -Wait -PassThru -WindowStyle Hidden -FilePath "$dest\ModeFrame.exe" -ArgumentList '--check-update'
if($next.ExitCode){throw 'next start failed'}
'PASS exit, replacement, previous executable, unchanged settings and next launch'
