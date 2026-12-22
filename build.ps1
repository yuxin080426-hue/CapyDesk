$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
$fx = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"
& "$fx\csc.exe" /nologo /utf8output /codepage:65001 /target:winexe /resource:Lift.pcm /resource:Boom.pcm /resource:Petal.pcm /resource:Rain.pcm /resource:Winter.png /resource:Wardrobe.png /resource:Hair.png /resource:Smooth.png /resource:Paws.png /resource:Kit.png /resource:Props.png /resource:Rooms.png /resource:Treats.png /optimize+ /platform:x64 /win32icon:CapyDesk.ico /out:CapyDesk.exe "/r:$fx\WPF\WindowsBase.dll" "/r:$fx\WPF\PresentationCore.dll" "/r:$fx\WPF\PresentationFramework.dll" "/r:System.Xaml.dll" /r:System.Runtime.Serialization.dll /r:System.Security.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll *.cs
if ($LASTEXITCODE) { throw 'Build failed' }
} finally { Pop-Location }
