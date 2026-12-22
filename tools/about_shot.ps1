param(
  [string]$Exe = "",
  [string]$Out = ""
)
# 只截「关于」对话框本身（不截全屏，避免把桌面其它窗口一起拍进去）
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.Windows.Forms
Add-Type @"
using System;
using System.Runtime.InteropServices;
public class UA8 {
  [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L,T,R,B; }
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] public static extern void mouse_event(uint f, uint dx, uint dy, uint d, IntPtr e);
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern IntPtr FindWindow(string cls, string title);
  [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc cb, IntPtr p);
  [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int GetWindowTextW(IntPtr h, System.Text.StringBuilder s, int n);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
  public delegate bool EnumProc(IntPtr h, IntPtr p);
  public static IntPtr ByPidTitle(uint pid, string keyword) {
    IntPtr found = IntPtr.Zero;
    EnumWindows(delegate(IntPtr h, IntPtr p) {
      uint wp; GetWindowThreadProcessId(h, out wp);
      if (wp != pid || !IsWindowVisible(h)) return true;
      var sb = new System.Text.StringBuilder(256);
      GetWindowTextW(h, sb, 256);
      string t = sb.ToString();
      if (t.Length > 0 && t.Contains(keyword)) { found = h; return false; }
      return true;
    }, IntPtr.Zero);
    return found;
  }
}
"@
function Click($x, $y) {
  [UA8]::SetCursorPos($x, $y) | Out-Null
  Start-Sleep -Milliseconds 130
  [UA8]::mouse_event(0x0002, 0, 0, 0, [IntPtr]::Zero)
  Start-Sleep -Milliseconds 60
  [UA8]::mouse_event(0x0004, 0, 0, 0, [IntPtr]::Zero)
}

$proj = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
if ($Exe -eq "") { $Exe = Join-Path $proj '围棋人机对战.exe' }
if ($Out -eq "") { $Out = Join-Path $proj 'v25-C-关于窗口.png' }

$p = Start-Process -FilePath $Exe -ArgumentList '--handicap 4' -PassThru
$h = [IntPtr]::Zero
for ($i = 0; $i -lt 26; $i++) {
  Start-Sleep -Milliseconds 300
  $p.Refresh()
  if ($p.MainWindowHandle -ne [IntPtr]::Zero) { $h = $p.MainWindowHandle; break }
}
if ($h -eq [IntPtr]::Zero) { "NO WINDOW"; exit 1 }
[UA8]::SetForegroundWindow($h) | Out-Null
Start-Sleep -Milliseconds 6000

$r = New-Object UA8+RECT
[UA8]::GetWindowRect($h, [ref]$r) | Out-Null
$scale = ($r.R - $r.L - 16) / 900.0
# 「关于」按钮：客户区约 (748, 66)
Click ([int]($r.L + 8 + 748*$scale)) ([int]($r.T + 31 + 66*$scale))
Start-Sleep -Milliseconds 1500

$d = [UA8]::ByPidTitle([uint32]$p.Id, '关于')
if ($d -eq [IntPtr]::Zero) { "NO DIALOG"; Stop-Process -Id $p.Id -Force -ErrorAction SilentlyContinue; exit 1 }
[UA8]::SetForegroundWindow($d) | Out-Null
Start-Sleep -Milliseconds 500
$rd = New-Object UA8+RECT
[UA8]::GetWindowRect($d, [ref]$rd) | Out-Null
$pad = 8
$w = ($rd.R - $rd.L) - 2*$pad
$ht = ($rd.B - $rd.T) - 2*$pad
$bmp = New-Object System.Drawing.Bitmap($w, $ht)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.CopyFromScreen(($rd.L + $pad), ($rd.T + $pad), 0, 0, (New-Object System.Drawing.Size($w, $ht)))
$bmp.Save($Out, [System.Drawing.Imaging.ImageFormat]::Png)
$g.Dispose(); $bmp.Dispose()
"$Out  ${w}x${ht}"
Stop-Process -Id $p.Id -Force -ErrorAction SilentlyContinue
