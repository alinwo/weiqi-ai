param(
  [string]$Exe,
  [string]$Arguments = "",
  [string]$Out = "shot.png",
  [int]$DelayMs = 2500,
  [int]$ResizeW = 0,
  [int]$ResizeH = 0,
  [string]$Out2 = ""
)
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.Windows.Forms
Add-Type @"
using System;
using System.Runtime.InteropServices;
public class W {
  [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L,T,R,B; }
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
  [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
  public static readonly IntPtr TOPMOST = new IntPtr(-1);
  public static readonly IntPtr NOTOPMOST = new IntPtr(-2);
}
"@

$p = Start-Process -FilePath $Exe -ArgumentList $Arguments -PassThru
Start-Sleep -Milliseconds $DelayMs
$p.Refresh()
$h = $p.MainWindowHandle
if ($h -eq [IntPtr]::Zero) { Start-Sleep -Milliseconds 1200; $p.Refresh(); $h = $p.MainWindowHandle }
if ($h -eq [IntPtr]::Zero) { "NO WINDOW"; exit 1 }

[W]::SetWindowPos($h, [W]::TOPMOST, 0,0,0,0, 0x0001 -bor 0x0002) | Out-Null
[W]::SetForegroundWindow($h) | Out-Null
Start-Sleep -Milliseconds 500

function Snap([string]$path) {
  [W]::SetCursorPos(3, 3) | Out-Null   # 鼠标移出棋盘，免得悬停预览混进截图
  Start-Sleep -Milliseconds 200
  $r = New-Object W+RECT
  [W]::GetWindowRect($h, [ref]$r) | Out-Null
  # 去掉 Windows 10/11 窗口阴影留白，只截客户区
  $pad = 8
  $x = $r.L + $pad; $y = $r.T + $pad
  $w = ($r.R - $r.L) - 2*$pad; $ht = ($r.B - $r.T) - 2*$pad
  $bmp = New-Object System.Drawing.Bitmap($w, $ht)
  $g = [System.Drawing.Graphics]::FromImage($bmp)
  $g.CopyFromScreen($x, $y, 0, 0, (New-Object System.Drawing.Size($w, $ht)))
  $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
  $g.Dispose(); $bmp.Dispose()
  "$path  ${w}x${ht}"
}

$r0 = New-Object W+RECT
[W]::GetWindowRect($h, [ref]$r0) | Out-Null
Snap $Out

if ($ResizeW -gt 0 -and $Out2 -ne "") {
  [W]::SetWindowPos($h, [IntPtr]::Zero, $r0.L, $r0.T, $ResizeW, $ResizeH, 0x0004) | Out-Null
  Start-Sleep -Milliseconds 900
  Snap $Out2
  Start-Sleep -Milliseconds 800
  Snap ($Out2 -replace '\.png$', '_again.png')
}

[W]::SetWindowPos($h, [W]::NOTOPMOST, 0,0,0,0, 0x0001 -bor 0x0002) | Out-Null
Stop-Process -Id $p.Id -Force -ErrorAction SilentlyContinue
"pid=$($p.Id)"
