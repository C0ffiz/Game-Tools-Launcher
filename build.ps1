# Builds Game Tools Launcher into bin\GameToolsLauncher.exe (a single file).
#  1. nucleo.dll (light LoL client, C++): needs Visual Studio Build Tools with the C++ workload. Skipped with -NoLightClient
#     or when the tools are missing (the program then runs without the light client).
#  2. GameToolsLauncher.exe (C#): uses the .NET Framework 4.8 compiler that ships with Windows; the icon, nucleo.dll and
#     the client scripts are embedded in the exe.
param([switch]$NoLightClient)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot; $bin = Join-Path $root 'bin'; New-Item -ItemType Directory -Force $bin | Out-Null
$dll = Join-Path $bin 'nucleo.dll'; Remove-Item $dll -ErrorAction SilentlyContinue

if (-not $NoLightClient) {
  $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
  $vs = if (Test-Path $vswhere) { & $vswhere -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath | Select-Object -First 1 }
  if ($vs) {
    $bat = Join-Path $bin 'nucleo.cmd'
    @(
      '@echo off'
      "call `"$vs\VC\Auxiliary\Build\vcvars64.bat`" >nul 2>&1"
      "cl /nologo /LD /O2 /MT /EHsc /std:c++20 /utf-8 /W3 /I `"$root\third_party\cef`" `"$root\src\lol\nucleo.cpp`" /Fo`"$bin\\`" /Fe`"$dll`" /link /DEF:`"$root\src\lol\nucleo.def`" kernel32.lib user32.lib"
    ) | Set-Content -Encoding ASCII $bat
    cmd /c "`"$bat`""; if ($LASTEXITCODE -ne 0) { throw 'nucleo.dll failed to build' }
  } else { Write-Warning 'Visual Studio Build Tools (C++) not found: building without the light client.' }
}

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$res = @("/resource:$root\assets\gtl.ico,gtl.ico")
$res += Get-ChildItem "$root\src\lol\*" -Include *.js, *.txt | ForEach-Object { "/resource:$($_.FullName),lol.$($_.Name)" }
if (Test-Path $dll) { $res += "/resource:$dll,lol.nucleo.dll" }
$refs = 'System.Web.Extensions.dll', 'System.Management.dll', 'System.ServiceProcess.dll', 'System.Security.dll', 'Microsoft.VisualBasic.dll' | ForEach-Object { "/r:$_" }
& $csc /nologo /optimize+ /codepage:65001 /platform:x64 /target:winexe "/win32icon:$root\assets\gtl.ico" "/out:$bin\GameToolsLauncher.exe" $refs $res "$root\src\*.cs"
if ($LASTEXITCODE -ne 0) { throw 'GameToolsLauncher.exe failed to build' }
Get-Item "$bin\GameToolsLauncher.exe" | Select-Object Name, Length, LastWriteTime
