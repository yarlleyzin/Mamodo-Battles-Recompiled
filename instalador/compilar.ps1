# Compila o instalador com o compilador do proprio Windows, levando o kit dentro. Uso: compilar.ps1 kit.zip saida.exe
param([string]$kit, [string]$saida)
$fw = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"; $r = Split-Path $PSScriptRoot
& "$fw\csc.exe" /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ "/out:$saida" "/win32icon:$r\launcher\icone.ico" "/win32manifest:$PSScriptRoot\app.manifest" "/resource:$kit,kit.zip" "/resource:$r\docs\images\banner.jpg,banner.jpg" `
  /r:"$fw\WPF\PresentationFramework.dll" /r:"$fw\WPF\PresentationCore.dll" /r:"$fw\WPF\WindowsBase.dll" /r:"$fw\System.Xaml.dll" /r:"$fw\WPF\UIAutomationProvider.dll" /r:"$fw\WPF\UIAutomationTypes.dll" /r:System.Windows.Forms.dll /r:Microsoft.CSharp.dll /r:System.Core.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll "$PSScriptRoot\Instalador.cs"
exit $LASTEXITCODE
