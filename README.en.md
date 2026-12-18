<h1 align="center">Shinku Pet · 真红桌宠</h1>

<p align="center">
  <a href="https://github.com/Poacr">By Poacr</a>　·　<a href="README.md">简体中文</a>　·　<strong>English</strong>　·　<a href="docs/guide.en.md">User guide</a>　·　<a href="https://github.com/Poacr/shinku-pet/releases">Releases</a>　·　<a href="https://github.com/Poacr/shinku-pet/issues">Report an issue</a>
</p>

<p align="center">
  <img src="docs/love.png" width="800" alt="Shinku holding a heart in her everyday outfit, white dress, checkered beret and Christmas outfit">
</p>

<p align="center">
  A little companion for Windows. Shinku types along with you, joins your games and falls asleep after a quiet minute.
</p>

<p align="center">
  <strong><a href="https://github.com/Poacr/shinku-pet/releases/latest/download/ShinkuPet-Windows.zip">Download for Windows (ZIP)</a></strong>　·　<a href="https://github.com/Poacr/shinku-pet/releases/latest/download/ShinkuPet.exe">Standalone EXE</a>　·　<a href="https://github.com/Poacr/shinku-pet/releases/latest">Latest release</a>
</p>

<p align="center">
  <strong>No reposting, redistribution or commercial use without permission.</strong>
  <a href="COPYRIGHT.md">Copyright and terms</a>
</p>

## Meet Shinku

Shinku Pet **v1.6.0** runs on **Windows 10 and 11** with **.NET Framework 4.8**. The app uses Chinese menus. This guide includes the labels you’ll see on screen. No administrator rights are needed.

1. Extract the ZIP and run `ShinkuPet.exe`. The standalone EXE also includes all four outfits.
2. Choose **只看敲键动作** on first launch and type a few letters to see Shinku tap along. Choose **显示键位气泡** if you want key names and repeat counts like `A × 3`.
3. Use the left mouse button to tap, hold or drag Shinku without opening a menu. Hold still until she closes her eyes, then let go to see her hold up a heart. If **固定握柄** is on, she’ll wink instead.
4. **Right-click Shinku** or **click her system tray icon** to open the menu. Shinku’s six menu items are **换装与主题** (outfits and themes), **游戏模式** (game mode), **暂停互动** (pause), **鼠标穿透** (click-through), **隐藏真红** (hide) and **设置** (settings).

One **鼠标穿透** switch covers the desktop and games. Turn it off from the tray menu. Once hidden, Shinku returns only through the tray. Left-click her icon or right-click it and choose **唤回真红**. The **移回主屏右下角** command is unavailable while she’s hidden or click-through is on. Launching the EXE again won’t bring her back or move her.

> [!CAUTION]
> Key bubbles can reveal what you type in other windows, including passwords. Games have a separate setting for key labels. Before recording, streaming or sharing your screen, select **暂停互动** to pause input or hide Shinku. The app processes keyboard and mouse input locally and does not log or upload keystrokes.

## Play a game together

<p align="center">
  <img src="docs/keyboard-demo.gif" width="680" alt="Simulated input in Monster Hunter World and Celeste. Shinku taps each game’s keys with one hand and moves the mouse with the other.">
</p>

Switch to a game with a profile and Shinku puts on her cat-ear headset and pulls up a miniature desk. Try a profile with `W` and `D`. Hold `W` and press `D`. Both keys light up as she reaches for `D`. Let go of `D` and her hand returns to `W`. Her other hand follows your mouse across the mat, with separate reactions for clicks, scrolling, the middle button and both side buttons.

- **Try it on the desktop** — Pick a preset under **游戏模式 → 手动固定游戏**. Choose **自动识别前台游戏** to resume automatic switching.
- **Pick your keys** — Choose 1–12 keys per game under **游戏模式 → 配置游戏与按键**. For labels only in games, select **设置 → 键鼠 → 只看敲键动作**, then enable **游戏模式 → 显示游戏键位**.
- **Grab a controller** — The game desk takes priority over controller poses. To see those poses, select **游戏模式 → 关闭游戏模式** to turn off game mode. Press A on an XInput controller for a little jump or X for a wink. Try **设置 → 手柄 → 试看手柄动作** for a preview without a controller.

