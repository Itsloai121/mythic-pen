# Starts the built app and checks it from outside. Sends messages only to Mythic Pen's own windows,
# so the real mouse and keyboard are left alone. Leaves the app running.
Set-Location "$PSScriptRoot\.."
Add-Type -ReferencedAssemblies System.Drawing @'
using System; using System.Collections.Generic; using System.Runtime.InteropServices; using System.Text;
public static class L {
  delegate bool P(IntPtr h, IntPtr l);
  [StructLayout(LayoutKind.Sequential)] public struct R { public int L, T, Rt, B; }
  [StructLayout(LayoutKind.Sequential)] public struct Pt { public int X, Y; }
  [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
  [DllImport("user32.dll")] static extern bool EnumWindows(P p, IntPtr l);
  [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint p);
  [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out R r);
  [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
  [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Pt p);
  [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint f);
  [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
  [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, uint m, uint k);
  [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
  public static int Free(string keys) { int n = 0; foreach (char c in keys) if (RegisterHotKey(IntPtr.Zero, 99, 3, c)) { n++; UnregisterHotKey(IntPtr.Zero, 99); } return n; }
  public static bool Taken(uint m, uint k) { if (!RegisterHotKey(IntPtr.Zero, 98, m, k)) return true; UnregisterHotKey(IntPtr.Zero, 98); return false; }
  public static IntPtr At(int x, int y) { return GetAncestor(WindowFromPoint(new Pt { X = x, Y = y }), 2); }
  public static IntPtr Find(uint pid, string title) { IntPtr found = IntPtr.Zero;
    EnumWindows((h, l) => { uint p; GetWindowThreadProcessId(h, out p); if (p == pid) { var s = new StringBuilder(200); GetWindowText(h, s, 200); if (s.ToString() == title) { found = h; return false; } } return true; }, IntPtr.Zero); return found; }
  public static void Mouse(IntPtr h, uint m, int keys, int x, int y) { PostMessage(h, m, (IntPtr)keys, (IntPtr)((y << 16) | (x & 0xFFFF))); }
  public static int Pixel(int x, int y) { using (var b = new System.Drawing.Bitmap(1, 1)) using (var g = System.Drawing.Graphics.FromImage(b)) { g.CopyFromScreen(x, y, 0, 0, new System.Drawing.Size(1, 1)); return b.GetPixel(0, 0).ToArgb() & 0xFFFFFF; } }
}
'@
[void][L]::SetProcessDPIAware()
$script:bad = 0
function Check($name, $ok) { if ($ok) { "ok    $name" } else { "FAIL  $name"; $script:bad++ } }
function Press($id) { [void][L]::PostMessage($keys, 0x312, [IntPtr]$id, [IntPtr]0); Start-Sleep -Milliseconds 350 }

$letters = 'CVPHLARETXZYFWBSNQ' + [char]8
$free = [L]::Free($letters)
# Started by Windows rather than by this script, because then Windows refuses to hand over the keyboard easily.
$made = Invoke-CimMethod -ClassName Win32_Process -MethodName Create -Arguments @{ CommandLine = '"' + (Resolve-Path 'Mythic Pen.exe').Path + '"' }
$app = Get-Process -Id $made.ProcessId
Start-Sleep -Seconds 3
Check 'app is running' (-not $app.HasExited)
Check "all $free free shortcuts of $($letters.Length) are now taken by Mythic Pen" ($free -eq $letters.Length -and [L]::Free($letters) -eq 0)
$bar = [L]::Find($app.Id, 'Mythic Pen'); $ink = [L]::Find($app.Id, 'Mythic Pen drawing'); $keys = [L]::Find($app.Id, 'Mythic Pen shortcuts')
$r = New-Object L+R; [void][L]::GetWindowRect($bar, [ref]$r)
"toolbar at $($r.L),$($r.T) to $($r.Rt),$($r.B)"
$v = New-Object L+R; [void][L]::GetWindowRect($ink, [ref]$v)
"drawing layer $($v.L),$($v.T) to $($v.Rt),$($v.B)"
$front = [L]::GetForegroundWindow()
$x = [int]($v.Rt * 0.45); $y = [int]($v.B * 0.5)
Check 'toolbar is visible' ([L]::IsWindowVisible($bar))
Check 'drawing layer starts hidden' (-not [L]::IsWindowVisible($ink))
Check 'Ctrl+Z and Ctrl+Shift+Z are left alone in Cursor mode' (-not [L]::Taken(2, 90) -and -not [L]::Taken(6, 90))

Press 3
Check 'Pen shortcut shows the drawing layer' ([L]::IsWindowVisible($ink))
$penStyle = [L]::GetWindowLong($ink, -20)
Check 'Ctrl+Z and Ctrl+Shift+Z belong to Mythic Pen while drawing' ([L]::Taken(2, 90) -and [L]::Taken(6, 90))
Check 'Pen mode catches clicks' ([L]::At($x, $y) -eq $ink)
Check 'toolbar stays above the drawing layer' ([L]::At([int](($r.L + $r.Rt) / 2), [int](($r.T + $r.B) / 2)) -eq $bar)
Check 'the app in front keeps the keyboard' ([L]::GetForegroundWindow() -eq $front)
[L]::Mouse($ink, 0x200, 0, $x, $y); [L]::Mouse($ink, 0x201, 1, $x, $y)
foreach ($i in 1..10) { [L]::Mouse($ink, 0x200, 1, $x + 12 * $i, $y); Start-Sleep -Milliseconds 15 }
[L]::Mouse($ink, 0x202, 0, $x + 120, $y); Start-Sleep -Milliseconds 250
$drawn = [L]::Pixel($x + 60, $y); Press 20; $undone = [L]::Pixel($x + 60, $y); Press 21
Check 'Ctrl+Z removes the ink and Ctrl+Shift+Z brings it back' ($undone -ne $drawn -and [L]::Pixel($x + 60, $y) -eq $drawn)

Press 1
Check 'ink stays in Cursor mode' ([L]::IsWindowVisible($ink))
Check 'Ctrl+Z goes back to other apps' (-not [L]::Taken(2, 90) -and -not [L]::Taken(6, 90))
Check 'clicks pass through in Cursor mode' ([L]::At($x + 60, $y) -ne $ink)
$c = [L]::Pixel($x + 60, $y)
Check ("ink is really on the screen (colour {0:X6})" -f $c) ((($c -shr 16) -gt 180) -and ((($c -shr 8) -band 255) -lt 120))
Press 2
[L]::Mouse($ink, 0x200, 0, $x + 60, $y); [L]::Mouse($ink, 0x201, 1, $x + 60, $y)
foreach ($i in 1..10) { [L]::Mouse($ink, 0x200, 1, $x + 60, $y + 10 * $i); Start-Sleep -Milliseconds 15 }
[L]::Mouse($ink, 0x202, 0, $x + 60, $y + 100); Start-Sleep -Milliseconds 250
Press 1
$there = [L]::Pixel($x + 60, $y + 100); $before = [L]::Pixel($x + 60, $y)
Check ("Move drags the ink to its new place (now {0:X6}, old place {1:X6})" -f $there, $before) ($there -eq $c -and $before -ne $c)
Press 11
Check 'Undo puts it back' ([L]::Pixel($x + 60, $y) -eq $c)
Press 18
Check 'Reset wipes everything and the layer hides' (-not [L]::IsWindowVisible($ink))
Press 11
Check 'Undo rescues an accidental reset' ([L]::IsWindowVisible($ink))
Press 11
Check 'Undo removes it and the layer hides' (-not [L]::IsWindowVisible($ink))

Check 'clicks in Pen mode may not take the keyboard' ($penStyle -band 0x08000000)
Press 9
Check 'a click in Text mode may take the keyboard' (-not ([L]::GetWindowLong($ink, -20) -band 0x08000000))
Press 1
Check 'the app in front still has the keyboard' ([L]::GetForegroundWindow() -ne $ink)

Press 3; Press 17; Start-Sleep -Milliseconds 700
$pick = [L]::Find($app.Id, 'Mythic Pen screenshot')
Check 'screenshot picker opens' ($pick -ne [IntPtr]::Zero -and [L]::IsWindowVisible($pick))
Check 'picker sits above the drawing layer' ([L]::At($x, $y) -eq $pick)
Check 'toolbar hides for the screenshot' (-not [L]::IsWindowVisible($bar))
[void][L]::PostMessage($pick, 0x100, [IntPtr]27, [IntPtr]0x10001); Start-Sleep -Milliseconds 500
Check 'Esc cancels and the toolbar returns' ([L]::IsWindowVisible($bar) -and [L]::Find($app.Id, 'Mythic Pen screenshot') -eq [IntPtr]::Zero)

Press 1
Check 'nothing is left covering the screen' (-not [L]::IsWindowVisible($ink))
Press 19
Check 'toolbar shortcut hides it' (-not [L]::IsWindowVisible($bar))
$second = Start-Process -FilePath (Resolve-Path 'Mythic Pen.exe') -PassThru; Start-Sleep -Seconds 2
Check 'opening it again just brings the toolbar back' ($second.HasExited -and [L]::IsWindowVisible($bar))
$app.Refresh()
"memory: $([int]($app.WorkingSet64 / 1MB)) MB"
"$script:bad problem(s)"
