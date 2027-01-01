# COLOR-005. Run with PowerShell 7. Live mode only reads local performance counters.
param(
    [ValidateSet('live','cached','paint','locate','name','find','miss','menu','settings','show','showperiodic','showcollect')]
    [string]$Step='live',
    [ValidateRange(1,100000)][int]$Count=120,
    [ValidateRange(1,3600)][int]$IntervalSeconds=30
)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
Set-Location $root
New-Item -ItemType Directory -Path build -Force | Out-Null
$file="build\COLOR005-$Step-$(Get-Date -Format yyyyMMdd-HHmmss).csv"
if($Step -ne 'live'){
    $fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
    & "$fx\csc.exe" /nologo /target:exe /main:MemoryProbe /optimize+ /codepage:65001 /win32icon:mode.ico /out:build\MemoryProbe.exe /lib:"$fx\WPF" /r:System.IO.Compression.dll,System.Runtime.Serialization.dll,UIAutomationClient.dll,UIAutomationTypes.dll,WindowsBase.dll ModeFrame.cs Labels.cs LocalFiles.cs Target.cs Settings.cs Support.cs Overlay.cs UpdateKey.cs UpdatePackage.cs UpdateTransport.cs Updater.cs UpdateUI.cs tests\MemoryProbe.cs
    if($LASTEXITCODE){throw 'Build failed'}
    $test=Start-Process -FilePath "$pwd\build\MemoryProbe.exe" -ArgumentList $Step,"$Count" -WindowStyle Hidden -RedirectStandardOutput $file -PassThru
    if(!$test.HasExited){try{$test.PriorityClass='BelowNormal'}catch{if(!$test.HasExited){throw}}}
    $test.WaitForExit()
    if($test.ExitCode -ne 0){throw "Probe failed: $Step"}
    Get-Content $file -Tail 3
    return
}
if(-not ('AppGui' -as [type])){
    Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class AppGui {
    [DllImport("user32.dll")] public static extern int GetGuiResources(IntPtr h, int flags);
}
'@
}
function Get-AppSample($p){
    $p.Refresh()
    if($p.HasExited){throw 'Application exited during measurement'}
    $clr=Get-CimInstance Win32_PerfFormattedData_NETFramework_NETCLRMemory -Filter "ProcessID=$($p.Id)" |
        Select-Object -First 1
    if(!$clr){throw "CLR counters unavailable"}
    [pscustomobject]@{
        time=Get-Date -Format 'yyyy-MM-dd HH:mm:ss'
        age=[int]((Get-Date)-$p.StartTime).TotalSeconds
        pid=$p.Id
        ws=[math]::Round($p.WorkingSet64/1MB,2)
        private=[math]::Round($p.PrivateMemorySize64/1MB,2)
        cpu=$p.CPU
        handles=$p.HandleCount
        threads=$p.Threads.Count
        gdi=[AppGui]::GetGuiResources($p.Handle,0)
        user=[AppGui]::GetGuiResources($p.Handle,1)
        clr=[math]::Round($clr.NumberTotalcommittedBytes/1MB,2)
        loh=[math]::Round($clr.LargeObjectHeapsize/1MB,2)
        gc0=$clr.NumberGen0Collections
        gc2=$clr.NumberGen2Collections
        window=($p.MainWindowHandle -ne 0)
    }
}

$p=Get-Process ModeFrame
if(@($p).Count -ne 1 -or $p.Path -ne "$pwd\build\ModeFrame.exe"){throw 'Start this build first'}
$sw=[Diagnostics.Stopwatch]::StartNew()
foreach($i in 0..$Count){
    $delay=1000L*$IntervalSeconds*$i-$sw.ElapsedMilliseconds
    if($delay -gt 0){Start-Sleep -Milliseconds $delay}
    $row=Get-AppSample $p
    $row|Export-Csv $file -NoTypeInformation -Append
    if($i%30 -eq 0){$row|ConvertTo-Json -Compress}
}
