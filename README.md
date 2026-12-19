# MyBoard-shortcuts

Tiny keyboard shortcuts for Windows 10 and 11. Uses about **2 MB of RAM** and no CPU while idle, and starts by itself after every restart.

| Shortcut | What it does |
|---|---|
| **Win + Z** | Close the active window |
| **Win + X** | Minimize the active window |
| **Win + Q** | Open CMD as administrator (no UAC prompt) |
| **Win + Delete** | Shut down the PC |
| **Win + B** | Open your default browser |
| **Win + C** | Open the Claude desktop app (if installed; does nothing otherwise) |

## Install (one command)

Open **PowerShell** and paste:

```powershell
irm https://raw.githubusercontent.com/Ammo64/MyBoard-shortcuts/main/install.ps1 | iex
```

Click **Yes** on the Windows prompt. That's it: the shortcuts work right away and after every restart.

Nothing is downloaded except the source code: it's compiled on your PC with the C# compiler built into Windows.

## Uninstall

```powershell
irm https://raw.githubusercontent.com/Ammo64/MyBoard-shortcuts/main/uninstall.ps1 | iex
```

## Good to know

- **Win + Delete shuts down immediately.** Apps with unsaved work can still stop it so you can save.
- **Win + Q gives admin CMD with no prompt** to anyone at your keyboard while you're signed in. Lock your PC (**Win + L**) when you walk away.
- These shortcuts replace Windows' own **Win + X** (power-user menu), **Win + Q** (search), **Win + B** (focus tray icons) and **Win + C** (Cortana / Copilot) while the program is running.
- On a standard (non-admin) account, Win + Q opens a normal CMD.

## How it works

- `MyBoardShortcuts.cs`: a small program that watches for the six key combos with a low-level keyboard hook and ignores every other key.
- `install.ps1`: compiles it into `C:\ProgramData\MyBoard-shortcuts`, then creates two scheduled tasks: one starts the program when you sign in, and one opens the admin CMD.

## License

[MIT](LICENSE): free to use, change and share.
