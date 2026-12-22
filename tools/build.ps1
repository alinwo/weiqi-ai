$ErrorActionPreference = 'Stop'
# v2.5 起全功能免费开源：不再编译 License.cs / ActivateForm.cs / 发码器
$proj = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$csc  = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
Set-Location -LiteralPath $proj
$cs = @(
  'src\Program.cs','src\MainForm.cs','src\GoBoard.cs','src\Handicap.cs','src\BoardPanel.cs',
  'src\AiEngine.cs','src\Audio.cs','src\GtpEngine.cs',
  'src\AboutForm.cs','src\Profile.cs','src\BadgeForm.cs','src\Avatar.cs','src\MsgForm.cs',
  'src\LadderPanel.cs','src\DonateForm.cs','src\Lang.cs'
)
$args1 = @('/nologo','/target:winexe','/codepage:65001',
  '/win32manifest:src\app.manifest','/out:围棋人机对战.exe',
  '/r:System.dll','/r:System.Windows.Forms.dll','/r:System.Drawing.dll',
  '/r:System.Core.dll','/r:System.Management.dll') + $cs
& $csc @args1
"exit=$LASTEXITCODE"
Get-Item -LiteralPath (Join-Path $proj '围棋人机对战.exe') | Select-Object Length,LastWriteTime | Format-List
