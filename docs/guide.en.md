# Shinku Pet user guide

[English home](../README.en.md) · [中文使用指南](guide.zh-CN.md)

The app uses Chinese menus. Right-click Shinku or click her icon in the Windows system tray to find the labels in **bold**.

[Desktop demo](demo.gif) · [Desktop](#desktop-controls) · [Backups and updates](#backups-and-updates) · [Idle and sleep](#idle-and-sleep) · [Games](#game-mode) · [Controllers](#controllers) · [Outfits and themes](#outfits-and-themes) · [Outlook](#outlook-alerts) · [Cursor and removal](#cursor-and-removal)

## Desktop controls

| To do this | Try this |
| --- | --- |
| Open the menu | Right-click Shinku for **换装与主题** (outfits and themes), **游戏模式** (game mode), **暂停互动** (pause), **鼠标穿透** (click-through), **隐藏真红** (hide) and **设置** (settings). A left-click on Shinku never opens the menu. |
| Move or resize Shinku | Drag her with the left mouse button. On the desktop, she leans gently as you drag her left or right and settles upright when you stop or let go. Under **设置 → 桌面**, **锁定位置** locks her position and **桌宠大小** lets you choose 112, 152, 200, 256, 320, 400 or 480 px. The default is 200 px. Updates keep your chosen size. |
| Give her a pat | Hold the left button on Shinku without dragging. She closes her eyes, then peeks. Release after at least 0.23 seconds to see her hold up a heart. This works on the desktop with **固定握柄** off. If it is on, she winks instead. |
| See mouse reactions | Click away from Shinku. A left-click makes her poke forward and a right-click makes her hold up an open palm. She points right for side button 1 and left for side button 2. In the Daily outfit, scrolling adds a cat-ear headband and a paw pose. A middle-click gives just the paws. |
| Use the tray | When Shinku is visible, left-click or right-click her tray icon to open the tray menu. This menu also includes **退出桌宠** (exit). |
| Click through her | Enable **鼠标穿透** to pass clicks and touches to the window underneath. One switch covers the desktop and games. Turn it off in the tray menu. |
| Hide or find her | Choose **隐藏真红**. Only the tray can bring her back. Left-click her icon or right-click it and choose **唤回真红**. Launching the EXE again won’t bring her back or move her. |
| Return to the main screen | Choose **移回主屏右下角** under **设置 → 桌面** or in the tray menu. This command appears only when Shinku is visible and click-through is off. |
| Launch at sign-in | Turn on **设置 → 桌面 → 开机自启动** once the EXE is where you plan to keep it. |

All four built-in outfits use 480 px artwork for left-clicks, right-clicks and both side buttons. The colors match each outfit’s idle pose.

With **设置 → 键鼠 → 眼珠跟随鼠标** enabled, moving the pointer alone moves only Shinku’s eyes. She [follows the pointer](gaze-demo.gif) throughout these gestures. Leave the pointer still for a few seconds and she gradually looks ahead. She may glance back once. When she reads, her gaze follows the page. Tracking pauses when both eyes are closed, while she holds a controller and when you use a custom theme.

### Position and click-through

Open **设置 → 桌面** to find these controls.

- **轻吸附** (edge snap) gently settles Shinku 8 px from the edge of the work area when you release her nearby. The game desk uses its own boundaries.
- **位置记忆…** (saved positions) shows the positions saved for each monitor and resolution. The app records the position relative to the available space and tries to restore it when your displays change.
- **穿透时智能避让** (fade on hover) works with **鼠标穿透** enabled in the main menu. Hold the pointer over Shinku for a quarter of a second and she fades. Move it away and she returns to full opacity. You can turn off fading while keeping click-through enabled.

### Backups and updates

1. Choose **设置 → 桌面 → 配置备份与恢复 → 导出配置…** to save preferences, game profiles and screen positions in a ZIP. Mailbox credentials, theme files, cursor studio settings and Windows startup entries stay on the computer.
2. If you use a custom theme, export it separately from the wardrobe and import it on the destination computer first. Choose **恢复配置…** to restore the settings ZIP. Check the number of game profiles and screen positions before confirming the replacement.
3. Choose **设置 → 桌面 → 检查更新…** to check GitHub for a stable release. If a newer ZIP with a checksum is available, select **下载并校验 ZIP…** and choose where to save it. The app checks the size and SHA-256 digest. To install, select **退出桌宠** in the tray, then unpack the ZIP and replace the EXE yourself.

### Click timing

Right-click Shinku and open **设置 → 键鼠 → 点击反馈频率…**. These settings apply to the left, right and both side buttons when you click away from Shinku on the desktop.

- **One gesture per burst (default).** The first click triggers a gesture immediately. Rapid clicks share a timer, even if you switch buttons. They won’t restart, extend or queue the gesture. Choose a pause for each row below. The timer starts over with each click.
- **Every click.** Check **无间隔（每次点击都响应）** for an immediate response to every press. Clicking again restarts the gesture or switches to the one for the new button, even if the previous gesture is still playing. Uncheck it to use your saved pauses again.

Select **确定** to save. To reset the settings, choose **恢复默认** and confirm.

| Time since the last click | Short | Default | Long |
| --- | --- | --- | --- |
| One click | 0.5 s | 0.65 s | 0.75 s |
| Two clicks | 0.8 s | 0.9 s | 1 s |
| Three or more | 1.1 s | 1.2 s | 1.6 s |

In all four outfits, Shinku extends her arm with both eyes open. The top row shows **side button 1 (XButton1)** pointing right for 560 ms. The bottom row shows **side button 2 (XButton2)** pointing left for 480 ms. The pauses above do not change how long a single gesture lasts.

![Shinku in all four outfits, pointing right in the top row and left in the bottom row](side-gestures.png)

Custom themes use their own left and right click poses. Clicks on Shinku, the wheel, middle button, fixed controller pose and game mode keep their own behavior.

### Fullscreen video and presentations

**设置 → 桌面 → 全屏视频与演示时避让** is on by default. Shinku steps out of view when a supported player or presentation fills her screen in the foreground. She returns when you exit fullscreen or switch to a regular window. Fullscreen windows on other monitors leave her in place.

- Supported apps include VLC, PotPlayer, mpv, PowerPoint and WPS Presentation. Configured games and manually pinned game profiles take priority.
- In browsers such as Edge, Chrome and Firefox, Windows must also report an active media session playing in that browser. Pressing F11 alone won’t trigger this feature. Some sites and videos may go undetected.
- If Windows reports that playback has paused in the same fullscreen window, Shinku waits about four seconds before returning. This keeps her out of view during brief pauses and buffering.
- To keep Shinku visible, turn off the option from the tray menu. If you manually choose **隐藏真红**, she stays hidden after you exit fullscreen. Use the tray icon to bring her back.

### Choose what appears as you type

All four built-in outfits have high-resolution typing animations. Her hands move independently, so one hand can press a key while the other keycap springs back. Choose a setting on first launch or change it under **设置 → 键鼠** (keyboard and mouse).

| Option | Effect |
| --- | --- |
| **显示键位气泡** | Show key names in bubbles. Repeated presses can appear as `A × 3`. |
| **只看敲键动作** | Keep the typing animation and hide desktop key names. |
| **关闭键盘互动** | Disable keyboard reactions on the desktop and in games. |

At first launch, **显示键位气泡** also turns on game key labels. Closing the window without choosing leaves keyboard interaction off. After setup, **游戏模式 → 显示游戏键位** controls game labels separately.

> **Before typing a password or sharing your screen**, select **暂停互动** to pause input, or hide Shinku. Bubbles can reveal keys pressed in other windows. Even blank game keycaps can show which keys you press. Choose **恢复互动** to resume.

Shinku Pet processes keyboard and mouse events locally through Windows Raw Input. It keeps no keystroke log and uploads no input data. Keyboard, mouse, controller and mail checks pause when you hide Shinku, pause interaction or lock Windows, and while she steps aside for fullscreen playback or a presentation.

## Idle and sleep

On the desktop, Shinku waits **12–18 seconds** between idle actions. She breathes gently, blinks at irregular intervals and occasionally blinks twice. Each action ends in her standing pose. A click or a detected keystroke can interrupt it.

Each outfit has its own set of regular actions. Shinku shuffles them each round and starts the next round with a different action. In all four outfits, she holds her teacup with both hands. As she reads, her eyes scan the page line by line with an occasional blink. She stays on the same page throughout.

| Idle action | Duration | Outfits |
| --- | --- | --- |
| Read | 15 seconds | All four |
| Hold a steaming cup of cocoa | 9.6 seconds | Christmas, except December 25 |
| Write in her diary | 8.2 seconds | Daily |
| Follow a butterfly | 6.4 seconds | White Dress |
| Hold a wrapped gift | 6.2 seconds | Christmas, December 25 only |
| Drink tea | 9 seconds | All four |
| Look down at a flower | 6.1 seconds | White Dress |
| Wave a pencil | 4.8 seconds | Daily |
| Adjust glasses | 3.8 seconds | Daily |
| Hold up a heart | 3.5 seconds | Daily |
| Adjust glasses | 3.4 seconds | Casual with glasses on |
| Think | 3.2 seconds | Daily |
| Fold arms | 2.65 seconds | Daily |

Some actions depend on your computer’s local clock. In Daily, Shinku may rub her eyes from 5 a.m. until 10 a.m. and yawn from 10 p.m. until 5 a.m. In all four outfits, tea and reading are more likely between noon and 5 p.m. From 5 p.m. until 8 p.m., she may gaze into the distance in Daily, White Dress or Christmas. She never changes outfits automatically for a holiday.

![Shinku rubbing her eyes, writing in a diary, watching a butterfly and holding a gift](idle-scenes.png)

Occasionally she watches a white feather drift down on either side of her face. In Christmas, she watches a six-pointed snowflake. Her hands stay still and her eyes briefly linger before looking ahead. The gesture lasts about 5.4 seconds. In the wardrobe, select **特殊** (special actions) and choose **白羽 · 左** or **白羽 · 右** for the left or right path. In Christmas, choose **雪花 · 左** or **雪花 · 右**.

[Compare the feather, flower, glasses and cocoa poses](quiet-moments.png)

After **60 seconds without input**, Shinku falls asleep in any built-in outfit, including during game mode or while holding a controller. If the next action would run past that point, she waits quietly. Her breathing slows as she sleeps. The app redraws less often and checks the controller less frequently to save power. Move the mouse a little, click or press a monitored key to wake her. She returns to the previous mode.

## Game mode

By default, Shinku checks which game is in the foreground. When it matches a profile, she turns sideways at a small desk, tapping the keyboard with one hand and moving the mouse with the other. [See the side view in all four outfits](game-preview.png). Switching away clears the keys and mouse position and restores desktop controls. Game mode takes priority over **固定握柄**.

### Set the direction and desk layout

Open **游戏模式 → 配置游戏与按键** and find **所有游戏** (all games) at the bottom. Choose a layout and click **保存配置**. These settings apply to every game.

- **自动** (automatic) makes Shinku face right on the left half of her monitor and left on the right half. She turns when the center of her window crosses the monitor’s midpoint. At the exact midpoint she keeps her current direction.
- **朝左** (face left) or **朝右** (face right) keeps her facing the same way wherever you move her.
- **键鼠对调** (swap keyboard and mouse) is on by default. When she faces right, the keyboard is on the left and the mouse is on the right. They switch sides when she faces left. Uncheck this option to reverse the layout. Key labels stay readable, and the virtual mouse moves in the same direction as yours.

When you drag Shinku to a screen edge, the whole desk stays in the work area. If she needs more room when a game starts, she moves inward temporarily. She returns to her previous desktop position when you leave the game unless you dragged her to a new spot.

### Set up a game

1. Open **游戏模式 → 配置游戏与按键**. Edit a profile or choose **＋ 添加游戏**. Pick a running game from the list, use **浏览…** to browse, or type its EXE filename. If a launcher starts the game, check which EXE actually runs the game.
2. Choose **1–12 keys** from the common keys or select **＋ 录入按键** and press a key. Click a selected key to remove it. Choose **保存配置** to save. The selection only changes the display. Your in-game bindings stay intact.
3. To test without launching the game, choose a profile under **手动固定游戏**. It stays pinned for this session until you select **自动识别前台游戏** to restore automatic switching or **关闭游戏模式** to turn game mode off.

The ten presets cover Monster Hunter: World, Monster Hunter Rise, CS2, Celeste, The Binding of Isaac, Deep Rock Galactic, Astral Party (China and global editions), Slay the Spire 2 and DELTARUNE. Adjust the defaults to match your bindings. Profiles live in `%LOCALAPPDATA%\ShinkuPet\games.tsv`. **恢复预设** replaces the entire list of games and keys.

### What the desk shows

- **Keyboard.** Only the selected keys appear. W, A, S and D are periwinkle. Space and Enter are pink. Held keys light up together. Shinku taps the most recent key with a rounded palm. When you release it, the keycap springs back and she returns to a key you’re still holding. For key names only in games, choose **设置 → 键鼠 → 只看敲键动作**, then enable **游戏模式 → 显示游戏键位**. With labels off, the blank keycaps still light up when pressed. Keyboard interaction must be on for either display.
- **Mouse.** Her hand and mouse move together across the feather-patterned mat and stop where you leave them. Relative movement works even when the game locks the pointer to the center. **游戏模式 → 鼠标跟随** controls this movement independently of clicks and desktop eye tracking.
- **Buttons.** The front of the mouse points toward you. A left click lights the cap on your right and a right click lights the one on your left. The two thumb switches sit on the right edge. Windows `XButton2` lights the lower **1** and `XButton1` lights the upper **2**. This stays consistent when Shinku turns or the devices swap places. The middle button, wheel and simultaneous presses have independent feedback. The in-game lights work independently of the desktop pointing gestures. If your mouse driver remaps a button to a key, Shinku receives that key.

  ![Left click, right click, two thumb switches and middle click in both poses](mouse-buttons.png)

- **Headset.** Toggle **游戏模式 → 猫耳耳机** to show the cat-ear headset in games. Key presses, clicks and scrolling all light up the paw on the visible earcup. The microphone is decorative. The app captures no audio.
- **Expression.** Shinku usually smiles and blinks naturally. Sustained rapid input brings on a [focused expression](game-focus.gif). She relaxes about 2.5 seconds after you stop.

To trigger the focused expression, keep up an average of at least four actions per second for **eight consecutive seconds**, with at least two in each second and at least three in the last. The app counts up to six actions per second. Selected key presses, mouse clicks and wheel movements count. Scrolling counts at most once every 165 milliseconds. Moving the mouse, holding a key or tapping quickly for a moment won’t trigger it.

**Troubleshooting.** If a game fails to trigger the desk, check the foreground EXE or pin the profile manually. If clicks pass through Shinku, check **鼠标穿透** in the tray menu. Switching games leaves this setting unchanged. If exclusive fullscreen hides Shinku, try a borderless window.

[Watch the keyboard and mouse demo with simulated input](keyboard-demo.gif)

## Controllers

In game mode, controller input can wake Shinku and reset the sleep timer. To see controller poses in a game, choose **游戏模式 → 关闭游戏模式** to turn off game mode.

Open **设置 → 手柄** to see the XInput controller count. **自动检测并切换** lets controller input switch Shinku into the controller pose. Press A or Y for a hop, X for a wink or B for a surprised look. The D-pad, both sticks, shoulder buttons and triggers also have reactions.

- A detected keypress or mouse click returns her to desktop controls. She allows about 1.2 seconds for a disconnected controller to reconnect.
- Enable **固定握柄** to keep the controller pose even without a controller. Keyboard bubbles can still appear.
- Choose **试看手柄动作** for a demo without hardware. Press a monitored key, click or choose **停止演示** to stop it.

## Outfits and themes

Choose an outfit directly under **换装与主题** or open **衣橱与二创主题…** to try it on first. Select **应用装扮** to apply your choices or **取消** to leave the desktop unchanged.

![Wardrobe with outfit and action previews](wardrobe.png)

- Select **待机** (idle), **键鼠** (keyboard and mouse), **游戏** (games), **手柄** (controller) or **特殊** (special actions). Pause, scrub, loop or play at 0.5×, 1× or 1.5× speed. Seasonal actions are available to preview year-round.
- Open **试穿设置** to try the game headset, adjust game orientation or pin the controller pose. **应用装扮** saves these settings along with your outfit. Looping and playback speed affect only the preview.

[Compare tea, reading, sleep and heart poses](outfit-actions.png).

To compare the same action, pause playback, drag the slider and switch outfits. If both outfits support the action, the wardrobe keeps your place. For example, choose **特殊 → 推眼镜** in **日常装** (Daily), then switch to **私服** (Casual) with glasses on to compare the two gestures.

[Compare outfits](outfits.png) · [See the Santa hat in motion](hat-motion.gif)

Select **私服** (Casual) to show **贝雷帽** (beret) and **私服眼镜** (glasses) in the wardrobe and under **换装与主题**. Both switches start on. You can [wear either accessory, both or neither](casual-glasses.png). The same choices apply on the desktop and in games, even after you switch outfits or restart.

- Taking off her glasses stops the adjustment gesture immediately. Her regular idle choices are then tea and reading. Put the glasses back on to restore the gesture.
- Scroll and she keeps her beret if it’s on. If it’s off, she wears the cat-ear headband. Her glasses stay as selected. The headset in game mode has a separate switch.

### Import or make a theme

Open **换装与主题 → 衣橱与二创主题**. There is **one custom slot**. Before replacing it, select the current theme and choose **导出所选…** to back it up.

To try **阅读时光** (Reading Time) from the full Windows package, choose **导入 ZIP…** and select `ReadingTime.zip` directly. Leave the theme zipped. Choose **应用装扮** to save it.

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

Messages that arrive together share one envelope gesture lasting about 3.5 seconds. Each built-in outfit has its own envelope pose. With a custom theme, Shinku briefly switches to Daily for the gesture and then returns to your theme. A click or keystroke can interrupt her. Alerts wait while she sleeps, plays a game or holds a controller. Mail checks pause when you hide Shinku, pause interaction or lock Windows, and while she steps aside for fullscreen playback or a presentation.

### Data and permissions

Browser sign-in uses PKCE and requests `Mail.ReadBasic` and `offline_access`. The app requests the Inbox ID, message IDs and received times only. It skips subjects, senders, bodies and attachments. It never sends mail or marks messages as read.

Windows encrypts the mailbox nickname, app and tenant IDs, Inbox ID and refresh token for the current Windows user under `%LOCALAPPDATA%\ShinkuPet\Outlook`. To remove one mailbox, select it under **管理邮箱…** and choose **断开并清除本机授权**. This removes local credentials. To revoke Microsoft-side consent as well, remove the app from your Microsoft account permissions.

## Cursor and removal

![Dusk Coast cursor studio](cursor-studio.png)

1. Choose **设置 → 桌面 → 真红光标** to open the cursor studio. Select **EN** in the lower-right corner for English or **中文** for Chinese. The standalone app and the studio share your language preference. Shinku Pet’s own menus stay in Chinese.
2. Move the pointer into the preview to try it at actual size. Click the sun or moon to switch backgrounds. Open the **Gallery** to see all 17 animations at once. Select a card for a closer look, choose **Try it** and move the pointer into the preview. Move it out to return to your current cursor.
3. Turn on **Custom** to adjust cursor and sticker sizes separately, each with 25 levels. Turn off **Show stickers** to hide the sticker. **Native** (level 17) is the highest level that keeps the original Windows cursor size. Applying level 18 or higher can also enlarge system cursors in other apps.
4. Choose **Install and apply** to back up your Windows cursors and apply the new set. For later adjustments, choose **Apply changes**. Shinku Pet and the standalone cursor app share settings and the original backup under `%LOCALAPPDATA%\ShinkuPointer`.
5. **The cursors stay active after you close the studio or exit Shinku Pet.** Choose **Restore** in the studio to restore your original cursors. Keep the shared cursor folder until you’ve restored them.

Open **Effects** in the upper right and choose Letter, Diary or Beacon. Pick a favorite, choose **Random** for a different draw each session, or select **Off** to skip transitions. Interface, transition and interaction sounds have separate volume controls. Letter is the default. In Random mode the opening and closing animations match. Preview both and click or press Esc to skip. Click Shinku on the home screen to see her react.

![Effects and sound](cursor-effects-en.png)

The buttons beside the sliders preview individual sounds. The speaker button mutes all three. The standalone cursor app shares these settings automatically. You do not need to reapply your Windows cursors.

- **To update**, follow [Backups and updates](#backups-and-updates). Your preferences and custom theme carry over.
- **To remove**, first choose **Restore** in the cursor studio if you want your original cursors back. Turn off **设置 → 桌面 → 开机自启动** if enabled, disconnect any mailboxes under **设置 → 来信 → 管理邮箱**, choose **退出桌宠** from the tray menu and delete the program. To clear settings, game profiles, the custom theme and remaining local credentials, delete `%LOCALAPPDATA%\ShinkuPet`.

**Do not repost, redistribute or use this project for profit without permission from the relevant rights holders.** See [copyright and terms of use](../COPYRIGHT.md).