[Game profiles and troubleshooting](docs/guide.en.md#game-mode) · [Controller guide](docs/guide.en.md#controllers) · [Headset preview](docs/game-preview.png)

## Back on the desktop

| Try this | What happens |
| --- | --- |
| [Move the pointer](docs/gaze-demo.gif) | Turn on **设置 → 键鼠 → 眼珠跟随鼠标** and Shinku follows the pointer with just her eyes. |
| [Scroll the wheel](docs/headband-mail.png) | In her Daily outfit, she slips on a cat-ear headband and raises her paws. |
| [Take a break](docs/rest.gif) | She waits 12–18 seconds between activities. In her Daily outfit, she might think, adjust her glasses, wave a pencil, fold her arms or hold up a heart. In all four outfits, she drinks tea, reads and falls asleep after 60 seconds without input. |
| [Change outfits](docs/outfit-actions.png) | Play in the Daily outfit, White Dress, Casual outfit with a plaid beret or Christmas outfit. Watch the [pom-pom on her Santa hat](docs/hat-motion.gif) sway as she moves. |
| [Get a new Outlook message](docs/guide.en.md#outlook-alerts) | Connect a Microsoft-hosted personal, school or work mailbox. When a new message arrives in your Inbox, she puts on her Daily outfit and holds up an envelope. Try **设置 → 来信 → 预览举信** before connecting. |

<p align="center">
  <img src="docs/headband-mail.png" width="640" alt="Shinku raising her paws, wearing her cat-ear headband and holding up an envelope">
</p>

**Make your own theme.** The ZIP includes the Reading Time sample. Open **换装与主题 → 衣橱与二创主题**, click **导入 ZIP** and select `ReadingTime.zip` without unpacking it. You can start a new theme with a single transparent `idle.png`. [See the theme format](docs/guide.en.md#import-or-make-a-theme)

**Mail alerts are optional.** Checks stay off until you register a Microsoft app and connect a mailbox. Shinku Pet checks about every 30 seconds, skips existing messages on first sync and requests only the Inbox ID, message IDs and received times. [Setup, permissions and disconnecting](docs/guide.en.md#outlook-alerts)

## Shinku Cursor

Open **设置 → 桌面 → 真红光标** for the built-in cursor studio. Choose **鉴赏** to preview all 17 pointer states. Adjust the cursor and sticker sizes independently. No separate app is required.

The first time you choose **安装并应用**, the studio backs up your current Windows cursors. Shinku Pet and the standalone cursor app share settings and that original backup. **The cursors stay active after you exit Shinku Pet.** Choose **恢复** in the studio to restore the original pointers.

## Build from source

For everyday use, download the [Windows ZIP](https://github.com/Poacr/shinku-pet/releases/latest/download/ShinkuPet-Windows.zip). With just the public repository, run this command from the project root in Windows PowerShell to build and test the pet without the cursor studio.

```powershell
.\build.ps1 -Test -WithoutCursor
```

The full build requires access to the private cursor source. Place `ShinkuPointer` and `ShinkuPet` in the same parent directory and run `.\build.ps1 -Package` from `ShinkuPet`. The script reads the cursor code and artwork, runs the tests and writes the full package to `dist`. [Windows builds](https://github.com/Poacr/shinku-pet/actions/workflows/windows.yml)

## Credits and copyright

Shinku Pet is an unofficial fan project by [Poacr](https://github.com/Poacr). [草薙真红’s desktop pet video](https://www.bilibili.com/video/BV1YwywzRE5j/) inspired the interactions. The outfits were redrawn using character stickers as references. The demo GIFs use the app’s renderer with simulated input. [Art notes in Chinese](docs/art-prompts.md)

© 2026 [Poacr](https://github.com/Poacr). The character and third-party materials belong to their respective rights holders. Personal, noncommercial use is welcome. Please share the [project link](https://github.com/Poacr/shinku-pet). **No reposting, redistribution or commercial use without permission.** [Full copyright notice](COPYRIGHT.md)
