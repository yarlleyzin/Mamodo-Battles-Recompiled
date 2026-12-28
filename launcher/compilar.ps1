# Compila o launcher com o compilador do proprio Windows (.NET Framework 4.x)
$fw="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"; $out="$PSScriptRoot\..\Mamodo Battles Recompiled.exe"
& "$fw\csc.exe" /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ "/out:$out" "/win32icon:$PSScriptRoot\icone.ico" "/win32manifest:$PSScriptRoot\app.manifest" /r:"$fw\WPF\PresentationFramework.dll" /r:"$fw\WPF\PresentationCore.dll" /r:"$fw\WPF\WindowsBase.dll" /r:"$fw\System.Xaml.dll" "$PSScriptRoot\Core.cs" "$PSScriptRoot\Recursos.cs" "$PSScriptRoot\Ui.cs"
"saida $LASTEXITCODE"
