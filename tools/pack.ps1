$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$proj = Join-Path $root '围棋人机对战'
$dist = Join-Path $root '围棋人机对战_分发包'

# 0) 清理临时测试目录 + 旧版遗留的激活说明
$tmp3 = Join-Path $proj 'tools\_tmp3'
if (Test-Path -LiteralPath $tmp3) { Remove-Item -LiteralPath $tmp3 -Recurse -Force }
$oldAct = Join-Path $dist '激活说明.txt'
if (Test-Path -LiteralPath $oldAct) { Remove-Item -LiteralPath $oldAct -Force; "removed old 激活说明.txt from dist" }

# 1) 同步 exe / 文档到分发包
Copy-Item -LiteralPath (Join-Path $proj '围棋人机对战.exe') -Destination (Join-Path $dist '围棋人机对战.exe') -Force
Copy-Item -LiteralPath (Join-Path $proj '第三方说明.txt') -Destination (Join-Path $dist '第三方说明.txt') -Force
Copy-Item -LiteralPath (Join-Path $proj '使用手册.txt') -Destination (Join-Path $dist '使用手册.txt') -Force
if (Test-Path -LiteralPath (Join-Path $dist '使用说明.txt')) { Remove-Item -LiteralPath (Join-Path $dist '使用说明.txt') -Force }

# 1.5) 同步音效
$srcSound = Join-Path $proj 'sound'
$dstSound = Join-Path $dist 'sound'
if (-not (Test-Path -LiteralPath $dstSound)) { New-Item -ItemType Directory -Path $dstSound | Out-Null }
Get-ChildItem -LiteralPath $srcSound -File -Filter *.wav | ForEach-Object {
  Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $dstSound $_.Name) -Force
}
"sound synced: " + (Get-ChildItem -LiteralPath $dstSound -File -Filter *.wav).Count + " files"

# 1.6) 同步卡通形象
$srcAv = Join-Path $proj 'avatar'
$dstAv = Join-Path $dist 'avatar'
if (-not (Test-Path -LiteralPath $dstAv)) { New-Item -ItemType Directory -Path $dstAv | Out-Null }
Get-ChildItem -LiteralPath $srcAv -File -Filter *.png | ForEach-Object {
  Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $dstAv $_.Name) -Force
}
"avatar synced: " + (Get-ChildItem -LiteralPath $dstAv -File -Filter *.png).Count + " files"

$logs = Join-Path $dist 'KataGo\logs'
Get-ChildItem -LiteralPath $logs -Filter *.log -ErrorAction SilentlyContinue | Remove-Item -Force

# 2) 完整包
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zipFull = Join-Path $root '围棋人机对战_完整包.zip'
if (Test-Path -LiteralPath $zipFull) { Remove-Item -LiteralPath $zipFull -Force }
Compress-Archive -Path (Join-Path $dist '*') -DestinationPath $zipFull -CompressionLevel Optimal

# 3) 源码包（平铺）
$stage = Join-Path $root '_src_stage'
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
New-Item -ItemType Directory -Path $stage | Out-Null
$dstSrc = Join-Path $stage 'src'
$dstTools = Join-Path $stage 'tools'
New-Item -ItemType Directory -Path $dstSrc | Out-Null
New-Item -ItemType Directory -Path $dstTools | Out-Null

Get-ChildItem -LiteralPath (Join-Path $proj 'src') -File | Where-Object { $_.Extension -in '.cs', '.manifest' } |
  ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $dstSrc $_.Name) }
# 源码包里带上卡通形象，编译出来就有同样的弹窗头像
$dstAvSrc = Join-Path $stage 'avatar'
New-Item -ItemType Directory -Path $dstAvSrc | Out-Null
Get-ChildItem -LiteralPath (Join-Path $proj 'avatar') -File -Filter *.png |
  ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $dstAvSrc $_.Name) }
Get-ChildItem -LiteralPath (Join-Path $proj 'tools') -File | Where-Object { $_.Extension -in '.cs', '.ps1', '.py' } |
  ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $dstTools $_.Name) }
foreach ($f in @('README.md', 'katago.txt', '使用手册.txt', '第三方说明.txt')) {
  $s = Join-Path $proj $f
  if (-not (Test-Path -LiteralPath $s)) { $s = Join-Path $dist $f }
  Copy-Item -LiteralPath $s -Destination (Join-Path $stage $f) -Force
}
# 源码包里放一份"怎么编译"的说明
$howto = @'
编译方法（无需安装 Visual Studio）
=================================
1. 本机装了 .NET Framework 4.x（Win10/11 自带），编译器在：
   C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe
2. 直接运行：  pwsh -File tools\build.ps1
   会编出「围棋人机对战.exe」。
3. 手工编译（在工程根目录执行）：
   csc /nologo /target:winexe /codepage:65001 /win32manifest:src\app.manifest
       /out:围棋人机对战.exe /r:System.dll /r:System.Windows.Forms.dll
       /r:System.Drawing.dll /r:System.Core.dll /r:System.Management.dll
       src\Program.cs src\MainForm.cs src\GoBoard.cs src\Handicap.cs src\BoardPanel.cs
       src\AiEngine.cs src\Audio.cs src\GtpEngine.cs src\AboutForm.cs src\Profile.cs
       src\BadgeForm.cs src\Avatar.cs src\MsgForm.cs src\LadderPanel.cs src\DonateForm.cs
4. 运行主程序不需要管理员权限，不写注册表。
   v2.5 起全部功能免费开放，没有激活码、没有授权码、没有发码器。
   设置与战绩只存在 %APPDATA%\GoApp 目录，删掉即回到初始状态。
5. 想放自己的收款码：把 donate.png（或 .jpg）放到 exe 同目录即可，
   或者在 donate.txt 第一行写一个 http 网址，打赏窗口就会显示成可点链接。
'@
Set-Content -LiteralPath (Join-Path $stage '编译说明.txt') -Value $howto -Encoding UTF8

$zipSrc = Join-Path $root '围棋人机对战_源码包.zip'
if (Test-Path -LiteralPath $zipSrc) { Remove-Item -LiteralPath $zipSrc -Force }
Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zipSrc -CompressionLevel Optimal
Remove-Item -LiteralPath $stage -Recurse -Force

# 4) 核对
function Show($zip) {
  $a = [IO.Compression.ZipFile]::OpenRead($zip)
  $n = $a.Entries.Count
  $a.Dispose()
  $len = (Get-Item -LiteralPath $zip).Length
  "{0}  entries={1}  bytes={2}" -f (Split-Path $zip -Leaf), $n, $len
}
Show $zipFull
Show $zipSrc

$a = [IO.Compression.ZipFile]::OpenRead($zipFull)
$a.Entries | Where-Object { $_.FullName -notlike 'KataGo/*' } | ForEach-Object { "  full: " + $_.FullName + "  " + $_.Length }
$a.Dispose()
$b = [IO.Compression.ZipFile]::OpenRead($zipSrc)
$b.Entries | ForEach-Object { "  src: " + $_.FullName + "  " + $_.Length }
$b.Dispose()
