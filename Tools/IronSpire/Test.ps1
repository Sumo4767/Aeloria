param([Parameter(Mandatory=$true)][string]$Unity)
$ErrorActionPreference='Stop'
$repo=(Resolve-Path "$PSScriptRoot/../..").Path
$token=[guid]::NewGuid().ToString("N")
$trial=Join-Path ([IO.Path]::GetTempPath()) "Iron-$token"
New-Item -ItemType Directory -Path $trial | Out-Null
foreach($d in 'Assets','Packages','ProjectSettings'){
    Copy-Item -LiteralPath "$repo/$d" -Destination $trial -Recurse
}
$main="$trial/Assets/Scripts/AeloriaCampaign.cs"
[IO.File]::WriteAllText($main,[IO.File]::ReadAllText($main).Replace("Aeloria.Solvath.World.","Aeloria.IsolatedSmoke.$token."))
Copy-Item -LiteralPath "$PSScriptRoot/IronSmoke.cs" -Destination "$trial/Assets/Scripts/"
$log=Join-Path $trial "smoke.log"
Write-Output "Isolated project and log in $trial"
$process=Start-Process -FilePath $Unity -ArgumentList "-batchmode -nographics -projectPath `"$trial`" -executeMethod Aeloria.AeloriaCampaign.Smoke -logFile `"$log`"" -WindowStyle Hidden -Wait -PassThru
Select-String -Path $log -Pattern '^IRON '
if($process.ExitCode -ne 0 -or !(Select-String -Path $log -Pattern '^IRON PASS')){throw "Check $log"}
