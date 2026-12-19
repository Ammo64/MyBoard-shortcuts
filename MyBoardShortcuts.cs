// MyBoard-shortcuts: tiny hotkey daemon for Windows.
//   Win+Z  closes the active window
//   Win+X  minimizes the active window
//   Win+Q  opens CMD as admin (runs the "MyBoardShortcuts-AdminCmd" scheduled task, no UAC prompt)
//   Win+Delete  shuts the PC down
// Windows reserves Win+Z / Win+X, so a low-level keyboard hook is used. The hook only
// compares a few numbers per key press; the program sleeps in GetMessage otherwise.
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

static class MyBoardShortcuts
{
    delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int id, HookProc proc, IntPtr mod, uint thread);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern int GetMessage(out MSG msg, IntPtr hWnd, uint min, uint max);
    [DllImport("user32.dll")] static extern bool PostThreadMessage(uint thread, uint msg, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
    [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr w, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr hWnd, StringBuilder s, int n);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string name);
    [DllImport("psapi.dll")] static extern bool EmptyWorkingSet(IntPtr proc);

    [StructLayout(LayoutKind.Sequential)]
    struct MSG { public IntPtr hwnd; public uint message; public IntPtr wParam, lParam; public uint time; public int x, y; }

    [StructLayout(LayoutKind.Sequential)]
    struct KBD { public uint vk, scan, flags, time; public IntPtr extra; }

    const int WH_KEYBOARD_LL = 13, WM_KEYDOWN = 0x100, WM_SYSKEYDOWN = 0x104;
    const uint WM_SYSCOMMAND = 0x112, WM_APP_ACTION = 0x8001, LLKHF_INJECTED = 0x10;
    const int SC_CLOSE = 0xF060, SC_MINIMIZE = 0xF020;
    const int VK_LWIN = 0x5B, VK_RWIN = 0x5C, VK_Z = 0x5A, VK_X = 0x58, VK_Q = 0x51, VK_DELETE = 0x2E;

    static uint mainThread;
    static HookProc hookProc = Hook; // kept in a field so the GC never collects it

    static void Main()
    {
        bool created;
        var mutex = new Mutex(true, "Local\\MyBoardShortcuts", out created);
        if (!created) return; // already running

        mainThread = GetCurrentThreadId();
        SetWindowsHookEx(WH_KEYBOARD_LL, hookProc, GetModuleHandle(null), 0);
        EmptyWorkingSet(Process.GetCurrentProcess().Handle);

        MSG m;
        while (GetMessage(out m, IntPtr.Zero, 0, 0) > 0)
        {
            if (m.message != WM_APP_ACTION) continue;
            try
            {
                int vk = m.wParam.ToInt32();
                if (vk == VK_Z) SendToActive(SC_CLOSE);
                else if (vk == VK_X) SendToActive(SC_MINIMIZE);
                else if (vk == VK_DELETE) Shutdown();
                else OpenAdminCmd();
            }
            catch { }
            EmptyWorkingSet(Process.GetCurrentProcess().Handle);
        }
        GC.KeepAlive(mutex);
    }

    static IntPtr Hook(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code >= 0)
        {
            int msg = wParam.ToInt32();
            if (msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN)
            {
                var k = (KBD)Marshal.PtrToStructure(lParam, typeof(KBD));
                if ((k.flags & LLKHF_INJECTED) == 0 && (k.vk == VK_Z || k.vk == VK_X || k.vk == VK_Q || k.vk == VK_DELETE)
                    && ((GetAsyncKeyState(VK_LWIN) & 0x8000) != 0 || (GetAsyncKeyState(VK_RWIN) & 0x8000) != 0))
                {
                    // harmless dummy key so releasing Win doesn't pop open the Start menu
                    keybd_event(0xE8, 0, 0, UIntPtr.Zero);
                    keybd_event(0xE8, 0, 2, UIntPtr.Zero);
                    PostThreadMessage(mainThread, WM_APP_ACTION, (IntPtr)(int)k.vk, IntPtr.Zero);
                    return (IntPtr)1; // swallow the key so Windows doesn't act on it
                }
            }
        }
        return CallNextHookEx(IntPtr.Zero, code, wParam, lParam);
    }

    static void SendToActive(int cmd)
    {
        IntPtr h = GetForegroundWindow();
        if (h == IntPtr.Zero) return;
        var cls = new StringBuilder(64);
        GetClassName(h, cls, 64);
        string c = cls.ToString();
        // leave the desktop and taskbar alone (closing them pops the shutdown dialog)
        if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd" || c == "Shell_SecondaryTrayWnd") return;
        PostMessage(h, WM_SYSCOMMAND, (IntPtr)cmd, IntPtr.Zero);
    }

    // Normal shutdown (no /f): an app with unsaved work can still ask to save first.
    static void Shutdown()
    {
        var psi = new ProcessStartInfo("shutdown.exe", "/s /t 0");
        psi.UseShellExecute = false;
        psi.CreateNoWindow = true;
        Process.Start(psi).Dispose();
    }

    static void OpenAdminCmd()
    {
        var psi = new ProcessStartInfo("schtasks.exe", "/run /tn MyBoardShortcuts-AdminCmd");
        psi.UseShellExecute = false;
        psi.CreateNoWindow = true;
        Process.Start(psi).Dispose();
    }
}

