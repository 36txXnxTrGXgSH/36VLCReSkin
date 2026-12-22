# Compile 36VLCReSkin.exe avec le compilateur C# fourni par Windows. Rien a installer.
$ErrorActionPreference = 'Stop'; $ici = $PSScriptRoot
$net = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
if (-not (Test-Path "$ici\src\icone.ico")) { & "$ici\outils\icone.ps1" }
$refs = "$net\WPF\PresentationCore.dll","$net\WPF\PresentationFramework.dll","$net\WPF\WindowsBase.dll","$net\WPF\UIAutomationProvider.dll","$net\System.Xaml.dll","$net\System.Web.Extensions.dll","$net\System.Windows.Forms.dll" | ForEach-Object { "/r:$_" }
& "$net\csc.exe" /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ /out:"$ici\36VLCReSkin.exe" /win32icon:"$ici\src\icone.ico" /win32manifest:"$ici\src\app.manifest" "/resource:$ici\src\styles.xaml,styles.xaml" "/resource:$ici\src\icone.ico,icone.ico" $refs "$ici\src\*.cs"
if ($LASTEXITCODE -ne 0) { exit 1 }
Write-Output "OK : $ici\36VLCReSkin.exe"
