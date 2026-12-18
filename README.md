# Music Cat · 桌面打碟猫

> 一个坐在你桌面上的黑猫 DJ。它跟着系统里正在播放的音乐打碟、眨眼、按垫子。
>
> A black cat DJ that lives on your desktop. It spins, blinks and hits the pads along with whatever music your system is playing.

**作者 / Author：TXJ（极帧社 FrameLab FY）· 15 岁独立开发者 / 15-year-old independent developer**

**开源协议 / License：MIT**

---

## 目录 / Table of Contents

- [这是什么 / What Is This](#这是什么--what-is-this)
- [截图 / Screenshots](#截图--screenshots)
- [功能详解 / Feature Details](#功能详解--feature-details)
- [技术实现 / How It Works](#技术实现--how-it-works)
- [系统要求 / Requirements](#系统要求--requirements)
- [下载与安装 / Download & Install](#下载与安装--download--install)
- [使用说明 / Usage](#使用说明--usage)
- [设置项 / Settings](#设置项--settings)
- [快捷键 / Hotkeys](#快捷键--hotkeys)
- [关于 AI 使用的声明 / AI Usage Disclosure](#关于-ai-使用的声明--ai-usage-disclosure)
- [开源协议 / License](#开源协议--license)

---

## 这是什么 / What Is This

**中文**

Music Cat 是一个 Windows 桌面挂件：一只纯黑剪影猫坐在一张 DJ 控制器后面，两只前爪搭在两个转盘上。它不播放音乐，而是「听」你电脑里任何播放器正在放的歌——网易云、QQ 音乐、Spotify、浏览器、汽水音乐都行——然后跟着节拍动起来。

它不是录屏、不是悬浮歌词插件，是一个**透明分层窗口**：除了猫和打碟机本身，周围全是你的壁纸，没有底板、没有边框、没有标题栏。

**English**

Music Cat is a Windows desktop widget: a pure-black silhouette cat sitting behind a DJ controller with both front paws resting on the two platters. It does not play music — it *listens* to whatever your system is already playing (NetEase Cloud Music, QQ Music, Spotify, any browser, etc.) and moves to the beat.

It is not a screen recorder and not a floating-lyrics plugin. It is a **layered transparent window**: apart from the cat and the deck, everything is your wallpaper — no panel, no border, no title bar.

---

## 截图 / Screenshots

![桌面挂件 / Desktop widget](docs/widget.png)

![设置窗口 / Settings window](docs/settings.png)

---

## 功能详解 / Feature Details

### 1. 跟着系统音乐动 / Reacts to System Audio

**中文**

- 通过 Windows 的 SMTC（System Media Transport Controls）读取**当前正在播放的曲目、歌手、播放状态和进度**，不需要任何账号、不需要接入各平台 SDK。
- 同时用 WASAPI 回环（loopback）抓系统输出的声音，算出两条包络：一条整体音量、一条低频（鼓点）。所以转盘转速、猫身起伏、垫子闪光都是**真的踩在鼓点上**，不是随机动画。
- 支持播放/暂停/上一首/下一首的**双向控制**：点挂件上的按钮，音乐真的会切歌。

**English**

- Reads the **current track, artist, playback state and position** through Windows SMTC (System Media Transport Controls). No account needed and no per-platform SDK integration.
- At the same time it captures the system output through WASAPI loopback and derives two envelopes: overall loudness and low-frequency (kick drum) energy. Platter speed, body bounce and pad flashes are therefore **genuinely beat-driven**, not random animation.
- Play / pause / previous / next are **bidirectional**: pressing a button on the widget really controls your player.

### 2. 自绘的猫和打碟机 / Hand-drawn Cat and Deck

**中文**

- 整只猫、整台打碟机全部是代码绘制的矢量图形（WPF `DrawingContext`），没有一张位图素材，所以放多大都不糊。
- 黑猫：尖耳、黄绿竖瞳、粉鼻、胡须、尾巴，眨眼是随机间隔的，播放时身体会跟着低频轻轻起伏。
- 打碟机：两块带白色发光环的转盘、中央 2×4 共 8 颗彩色打击垫、两侧旋钮、推子、电平条、黑色玻璃背板。台面**朝向猫**（也就是背对你），和真实 DJ 站在台后的视角一致。
- 猫爪会随机伸出去按某颗垫子；按播放/暂停时，爪子会去点转盘上对应的那颗键。
- 左下角有一行极小的 `TXJ` 防伪字。

**English**

- The cat and the entire deck are vector graphics drawn in code (WPF `DrawingContext`) — not a single bitmap asset, so it stays sharp at any size.
- The cat: pointed ears, yellow-green slit pupils, pink nose, whiskers, tail. It blinks at random intervals and its body bobs with the low end while music plays.
- The deck: two platters with glowing white rings, a central 2×4 grid of 8 colored pads, side knobs, faders, level meters and a black glass backplate. The deck **faces the cat** (i.e. away from you), matching the real position of a DJ standing behind the booth.
- A paw randomly reaches out to hit a pad; on play/pause the paw presses the matching key on the platter.
- A tiny `TXJ` authenticity mark sits in the bottom-left corner.

### 3. 歌词与进度 / Lyrics and Progress

**中文**

- 三行滚动歌词（上一句 / 当前句 / 下一句），当前句高亮。
- 优先读本地 `.lrc` 缓存；找不到时联网补一份，失败就静默跳过，不弹窗、不打断。
- 进度条可以拖动跳转，右侧显示当前时间。
- 底部一排控制键：歌词开关、上一首、播放/暂停、下一首、菜单、音量。

**English**

- Three-line scrolling lyrics (previous / current / next), with the current line highlighted.
- Reads a local `.lrc` cache first; if missing it fetches one online. Failures are silent — no dialogs, no interruption.
- The progress bar is draggable for seeking, with the current time on the right.
- Bottom control row: lyrics toggle, previous, play/pause, next, menu, volume.

### 4. 三种质感 / Three Finishes

**中文**

- **深色磨砂**：接近不透明的深紫玻璃，字最清楚。
- **透明玻璃**：半透明，更像贴在壁纸上的贴纸。
- **果冻**：高光更强、边缘更亮，偏可爱风。
- 三种都是运行时切换，不用重启。

**English**

- **Dark frosted** — near-opaque dark-violet glass, most legible.
- **Clear glass** — semi-transparent, more like a sticker on your wallpaper.
- **Jelly** — stronger highlights and brighter edges, the cute option.
- All three switch at runtime; no restart required.

### 5. 尺寸、透明度、位置 / Size, Opacity, Position

**中文**

- 缩放 0.70×–2.00×，透明度 0.40–1.00，拖到哪就记到哪，下次开机原位出现。
- 可以锁定，锁上之后拖不动、也不会被误缩放。
- 「重置位置」会把形态、缩放、透明度、锁定一次性复位。

**English**

- Scale 0.70×–2.00×, opacity 0.40–1.00. Wherever you drag it is remembered and restored on next launch.
- Can be locked so it neither drags nor scales by accident.
- "Reset position" restores form, scale, opacity and lock in one go.

### 6. 省电模式 / Power Saver

**中文**

- 给低配机器准备的：关掉背景粒子、猫不再眨眼、转盘停转、身体不跳、爪子不按，只保留进度条和歌词在动。
- 实测能显著降低 GPU/CPU 占用，挂一整天也不烫。

**English**

- Made for low-end machines: background particles off, no blinking, platters stop, body freezes, paws stop pressing — only the progress bar and lyrics keep moving.
- Measurably lowers GPU/CPU load, so it can run all day without heating up.

### 7. 多屏镜像 / Multi-Monitor Mirrors

**中文**

- 最多添加 **5 个镜像**，每个镜像可以放到任意一块显示器上，与主挂件**完全同步**（同一首歌、同一个节拍、同一个进度），像照镜子。
- 镜像可以单独删除，位置单独记忆。

**English**

- Add up to **5 mirrors**. Each mirror can live on any monitor and stays **fully in sync** with the main widget (same track, same beat, same position) — like a reflection.
- Mirrors can be removed individually and remember their own positions.

### 8. 独立设置窗口 / Separate Settings Window

**中文**

- 设置是一个**完全独立的窗口**，左导航 + 右卡片，不占用挂件本身的空间。
- 支持最小化 / 最大化，最大化是**真正铺满整块屏幕**（会盖住任务栏）。
- 页面：外观（质感、显示内容）、功能（音乐与节拍、运行模式、快捷键、多屏镜像）、关于（版本、更新日志、检查更新、打开官网、退出）。

**English**

- Settings is a **separate window** with a left nav and right-hand cards; it never takes space from the widget itself.
- Minimize / maximize supported, and maximize **truly fills the whole screen** (covering the taskbar).
- Pages: Appearance (finish, what to show), Features (music & beat, run mode, hotkey, mirrors), About (version, changelog, check for updates, open website, quit).

### 9. 版本更新与日志 / Updates and Changelog

**中文**

- 「检查更新」带进度条，从更新清单读取最新版本号与更新说明。
- 历史版本的更新日志独立成一个小弹窗，从「检查更新」旁边点开。
- 站点地址不写死在代码里：改 `SiteConfig.cs` 的 `Placeholder`，或在 `%APPDATA%\FrameLab\MusicCat\site.json` 写 `{ "base": "https://你的站点根" }`。

**English**

- "Check for updates" shows a progress bar and reads the latest version and notes from a manifest.
- The full history of changelogs opens in its own small popup, right next to "Check for updates".
- The site address is not hard-coded: edit `Placeholder` in `SiteConfig.cs`, or drop `{ "base": "https://your-site-root" }` into `%APPDATA%\FrameLab\MusicCat\site.json`.

### 10. 托盘、自启、单实例 / Tray, Autostart, Single Instance

**中文**

- 托盘图标可显示/隐藏挂件、锁定、开机自启、打开设置、退出。
- 开机自启只写 `HKCU\...\Run`，不需要管理员权限，也不装服务。
- 单实例：重复双击只会把已有挂件叫到前面，不会开出第二只猫。

**English**

- The tray icon can show/hide the widget, lock it, toggle autostart, open settings and quit.
- Autostart writes only to `HKCU\...\Run` — no admin rights, no service installed.
- Single instance: launching again just brings the existing cat forward instead of spawning a second one.

---

## 技术实现 / How It Works

**中文**

| 模块 | 做法 |
|---|---|
| 窗口 | WPF `WindowStyle=None` + `AllowsTransparency=True` 的分层窗口，无底板、无边框 |
| 媒体信息 | `Windows.Media.Control` 的 `GlobalSystemMediaTransportControlsSessionManager` |
| 节拍 | NAudio 的 WASAPI loopback 抓系统输出，分别算整体 RMS 与低频能量，再做平滑 |
| 动画 | 40ms 的 `DispatcherTimer` 驱动 `Advance(dt)`，每次 `InvalidateVisual()` 重绘，全部矢量 |
| 歌词 | 本地 `.lrc` 缓存 + 网络兜底，自己写的时间轴对齐 |
| 截图/托盘 | 无第三方 UI 框架，图标用 `NotifyIcon`，其余全部手写 |

没有使用 Electron、没有 WebView，整个程序是单文件 exe，约 26 MB（自包含运行时则更大）。

**English**

| Part | Approach |
|---|---|
| Window | WPF layered window: `WindowStyle=None` + `AllowsTransparency=True`, no panel, no border |
| Media info | `GlobalSystemMediaTransportControlsSessionManager` from `Windows.Media.Control` |
| Beat | NAudio WASAPI loopback on the system output, separate RMS and low-band energy, then smoothed |
| Animation | A 40 ms `DispatcherTimer` drives `Advance(dt)`; each frame calls `InvalidateVisual()` and redraws vectors |
| Lyrics | Local `.lrc` cache plus network fallback, with a hand-written timeline alignment |
| Tray / icons | No third-party UI framework; `NotifyIcon` for the tray, everything else hand-written |

No Electron, no WebView. The app ships as a single exe of roughly 26 MB (larger if the runtime is bundled).

---

## 系统要求 / Requirements

**中文**

- Windows 10 2004（build 19041）或更高，Windows 11 推荐
- .NET 8 Desktop Runtime（若使用自包含版本则不需要）
- 播放器需要支持 Windows 媒体会话（主流播放器和浏览器都支持）

**English**

- Windows 10 2004 (build 19041) or newer; Windows 11 recommended
- .NET 8 Desktop Runtime (not required for the self-contained build)
- The player must expose a Windows media session (all mainstream players and browsers do)

---

## 下载与安装 / Download & Install

**中文**

1. 下载 `MusicCat-Setup-x.y.z.exe`，双击安装。
2. 或者直接用免安装的 `MusicCat.exe`（单文件）。
3. 首次启动会在托盘出现图标，同时在屏幕右下角出现挂件。

**English**

1. Download `MusicCat-Setup-x.y.z.exe` and run it.
2. Or just use the portable single-file `MusicCat.exe`.
3. On first launch a tray icon appears and the widget shows up near the bottom-right of the screen.

---

## 使用说明 / Usage

**中文**

- 直接拖猫或打碟机就能移动；拖到哪记到哪。
- 单击播放/暂停，双击不放（本版本已彻底移除双击切换形态，避免误触）。
- 右键托盘图标可以开关挂件、锁定、设置。
- 想改大小：设置 → 外观 → 缩放。

**English**

- Drag the cat or the deck to move it; the position is remembered.
- Single click to play/pause. Double-click does nothing by design (form switching was removed to prevent accidental toggles).
- Right-click the tray icon to show/hide, lock, or open settings.
- To resize: Settings → Appearance → Scale.

---

## 设置项 / Settings

**中文**

- **外观**：质感（深色磨砂 / 透明玻璃 / 果冻）、显示滚动歌词、显示播放进度条
- **功能**：在线歌词开关、节拍灵敏度（0.40–2.50）、系统音量、运行模式（性能 / 省电）、置顶快捷键录制、多屏镜像列表（最多 5 个）
- **关于**：版本号、更新日志、检查更新、打开官网、退出

**English**

- **Appearance**: finish (dark frosted / clear glass / jelly), show scrolling lyrics, show progress bar
- **Features**: online lyrics toggle, beat sensitivity (0.40–2.50), system volume, run mode (performance / power saver), hotkey recording, mirror list (up to 5)
- **About**: version, changelog, check for updates, open website, quit

---

## 快捷键 / Hotkeys

**中文**

- 默认 **Alt + Shift + M**：挂件置顶 / 取消置顶
- 可在 设置 → 功能 → 快捷键 里自己录一个

**English**

- Default **Alt + Shift + M**: toggle always-on-top
- Record your own in Settings → Features → Hotkey

---

## 关于 AI 使用的声明 / AI Usage Disclosure

**中文（重要，请先读）**

这个项目**部分使用了 AI 辅助**，如实说明如下：

- **使用了 AI 的部分**
  - 界面视觉方向、配色方案、部分文案的起草与打磨；
  - 部分代码的初稿（歌词时间轴对齐、节拍平滑、部分绘制函数的路径计算），由 AI 生成后我逐行阅读、修改并实际调试；
  - 官网页面（HTML/CSS）的结构与样式初稿；
  - 更新清单、README 等文档的措辞整理。
- **由我自己完成的部分**
  - 整体产品设计、功能取舍与交互逻辑；
  - 分层透明窗口、自绘动画层、媒体会话接入、节拍引擎的架构与联调；
  - 所有代码的最终审查、编译、打包、发布与线上问题定位（包括 1.7.0 那个启动即栈溢出的 bug，是我一点点加日志定位出来的）；
  - 全部实测：在三台机器上跑过不同 DPI、双屏、低配省电模式。

> 一句话：**AI 是我的工具，不是作者。** 每一行留下来的代码我都读懂了，出了问题也是我自己修。

**English (important — please read)**

This project is **partly built with AI assistance**, stated honestly:

- **Where AI was used**
  - Visual direction, color schemes, and drafting/polishing of some copy;
  - First drafts of some code (lyric timeline alignment, beat smoothing, path math in some drawing functions), generated by AI and then read, rewritten and debugged line by line by me;
  - Initial structure and styling of the website (HTML/CSS);
  - Wording cleanup for the update manifest, README and other docs.
- **What I did myself**
  - Overall product design, feature scoping and interaction logic;
  - Architecture and integration of the layered transparent window, the custom-drawn animation layer, the media-session bridge and the beat engine;
  - Final review, compilation, packaging, release and live debugging of all code (including the 1.7.0 crash-on-launch stack overflow, which I tracked down by adding logging step by step);
  - All real-world testing: multiple DPI settings, dual monitors and the low-end power-saver mode on three machines.

> In one line: **AI was my tool, not the author.** I understand every line that stayed in, and I fix the bugs myself.

---

## 开源协议 / License

**中文**

MIT License。你可以自由使用、修改、分发、商用，唯一要求是保留版权声明与许可声明。完整条款见 [LICENSE](LICENSE)。

**English**

MIT License. You may use, modify, distribute and commercialize it freely; the only requirement is to keep the copyright and license notice. See [LICENSE](LICENSE) for the full text.

### 修改与署名（一条请求，不是强制条款）/ Modifying and Crediting (a request, not a term)

**中文**

随便改，改多少都不用问我，也不需要授权 —— MIT 已经把这些权利给你了。

只有一个**请求**（不是法律要求）：如果你改了还发给别人，希望你在说明里带一句

> 基于 TXJ / 极帧社 FrameLab FY 的 Music Cat 修改

实在忘了、懒得写、或者联系不上我，也完全没关系，拿去用就好。如果方便，也可以回来开个 Issue 说一声你改了什么，我会很开心。

**English**

Change whatever you like, as much as you like — no need to ask me, no permission required. MIT already grants you that.

There is exactly one **request** (not a legal requirement): if you modify it and pass it on, I'd love a line like

> based on Music Cat by TXJ / FrameLab FY

If you forget, skip it, or simply can't reach me — that's completely fine, just use it. If you feel like it, opening an Issue to tell me what you changed would make my day.

---

## 致谢 / Credits

**中文**

- NAudio —— 系统音频回环
- Windows App SDK / WinRT —— 媒体会话读取

**English**

- NAudio — system audio loopback
- Windows App SDK / WinRT — media session access
