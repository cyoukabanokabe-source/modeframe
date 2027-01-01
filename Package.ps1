$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
Push-Location $PSScriptRoot
try {
    $exe='build/ModeFrame.exe'
    if((Get-Item $exe).VersionInfo.FileVersion -ne '0.9.0.0'){throw 'Check version'}
    $shared=@('LICENSE','README.md','settings.png','help.png','guide.png','lang/template.txt')
    $src=@('BUILD.md','build.ps1','Package.ps1','mode.ico','ModeFrame.cs','Target.cs','LocalFiles.cs','Labels.cs','Settings.cs','Support.cs','Overlay.cs','UpdateKey.cs','UpdatePackage.cs','UpdateTransport.cs','Updater.cs','UpdateUI.cs',
        'tests/Test-Security.ps1','tests/SecurityChecks.cs','tests/Test-Layout.ps1','tests/LayoutChecks.cs','tests/UpdateChecks.cs','tests/Test-Update.ps1','tests/MemoryProbe.cs','tests/Measure-Memory.ps1')
    $dir=(New-Item 'releases/0.9.0' -ItemType Directory).FullName
    $sums=@()
    foreach($kind in 'windows','source'){
        $file="ModeFrame-0.9.0-$kind.zip"
        $path=Join-Path $dir $file
        $list=if($kind -eq 'windows'){$shared+@($exe)}else{$shared+$src}
        $zip=[IO.Compression.ZipFile]::Open($path,'Create')
        try{
            foreach($item in $list){
                $name=if($item -eq $exe){'ModeFrame.exe'}else{$item}
                $inputFile=Get-Item -LiteralPath $item
                if($inputFile.Attributes -band [IO.FileAttributes]::ReparsePoint){throw $item}
                [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$inputFile.FullName,$name)
            }
        }finally{$zip.Dispose()}
        $sums+=(Get-FileHash $path).Hash+"  $file"
    }
    $sums+=(Get-FileHash $exe).Hash+'  ModeFrame.exe'
    $sums|Set-Content (Join-Path $dir 'SHA256SUMS.txt') -Encoding ascii
    $sums
}finally{Pop-Location}
