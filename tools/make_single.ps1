$ErrorActionPreference = 'Stop'
# 生成单文件版：一个 exe 内嵌主程序 + KataGo 引擎 + 模型 + 音效 + 头像，首次运行自解压
# 用法：powershell -File tools\make_single.ps1
$proj  = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$csc   = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$ver   = '2.11.0'
$mainExe = Join-Path $proj '围棋人机对战.exe'
$stage = Join-Path $proj 'build\payload'
$zip   = Join-Path $proj 'build\payload.zip'
$outName = '围棋人机对战_单文件版.exe'
$out   = Join-Path $proj $outName
$kataDir = 'C:\KataGo'

if (-not (Test-Path -LiteralPath $kataDir)) { throw "找不到 KataGo 目录：$kataDir" }

# 1) 先编主程序（build.ps1 里带版本号口径）
& (Join-Path $PSScriptRoot 'build.ps1') | Out-Host
if (-not (Test-Path -LiteralPath $mainExe)) { throw "主程序编译失败：$mainExe" }

# 2) 准备 payload 目录
if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
New-Item -ItemType Directory -Force -Path $stage | Out-Null

Copy-Item -LiteralPath $mainExe -Destination (Join-Path $stage 'WeiqiAI.exe') -Force
Copy-Item -LiteralPath (Join-Path $proj 'sound') -Destination (Join-Path $stage 'sound') -Recurse -Force
Copy-Item -LiteralPath (Join-Path $proj 'avatar') -Destination (Join-Path $stage 'avatar') -Recurse -Force
foreach ($doc in @('使用手册.txt', 'LICENSE', '第三方说明.txt')) {
  $p = Join-Path $proj $doc
  if (Test-Path -LiteralPath $p) { Copy-Item -LiteralPath $p -Destination $stage -Force }
}

# 3) KataGo：引擎 + 依赖 dll + 模型 + 配置（只带运行必需的文件）
$kStage = Join-Path $stage 'KataGo'
New-Item -ItemType Directory -Force -Path $kStage | Out-Null
$engine = Join-Path $kataDir 'engine'
Get-ChildItem -LiteralPath $engine -File | Where-Object {
  $_.Extension -in @('.exe', '.dll') -or $_.Name -in @('cacert.pem', 'default_gtp.cfg')
} | ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination $kStage -Force }
$tuneDir = Join-Path $engine 'KataGoData\opencltuning'
if (Test-Path -LiteralPath $tuneDir) {
  $dst = Join-Path $kStage 'KataGoData\opencltuning'
  New-Item -ItemType Directory -Force -Path $dst | Out-Null
  Get-ChildItem -LiteralPath $tuneDir -File | ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination $dst -Force }
}
Copy-Item -LiteralPath (Join-Path $kataDir 'kata1-b18c384nbt.bin.gz') -Destination $kStage -Force

# 4) 运行用的 gtp.cfg：日志目录改成相对路径，脱离 C:\KataGo
$cfg = Get-Content -LiteralPath (Join-Path $kataDir 'gtp.cfg') -Raw
$cfg = $cfg -replace '(?m)^logDir\s*=.*$', 'logDir = logs'
Set-Content -LiteralPath (Join-Path $kStage 'gtp.cfg') -Value $cfg -Encoding UTF8

# 5) katago.txt：三行相对路径（相对 WeiqiAI.exe 所在目录）
@(
  'KataGo\katago.exe',
  'KataGo\kata1-b18c384nbt.bin.gz',
  'KataGo\gtp.cfg'
) | Set-Content -LiteralPath (Join-Path $stage 'katago.txt') -Encoding UTF8

# 6) 打包成 zip（模型本身已压缩，统一用不压缩存储，速度快）
if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip -Force }
$files = Get-ChildItem -LiteralPath $stage -Recurse -File
$fs = [IO.File]::Open($zip, [IO.FileMode]::Create)
$za = New-Object IO.Compression.ZipArchive($fs, [IO.Compression.ZipArchiveMode]::Create)
try {
  foreach ($f in $files) {
    $rel = $f.FullName.Substring($stage.Length + 1).Replace('\', '/')
    # 模型已是压缩格式，再压没意义且很慢；其余用最优压缩
    $lvl = if ($f.Length -gt 8MB) { [IO.Compression.CompressionLevel]::NoCompression } else { [IO.Compression.CompressionLevel]::Optimal }
    $entry = $za.CreateEntry($rel, $lvl)
    $es = $entry.Open()
    $src = [IO.File]::OpenRead($f.FullName)
    try { $src.CopyTo($es) } finally { $src.Dispose(); $es.Dispose() }
  }
} finally { $za.Dispose(); $fs.Dispose() }
$zipLen = (Get-Item -LiteralPath $zip).Length
"payload: {0} 个文件, {1:N0} 字节" -f $files.Count, $zipLen

# 7) 编译引导器，把 payload.zip 嵌进去
$bootCs = Join-Path $proj 'src_boot\Boot.cs'
if (-not (Test-Path -LiteralPath $bootCs)) { throw "找不到引导器源码：$bootCs" }
if (Test-Path -LiteralPath $out) { Remove-Item -LiteralPath $out -Force }
$resArg = "/resource:$zip,payload.zip"
$outArg = "/out:$out"
$a = @('/nologo', '/target:winexe', '/codepage:65001',
  "/win32manifest:$proj\src\app.manifest", $outArg, $resArg,
  '/r:System.dll', '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll',
  '/r:System.IO.Compression.dll', '/r:System.IO.Compression.FileSystem.dll',
  $bootCs)
& $csc @a
if ($LASTEXITCODE -ne 0) { throw "引导器编译失败：$LASTEXITCODE" }

$o = Get-Item -LiteralPath $out
"单文件版：{0}  {1:N0} 字节 ({2:N1} MB)" -f $o.Name, $o.Length, ($o.Length / 1MB)
