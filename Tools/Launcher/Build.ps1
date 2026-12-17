param([switch]$Test,[string]$FixtureZip)
$ErrorActionPreference='Stop'
$base=$PSScriptRoot
$csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if(!(Test-Path -LiteralPath $csc)){throw 'The 64-bit .NET Framework C# compiler was not found.'}
$out=Join-Path $base 'out'
New-Item -ItemType Directory -Path $out -Force | Out-Null
$refs=@('/reference:System.dll','/reference:System.Core.dll','/reference:System.Drawing.dll',
        '/reference:System.Windows.Forms.dll','/reference:System.Net.Http.dll',
        '/reference:System.IO.Compression.dll','/reference:System.Web.Extensions.dll')
$sources=@((Join-Path $base 'Launcher.cs'),(Join-Path $base 'ReleaseInstall.cs'))
$exe=Join-Path $out 'AeloriaLauncher.exe'
& $csc /nologo /warnaserror+ /optimize+ /utf8output /platform:x64 /target:winexe /main:AeloriaLauncher.Entry "/out:$exe" @refs @sources
if($LASTEXITCODE -ne 0){throw 'Launcher compilation failed.'}
Get-Item -LiteralPath $exe | Select-Object FullName,Length
if($Test){
  $testExe=Join-Path $out 'AeloriaLauncher.Tests.exe'
  & $csc /nologo /warnaserror+ /optimize+ /utf8output /platform:x64 /target:exe /define:LAUNCHER_TEST /main:AeloriaLauncher.LauncherTests "/out:$testExe" @refs @sources (Join-Path $base 'Launcher.Tests.cs')
  if($LASTEXITCODE -ne 0){throw 'Launcher test compilation failed.'}
  if($FixtureZip){ & $testExe (Resolve-Path -LiteralPath $FixtureZip).Path }
  else { & $testExe }
  if($LASTEXITCODE -ne 0){throw 'Launcher tests failed.'}
}
