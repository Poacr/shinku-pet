# Shinku Pet user guide

[English home](../README.en.md) · [中文使用指南](guide.zh-CN.md)

The app uses Chinese menus. Right-click Shinku or click her icon in the Windows system tray to find the labels in **bold**.

[Desktop demo](demo.gif) · [Desktop](#desktop-controls) · [Idle and sleep](#idle-and-sleep) · [Games](#game-mode) · [Controllers](#controllers) · [Outfits and themes](#outfits-and-themes) · [Outlook](#outlook-alerts) · [Cursor and removal](#cursor-and-removal)

## Desktop controls

| To do this | Try this |
| --- | --- |
| Open the menu | Right-click Shinku for **换装与主题** (outfits and themes), **游戏模式** (game mode), **暂停互动** (pause), **鼠标穿透** (click-through), **隐藏真红** (hide) and **设置** (settings). A left-click on Shinku never opens the menu. |
| Move or resize Shinku | Drag her with the left mouse button. Under **设置 → 桌面**, **锁定位置** locks her position and **桌宠大小** offers five sizes from 112 to 320 px, with 200 px as the default. |
| Give her a pat | Hold the left button on Shinku without dragging. She closes her eyes, then peeks. Release after at least 0.23 seconds to see her hold up a heart. This works on the desktop with **固定握柄** off. If it is on, she winks instead. |
| See mouse reactions | Left-click elsewhere for a poke or right-click to see her raise a hand. In the Daily outfit, scrolling adds a cat-ear headband and a paw pose. A middle-click gives just the paws. |
| Use the tray | When Shinku is visible, left-click or right-click her tray icon to open the tray menu. This menu also includes **退出桌宠** (exit). |
| Click through her | Enable **鼠标穿透** to pass clicks and touches to the window underneath. One switch covers the desktop and games. Turn it off in the tray menu. |
| Hide or find her | Choose **隐藏真红**. Only the tray can bring her back. Left-click her icon or right-click it and choose **唤回真红**. Launching the EXE again won’t bring her back or move her. |
| Return to the main screen | Choose **移回主屏右下角** under **设置 → 桌面** or in the tray menu. This command appears only when Shinku is visible and click-through is off. |
| Launch at sign-in | Turn on **设置 → 桌面 → 开机自启动** once the EXE is where you plan to keep it. |

With **设置 → 键鼠 → 眼珠跟随鼠标** enabled, Shinku follows the pointer with her eyes. Breathing and blinking continue independently. All four built-in outfits support [eye tracking](gaze-demo.gif). It pauses while her eyes are closed, while she holds a controller and when you use a custom theme.

### Choose what appears as you type

Choose a setting on first launch or change it under **设置 → 键鼠** (keyboard and mouse).

| Option | Effect |
| --- | --- |
| **显示键位气泡** | Show key names in bubbles. Repeated presses can appear as `A × 3`. |
| **只看敲键动作** | Keep the typing animation and hide desktop key names. |
| **关闭键盘互动** | Disable keyboard reactions on the desktop and in games. |

At first launch, **显示键位气泡** also turns on game key labels. Closing the window without choosing leaves keyboard interaction off. After setup, **游戏模式 → 显示游戏键位** controls game labels separately.

> **Before typing a password or sharing your screen**, select **暂停互动** to pause input, or hide Shinku. Bubbles can reveal keys pressed in other windows. Even blank game keycaps can show which keys you press. Choose **恢复互动** to resume.

Shinku Pet processes keyboard and mouse events locally through Windows Raw Input. It keeps no keystroke log and uploads no input data. Hiding Shinku or pausing interaction stops keyboard, mouse and controller monitoring.

## Idle and sleep

On the desktop, Shinku waits **12–18 seconds** between idle actions. Each action ends in her standing pose. A click or a detected keystroke can interrupt it.

In **Daily**, Shinku shuffles seven actions. Each appears once per round, and the next round starts with a different action. In **White Dress**, **Casual** and **Christmas**, she chooses tea or reading at random, then alternates between the two. She holds the cup with both hands and reads the same page throughout.

| Idle action | Duration | Outfits |
| --- | --- | --- |
| Read | 15 seconds | All four |
| Drink tea | 9 seconds | All four |
| Wave a pencil | 4.8 seconds | Daily |
| Adjust glasses | 3.8 seconds | Daily |
| Hold up a heart | 3.5 seconds | Daily |
| Think | 3.2 seconds | Daily |
| Fold arms | 2.65 seconds | Daily |

After **60 seconds without input**, Shinku falls asleep in any built-in outfit, including during game mode or while holding a controller. If the next action would run past that point, she waits quietly. Move the mouse a little, click or press a monitored key to wake her. She returns to the previous mode.

## Game mode

By default, Shinku checks which game is in the foreground. When it matches a profile, a small desk appears. The hand on the left of the screen taps the keyboard and the one on the right moves the mouse. Switching away clears the keys and mouse position and restores desktop controls. Game mode takes priority over **固定握柄**.

### Set up a game

1. Open **游戏模式 → 配置游戏与按键**. Edit a profile or choose **＋ 添加游戏**. Pick a running game from the list, use **浏览…** to browse, or type its EXE filename. If a launcher starts the game, check which EXE actually runs the game.
2. Choose **1–12 keys** from the common keys or select **＋ 录入按键** and press a key. Click a selected key to remove it. Choose **保存配置** to save. The selection only changes the display. Your in-game bindings stay intact.
3. To test without launching the game, choose a profile under **手动固定游戏**. It stays pinned for this session until you select **自动识别前台游戏** to restore automatic switching or **关闭游戏模式** to turn game mode off.

The ten presets cover Monster Hunter: World, Monster Hunter Rise, CS2, Celeste, The Binding of Isaac, Deep Rock Galactic, Astral Party (China and global editions), Slay the Spire 2 and DELTARUNE. Adjust the defaults to match your bindings. Profiles live in `%LOCALAPPDATA%\ShinkuPet\games.tsv`. **恢复预设** replaces the entire list of games and keys.

### What the desk shows

- **Keyboard.** Only the selected keys appear. Held keys light up together. Shinku taps the most recent key and returns to a key still held when you release it. For key names only in games, choose **设置 → 键鼠 → 只看敲键动作**, then enable **游戏模式 → 显示游戏键位**. Turning labels off leaves the keycaps blank. Keyboard interaction must be on for either display.
- **Mouse.** The hand and mouse move together and stop where you leave them. Relative movement works even when the game locks the pointer to the center. **游戏模式 → 鼠标跟随** controls this movement independently of clicks and desktop eye tracking.
- **Buttons.** Left, right and middle clicks, scrolling and both side buttons have their own reactions. In games, Windows `XButton2` lights the lower **1** and `XButton1` lights the upper **2**. The thumb follows. On the desktop the Windows numbering stays unchanged. If your mouse driver remaps a button to a key, Shinku receives that key.
- **Headset.** Toggle **游戏模式 → 猫耳耳机** to show the cat-ear headset in games. The left paw lights up for keyboard taps and the right for clicks or scrolling. The microphone is decorative. The app captures no audio.

**Troubleshooting.** If a game fails to trigger the desk, check the foreground EXE or pin the profile manually. If clicks pass through Shinku, check **鼠标穿透** in the tray menu. Switching games leaves this setting unchanged. If exclusive fullscreen hides Shinku, try a borderless window.

[Watch the keyboard and mouse demo with simulated input](keyboard-demo.gif)

## Controllers

While the game desk is visible, controller input only resets the sleep timer. To see controller poses in a game, choose **游戏模式 → 关闭游戏模式** to turn off game mode.

Open **设置 → 手柄** to see the XInput controller count. **自动检测并切换** lets controller input switch Shinku into the controller pose. Press A or Y for a hop, X for a wink or B for a surprised look. The D-pad, both sticks, shoulder buttons and triggers also have reactions.

- A detected keypress or mouse click returns her to desktop controls. She allows about 1.2 seconds for a disconnected controller to reconnect.
- Enable **固定握柄** to keep the controller pose even without a controller. Keyboard bubbles can still appear.
- Choose **试看手柄动作** for a demo without hardware. Press a monitored key, click or choose **停止演示** to stop it.

## Outfits and themes

Choose an outfit directly under **换装与主题** or open **衣橱与二创主题** to preview it and choose **应用装扮** to wear it. All four have keyboard, mouse, game and controller poses. [Compare tea, reading, sleep and heart poses](outfit-actions.png).

| Outfit | Details |
| --- | --- |
| **日常装** · Daily | A white coat over a blue vest, a sailor collar with two red stripes, a heart cutout in the white panel and a red bow. |
| **白裙** · White Dress | A white dress with a slim red belt. |
| **私服** · Casual | A red plaid beret, a red tie and glasses with red lower rims and translucent white highlights along the top. |
| **圣诞装** · Christmas | A red cape, white fur collar, gold bell and [moving Santa hat](hat-motion.gif). The brim follows her head and the tip and pom-pom sway. The hat shrinks to make room for the headset ears in games. |

### Import or make a theme

Open **换装与主题 → 衣橱与二创主题**. There is **one custom slot**. Before replacing it, select the current theme and choose **导出所选…** to back it up.

To try **阅读时光** (Reading Time) from the full Windows package, choose **导入 ZIP…** and select `ReadingTime.zip` directly. Leave the theme zipped.

To make your own theme, export a built-in outfit with **导出所选…**. The export includes its heart pose, `love.png`. Replace the artwork with transparent PNGs. A centered 320 × 320 px drawing with a little transparent padding works well. Zip the PNGs directly at the archive root, without folders or extra files.

Only `idle.png` is required. The importer accepts these 14 filenames.

```text
idle.png  blink.png  peek.png  type.png   left.png      right.png  wheel.png
pad.png   jump.png   wink.png  focus.png  surprise.png  sleep.png  love.png
```

Each PNG can be up to 1024 × 1024 px and 6 MiB. The uncompressed files must total 32 MiB or less. Missing poses fall back to a related pose or `idle.png`. Themes use static images and run no scripts. In game mode, a custom theme temporarily switches to Daily and returns when you leave.

## Outlook alerts

On the desktop, try **设置 → 来信 → 预览举信** for a preview without signing in. Automatic alerts work with one or more Microsoft-hosted Outlook.com or Microsoft 365 work or school mailboxes. Adding another provider's account to the Outlook client does not make it eligible. Mail checks stay off until you connect a mailbox.

### Connect a mailbox

1. Register an app in [Microsoft Entra](https://entra.microsoft.com/#view/Microsoft_AAD_RegisteredApps/ApplicationsListBlade). For both personal and school accounts, select accounts in any organizational directory and personal Microsoft accounts. If your organization restricts registration or consent, contact its administrator.
2. Under **Authentication → Add a platform → Mobile and desktop applications**, set the redirect URI to `http://localhost`. Under **API permissions**, add the Microsoft Graph delegated permission `Mail.ReadBasic`. See [Microsoft’s desktop app registration guide](https://learn.microsoft.com/en-us/entra/identity-platform/scenario-desktop-app-registration).
3. Copy the **Application (client) ID** from **Overview**. In Shinku Pet, open **设置 → 来信 → 管理邮箱…**. The **添加邮箱** form opens automatically for your first account. For another mailbox, click **添加邮箱**. The **配置步骤** link on this form opens the setup steps. Enter a nickname under **邮箱昵称** and paste the ID into **应用程序（客户端）ID**. Leave **目录（租户）ID** blank for a multitenant app. For a single-tenant app, enter the directory ID.
4. Choose **登录并添加** and sign in on Microsoft's page in your browser. Never enter a password or client secret in Shinku Pet. Repeat for each mailbox. You can reuse the same multitenant app ID.

### When the envelope appears

Shinku Pet checks each Inbox for new messages about every 30 seconds through [Microsoft Graph](https://learn.microsoft.com/en-us/graph/api/message-delta?view=graph-rest-1.0). The first check after connection, restart or a sync reset skips existing messages. Calendar pop-ups, system notifications and read-status changes do not trigger alerts.

Pending messages share one envelope gesture in the Daily outfit for about 3.5 seconds. Shinku then returns to your outfit. A click or keystroke can interrupt her. Alerts wait while she sleeps, plays a game or holds a controller. Hiding Shinku or pausing interaction suspends polling.

### Data and permissions

Browser sign-in uses PKCE and requests `Mail.ReadBasic` and `offline_access`. The app requests the Inbox ID, message IDs and received times only. It skips subjects, senders, bodies and attachments. It never sends mail or marks messages as read.

Windows encrypts the mailbox nickname, app and tenant IDs, Inbox ID and refresh token for the current Windows user under `%LOCALAPPDATA%\ShinkuPet\Outlook`. To remove one mailbox, select it under **管理邮箱…** and choose **断开并清除本机授权**. This removes local credentials. To revoke Microsoft-side consent as well, remove the app from your Microsoft account permissions.

## Cursor and removal

1. Choose **设置 → 桌面 → 真红光标** to open the built-in cursor studio. No separate app is required. **鉴赏** previews all 17 pointer states, including normal selection, links and text.
2. **光标** (cursor) and **表情包** (sticker) each have 25 size levels. Adjust them independently or hide the sticker. Choose **原生** for level 17, the highest level that keeps the original Windows pointer size.
3. Choose **安装并应用** to back up your Windows cursors and apply the new set. For later adjustments, choose **应用更改**. Shinku Pet and the standalone cursor app share settings and the original backup under `%LOCALAPPDATA%\ShinkuPointer`.
4. **The cursors stay active after you close the studio or exit Shinku Pet.** Choose **恢复** in the studio to restore your original cursors. Keep the shared cursor folder until you’ve restored them.

- **To update**, choose **退出桌宠** from the tray menu before replacing the old EXE. Your preferences and imported theme carry over. Import the newer `ReadingTime.zip` again if you want the updated sample.
- **To remove**, first choose **恢复** if you want your original cursors back. Turn off **设置 → 桌面 → 开机自启动** if enabled, disconnect any mailboxes under **设置 → 来信 → 管理邮箱**, choose **退出桌宠** from the tray menu and delete the program. To clear settings, game profiles, the custom theme and remaining local credentials, delete `%LOCALAPPDATA%\ShinkuPet`.

**Do not repost, redistribute or use this project for profit without permission from the relevant rights holders.** See [copyright and terms of use](../COPYRIGHT.md).
