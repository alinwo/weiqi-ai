$ErrorActionPreference = 'Stop'
# 快速编译（带 --pro / --donate 命令行测试用）。v2.5 起无激活码。
$proj = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$csc  = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
Set-Location -LiteralPath $proj

# 顺手清掉旧版遗留的激活文件（新版不再读它）
$lic = Join-Path $env:APPDATA 'GoApp\license.txt'
if (Test-Path -LiteralPath $lic) { Remove-Item -LiteralPath $lic -Force; "旧激活文件已清" }

$cs = @(
  'src\Program.cs','src\MainForm.cs','src\GoBoard.cs','src\Handicap.cs','src\BoardPanel.cs',
  'src\AiEngine.cs','src\Audio.cs','src\GtpEngine.cs',
  'src\AboutForm.cs','src\Profile.cs','src\BadgeForm.cs','src\Avatar.cs','src\MsgForm.cs',
  'src\LadderPanel.cs','src\DonateForm.cs'
)
$args1 = @('/nologo','/target:winexe','/codepage:65001',
  '/win32manifest:src\app.manifest','/out:围棋人机对战.exe',
  '/r:System.dll','/r:System.Windows.Forms.dll','/r:System.Drawing.dll','/r:System.Core.dll') + $cs
& $csc @args1
"main exit=$LASTEXITCODE"
Get-Item -LiteralPath (Join-Path $proj '围棋人机对战.exe') | Select-Object Length,LastWriteTime | Format-List
