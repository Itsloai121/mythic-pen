<div align="center">

<img src="assets/banner.png" alt="Mythic Pen: draw over anything on your Windows screen" width="100%">

<br><br>

[![Download](https://img.shields.io/badge/Download-MythicPen.exe-E8B84A?style=for-the-badge&labelColor=1C1330)](https://github.com/Itsloai121/mythic-pen/releases/latest/download/MythicPen.exe)

![Windows](https://img.shields.io/badge/Windows-11-4B2E8C?style=flat-square)
![C#](https://img.shields.io/badge/C%23-WPF-4B2E8C?style=flat-square)
![Size](https://img.shields.io/badge/size-under_100_KB-4B2E8C?style=flat-square)
![Install](https://img.shields.io/badge/install-not_needed-2FBF71?style=flat-square)
![Internet](https://img.shields.io/badge/internet_use-none-2FBF71?style=flat-square)
[![Licence](https://img.shields.io/badge/licence-MIT-E8B84A?style=flat-square)](LICENSE)

**[Introduction](#-part-1--introduction)** &nbsp;•&nbsp; **[Use it safely](#-part-2--how-to-use-it-and-run-it-safely)** &nbsp;•&nbsp; **[How it works](#-part-3--deep-dive-how-it-works)** &nbsp;•&nbsp; **[Security and scope](#-part-4--security-scope--metadata)**

<br>

<img src="assets/demo.gif" alt="Highlighting a sentence, circling a chart bar, adding an arrow and text, moving the text, drawing a tick that fades away, using the blackboard, then wiping it all with Reset" width="900">

<sub>A staged demo, drawn with the app's own toolbar and ink.</sub>

</div>

---

## 💡 Part 1 · Introduction

### What is it?

Mythic Pen is a small toolbar that lets you **draw on top of anything on your screen**: a website, a PDF, a video, a slide or your desktop.

Think of it as a sheet of clear glass over your screen. You draw on the glass. The apps underneath are never changed.

### What is the goal?

When you explain something on a computer, pointing with the mouse is often not enough. Mythic Pen aims to be a drawing tool that is:

| Goal | What it means for you |
| --- | --- |
| 🪶 **Light to get** | One file, under 100 KB. Nothing to install. |
| 🎯 **Simple** | Every tool has a name, an icon and a shortcut. |
| 🔒 **Private** | No ads, no account, no tracking, no internet use. |
| 🚪 **Easy to leave** | Right-click, and your mouse is back to normal. |

### Who is it for?

- 🎓 **Teachers and students** explaining a lesson
- 🖥️ **Presenters** pointing at a slide
- 🎬 **People who record videos** or share their screen
- 🐞 **Anyone reporting a problem** who wants to circle it and take a screenshot

### What can it draw?

<div align="center">
<img src="assets/tools.png" alt="Pen, Highlighter, Line, Arrow, Rectangle, Ellipse, Text and Fading ink" width="900">
</div>

You can **move** anything you drew, or wipe it all with one **Reset** button. There is also an **eraser**, **undo and redo**, a **whiteboard**, a **blackboard**, and a **screenshot** tool.

---

## 🚀 Part 2 · How to use it and run it safely

### Run it in 3 steps

1. **Download** [`MythicPen.exe`](https://github.com/Itsloai121/mythic-pen/releases/latest/download/MythicPen.exe).
2. **Check the file** (see below). It takes ten seconds.
3. **Open it.** The toolbar appears on the right side of your screen.

> [!NOTE]
> **You need Windows 11.** Windows 10 may work, but it has not been tested.

### Run it safely

Only download Mythic Pen from this page. To check that your copy is the real one, open PowerShell in your Downloads folder and run:

```powershell
Get-FileHash .\MythicPen.exe
```

For version 1.1.0, the result must be exactly:

```text
B3FBDA67706E32C29C7486A7D9A6F128CBFC9DBA0E4C46B62164DF68485BC3EF
```

If it is different, do not open the file.

> [!IMPORTANT]
> **Windows may show a blue "Windows protected your PC" message.** This happens because the app has no paid signing certificate, so Windows does not know who made it. Check the code above first. If it matches and you want to continue, choose **More info**, then **Run anyway**. If you would rather not, you can [build it yourself](#build-it-yourself).

### Your first drawing

<img align="right" src="assets/toolbar.png" alt="The Mythic Pen toolbar" width="190">

1. Click **Pen**, or press <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>P</kbd>.
2. Hold the left mouse button and draw.
3. **Right-click** to stop. Your drawing stays, and your mouse works normally again.
4. Click **Move** and drag your drawing to a new place.
5. Click **Reset** to wipe it all.

**Handy tricks**

- ✋ **Move** works on text and shapes too. A dashed gold box shows what you are about to move.
- ↩️ **Ctrl + Z** undoes and **Ctrl + Shift + Z** redoes while a tool is on.
- 🧹 **Clear** wipes only the screen or board you are on. **Reset** wipes the screen and both boards, and gives you your normal mouse back.
- 🖱️ **Mouse wheel** changes the size while you draw.
- 📐 **Hold Shift** for squares, circles and straight angles.
- ⌨️ **Text:** click, type, then press Enter. Shift + Enter adds a line. Esc cancels.
- ✨ **Fading ink** stays for 1 second, then disappears by itself.
- 🌈 **The rainbow circle** lets you pick any colour.
- ➖ **The minus button** hides the toolbar to an icon near the clock.

**To close the app:** right-click its icon near the clock and choose **Exit Mythic Pen**.

<br clear="right">

### Shortcuts

Hold <kbd>Ctrl</kbd> + <kbd>Alt</kbd> and press a key. They work in any app.

| Key | Tool | | Key | Action |
| :---: | --- | --- | :---: | --- |
| <kbd>C</kbd> | Cursor (normal mouse) | | <kbd>Z</kbd> | Undo |
| <kbd>V</kbd> | Move | | <kbd>Y</kbd> | Redo |
| <kbd>P</kbd> | Pen | | <kbd>Backspace</kbd> | Clear this screen or board |
| <kbd>H</kbd> | Highlighter | | <kbd>N</kbd> | Reset everything |
| <kbd>L</kbd> | Line | | <kbd>F</kbd> | Fading ink on or off |
| <kbd>A</kbd> | Arrow | | <kbd>W</kbd> | Whiteboard |
| <kbd>R</kbd> | Rectangle | | <kbd>B</kbd> | Blackboard |
| <kbd>E</kbd> | Ellipse | | <kbd>S</kbd> | Screenshot |
| <kbd>T</kbd> | Text | | <kbd>Q</kbd> | Show or hide the toolbar |
| <kbd>X</kbd> | Eraser | | | |

If another app already uses one of these, Mythic Pen tells you on the toolbar. The button still works.

#### The usual undo keys

Most apps use <kbd>Ctrl</kbd> + <kbd>Z</kbd>, so Mythic Pen only borrows it while you need it:

| When | <kbd>Ctrl</kbd> + <kbd>Z</kbd> and <kbd>Ctrl</kbd> + <kbd>Shift</kbd> + <kbd>Z</kbd> |
| --- | --- |
| A tool is on | Undo or redo your drawing |
| You are typing in a Mythic Pen text box | Undo or redo your typing |
| You are in Cursor mode | Go to the app you are using, as normal |

> [!TIP]
> Reset puts you in Cursor mode. If you clicked it by accident, press <kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>Z</kbd> or click **Undo** to get your screen drawings back. For a board, open that board first.

---

## 🔬 Part 3 · Deep-dive: how it works

### The big idea

Mythic Pen puts a see-through window over your whole screen. That window has two modes:

<div align="center">
<img src="assets/how-clicks-work.png" alt="You click. In Cursor mode the click passes through and the app gets it as normal. In Drawing mode the click is caught and a mark is drawn." width="860">
</div>

- **Cursor mode:** Windows is told to ignore the window, so clicks go straight through. Your drawings stay visible.
- **Drawing mode:** the window is filled with a colour so faint that you can't see it. That is enough for Windows to send clicks to Mythic Pen.
- **Nothing to show?** The window hides completely.

### The parts

<div align="center">
<img src="assets/parts.png" alt="The toolbar and shortcuts both tell Studio what you chose. Studio tells the overlay window, which holds the ink surface, which fills the document. Screenshot works on its own." width="860">
</div>

The toolbar and the shortcuts are made from the same list of commands, so they always do the same thing.

<details>
<summary><b>📁 What each file does</b></summary>

<br>

| File | Job |
| --- | --- |
| `src/App.cs` | Starts the app, the icon near the clock and the list of commands |
| `src/Studio.cs` | Remembers the current tool, colour, size and board |
| `src/Ink.cs` | The marks, their shapes, and undo and redo |
| `src/InkSurface.cs` | Turns mouse movement into marks, and fades them |
| `src/OverlayWindow.cs` | The see-through window and the text box |
| `src/ToolbarWindow.cs` | The toolbar |
| `src/Screenshot.cs` | Picks an area, saves it and copies it |
| `src/System.cs` | The few direct calls to Windows |
| `tests/` | Automatic checks |
| `assets/` | The icon and the pictures on this page |
| `build.ps1` | Runs the checks, then builds the app |

</details>

<details>
<summary><b>✏️ How a line stays smooth</b></summary>

<br>

Windows does not report every point your mouse passes. It reports quick samples. Joining them with straight lines looks jagged, so Mythic Pen draws a gentle curve through the middle of each pair of points.

</details>

<details>
<summary><b>↩️ How undo works</b></summary>

<br>

A mark never changes after it is drawn. Before each action, the app remembers the list of marks as it was. Undo goes back to that list. It keeps up to 200 steps.

Moving works the same way. The old mark is swapped for a copy in the new place, so undo can put the old one back. A whole drag counts as one step.

One eraser drag counts as one step, even if it removed ten marks. The screen, whiteboard and blackboard each have their own drawings and their own undo.

</details>

<details>
<summary><b>✨ How fading ink works</b></summary>

<br>

<div align="center">
<img src="assets/fading.png" alt="You finish a mark, it stays solid for 1 second, fades away over 0.8 seconds, and is gone." width="860">
</div>

Fading marks are kept apart from normal ones, so Undo does not bring them back.

</details>

<details>
<summary><b>📸 How screenshots work</b></summary>

<br>

1. The toolbar hides, so it is not in the picture.
2. The app takes one picture of the screen, with your drawings on it.
3. You drag over the part you want. Enter keeps the whole screen, and Esc cancels.
4. That part is saved in `Pictures\Mythic Pen` and copied, ready to paste.

</details>

### Build it yourself

You don't need to install anything. Windows already includes the tools.

1. Choose **Code → Download ZIP** at the top of this page, then extract it.
2. Open PowerShell in that folder and run:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

This runs 157 automatic checks, then creates `Mythic Pen.exe`. The checksum will be different from the download, because each build gets its own time stamp.

---

## 🔒 Part 4 · Security, Scope & Metadata

### Security

What the app does and does not do. You can check all of it in the [`src`](src) folder.

| | Question | Answer |
| :---: | --- | --- |
| 🌐 | Does it use the internet? | **No.** There is no network code in it. |
| ⌨️ | Does it record my typing? | **No.** Windows tells it only when one of its own shortcuts is pressed. It sees other typing only inside its own Text box. It also checks whether Shift is held while you draw. |
| 📸 | Does it watch my screen? | **No.** It takes a picture only when you press Screenshot. |
| 💾 | What does it save? | **Only your screenshots**, in `Pictures\Mythic Pen`. |
| 🛡️ | Does it need administrator rights? | **No.** |
| 📦 | Does it use other people's packages? | **No.** Only what comes with Windows. |

**Two things to remember**

- A screenshot shows everything in the area you pick. Check for private details before you share it.
- Screenshots are also copied. If you use Windows clipboard history or sync, Windows may keep a copy.

**Found a security problem?** [Open an issue](https://github.com/Itsloai121/mythic-pen/issues). Please leave out passwords and private details, because issues are public.

### Scope

| ✅ It does | ❌ It does not |
| --- | --- |
| Draw over your screen | Change the files or apps underneath |
| Save screenshots | Save drawings after you close it |
| Work offline | Record video |
| Run when you open it | Start by itself with Windows |

**Known limits**

- It uses about 220 MB of memory while running.
- Your colour and size go back to the defaults each time you open it.
- It has been tested on one screen. Two screens with different zoom levels may look slightly off.
- Some full-screen games may cover it.

### Metadata

| | |
| --- | --- |
| **Version** | 1.1.0 |
| **Made by** | [Itsloai121](https://github.com/Itsloai121) |
| **Language** | C# with WPF |
| **Works on** | Windows 11, 64-bit |
| **Needs** | .NET Framework 4.8, already part of Windows 11 |
| **Download size** | 90 KB |
| **Licence** | [MIT](LICENSE). You can use, change and share the code, even in paid projects, as long as you keep the copyright and licence text with it. It comes with no warranty. |

Mythic Pen is an independent project. It is not connected to any other screen-drawing app.

<div align="center">
<br>
<img src="assets/MythicPen.png" alt="" width="64">
<br>
<sub><b>Mythic Pen</b> · Draw on anything.</sub>
</div>
