$ErrorActionPreference = "Stop"
$csc = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    throw "未找到 .NET Framework csc.exe: $csc"
}
$out = Join-Path $PSScriptRoot "MotionMediaSaver.exe"
& $csc /target:winexe /utf8output /optimize+ /out:$out /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll (Join-Path $PSScriptRoot "Program.cs")
if ($LASTEXITCODE -ne 0) {
    throw "编译失败，退出码: $LASTEXITCODE"
}
Get-Item $out | Select-Object Name, Length
