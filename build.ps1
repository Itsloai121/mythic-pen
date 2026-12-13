# Builds Mythic Pen with the C# compiler that ships in Windows, after running the tests.
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$net = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$refs = @("$net\WPF\PresentationCore.dll", "$net\WPF\PresentationFramework.dll", "$net\WPF\WindowsBase.dll",
          "$net\System.Xaml.dll", 'System.dll', 'System.Core.dll', 'System.Drawing.dll', 'System.Windows.Forms.dll') |
        ForEach-Object { "/reference:$_" }
$src = Get-ChildItem src\*.cs | ForEach-Object { $_.FullName }
$tests = Get-ChildItem tests\*.cs | ForEach-Object { $_.FullName }
New-Item -ItemType Directory -Force build | Out-Null

& "$net\csc.exe" /nologo /warn:4 /target:exe /out:build\Tests.exe /main:MythicPen.Tests /win32manifest:app.manifest $refs $src $tests
if ($LASTEXITCODE) { throw 'The tests did not compile.' }
& .\build\Tests.exe
if ($LASTEXITCODE) { throw 'Some tests failed.' }

if (Test-Path src\App.cs) {
    & "$net\csc.exe" /nologo /warn:4 /optimize+ /target:winexe "/out:Mythic Pen.exe" /main:MythicPen.App /win32manifest:app.manifest /win32icon:assets\MythicPen.ico $refs $src
    if ($LASTEXITCODE) { throw 'Mythic Pen did not compile.' }
    'Built: Mythic Pen.exe'
}
