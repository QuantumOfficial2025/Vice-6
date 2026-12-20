<img src="Vice-6-Discord.png" width="112" alt="Vice 6 sunset logo">

# Vice 6

[**Join the Vice 6 Discord**](https://discord.gg/UhNYuaXheb) · [Download the latest installer](https://github.com/QuantumOfficial2025/Vice-6/releases/latest) · [Report an issue](https://github.com/QuantumOfficial2025/Vice-6/issues/new)

**Vice 6** is an unofficial GTA 6 PC Port by DriizzyyB. Its Windows x64 launcher runs your own Xbox Series X|S copy through a compatibility layer. Choose Quantum or VODKA from the Play screen, adjust image quality and check frame times during a session.

**Quantum** is the bundled Direct3D 12 runtime, based on [VODKA by skuza](https://github.com/skuza-oss/vodka). It adjusts background pipeline compilation when frame times rise. You can also prepare known pipelines before launch. Quantum currently relies on graphics libraries from a configured VODKA installation.

**Bring your own game files.** The installer contains the launcher, Quantum, its source and runtime dependencies. It does not include the game, keys, saves or a prebuilt player cache. Vice 6 is an independent community project unaffiliated with Rockstar Games, Take-Two or Microsoft.

![Vice 6 launcher](launcher.png)

## Requirements

- Windows 10 or 11 x64, .NET Framework 4.8 and a Direct3D 12 graphics card with current drivers.
- For Quantum, an x86-64-v3 CPU and a working VODKA setup. The portable runtime alone may lack required libraries.
- Your own game directory. Back up saves before testing experimental runtimes.

## Installation

1. Download Vice-6-Setup-4.1.0.exe from Releases. This build is unsigned. Compare its SHA-256 with SHA256SUMS.txt using Get-FileHash in PowerShell.
2. Choose an empty application folder and a separate cache folder. Defaults are %LOCALAPPDATA%\Programs\Vice 6 and %LOCALAPPDATA%\Vice 6\Cache. An SSD is recommended. Setup adds a Start menu shortcut and can add a desktop shortcut.
3. Open Files and select the folder containing game_scarlett_master.exe. Point the VODKA entry at your configured installation. Select Quantum on Play, review any missing components and choose a profile.
4. Use Updates for supported layer downloads, including Quantum. The Quantum ZIP on each release is for the updater. Players only need the installer. To update Vice 6 and the bundled Quantum build, close both applications and run the latest setup from Releases.

![Vice 6 setup](setup.png)

## Community edition 4.1.0

Open **Files** to see which files are missing. Pick your game folder or the parent containing its game subfolder. An invalid folder leaves your previous selection in place. When Quantum lacks DLSS, setup offers **Use Speed (FSR)** if the FSR loader is available.

Open **Updates** to check both the launcher and layers. New launcher versions open the GitHub download page. Close Vice 6 before running the installer. The launcher never installs a new version of itself while you play.

- Join the [Vice 6 Discord](https://discord.gg/UhNYuaXheb) for setup help, graphics settings and build feedback. Use **Join Discord** in Setup or the launcher header. On the Community page, **Copy invite** copies the link for sharing.

- Play shows readiness, the active profile and detected runtime versions.
- Updates, rollback and launch checks now cover only Quantum and VODKA. Older selections fall back to VODKA. Vice 6 leaves other installation folders intact.
- **Quantum 0.3** reuses memory for tracking modified pages during command submission. It skips redundant scans and sorting for ordered ranges. It also responds to bursts of late frames by reducing speculative compilation while keeping requested jobs eligible.
- **Precompile before launch** uses up to four preparation workers. It warms known pipelines and starts the game after a successful preparation report. New scenes can still need additional compilation.
- Shader files are separated by runtime under your cache folder. Changing locations starts a fresh cache and leaves existing files untouched. Recovery uses an isolated cache.
- Community lets you review and copy a support report. Remove personal details before posting. Include the runtime version, graphics card, location in the game and steps to reproduce. Never attach game files or saves.

Run the same installer to repair the installation or change the cache folder. To move the application, uninstall Vice 6 in Windows Settings first. Setup leaves player data, preferences, downloaded layers and caches in place.

## Record a Quantum performance report

Launch **Quantum** through Vice 6. **Record performance** is enabled by default in the Quantum tab. You can turn it off before a run. After playing, exit the game normally and select **Open reports** on Play, Quantum or Diagnostics. Each session creates a separate dated CSV in %APPDATA%\Vice 6\Quantum Reports. The newest file is the one to share. If possible, mention roughly when you drove or saw a slowdown.

The report starts after shader preparation. Rows use elapsed seconds. Every two seconds the launcher samples system and game CPU, busiest game thread, memory, process I/O, system-wide disk latency and available NVIDIA GPU counters. GPU counters cover the first NVIDIA device and include other applications. Unsupported counters stay blank. Each interval includes a hitch count and the worst reported hitch. Scene, host and memory events arrive independently, so filter by the event column. Timings overlap and cannot simply be added together.

The recorder saves numeric measurements, selected profile, build versions and basic launch settings. It omits raw log text, local paths, usernames, device IDs, screenshots and saves. Nothing is uploaded automatically. Reports stay on your computer until you remove them. Review the CSV before sharing. If the game crashes, the file should retain samples through the last successful flush.

## Comparing Quantum runs

Start with **Balanced** on an RTX card. **Clarity** increases output resolution. **Sprint** uses DLSS Ultra Performance at 1664×936 and can soften fine detail. **Speed** uses FSR at 1280×720. Quantum disables frame generation for these profiles. A 60 FPS cap gives the scheduler a 16.7 ms budget per frame. Selecting 30 FPS gives it 33.3 ms.

Use the same save, route and weather after warmup. The Quantum page records 120 consecutive frames with at least 1,000 draws per frame outside startup. This filter can still include loading. It shows the 95th and 99th percentile intervals, frames over 33.3 ms and stalls of 100 ms or longer. The last ten samples form a 1,200-frame comparison for each profile, cap and scheduling setting.

CPU preparation, GPU waits, pipeline waits, frame waits and presentation are average counters. They can overlap. Pressure counts sampled frames where the runtime requested lower streaming detail. Inspect these alongside the video memory budget in Diagnostics. Comparing generated output against rendered FPS can be misleading. No gameplay speedup or fixed frame rate is guaranteed.

## Release announcements

The [Discord server](https://discord.gg/UhNYuaXheb) receives a release summary and download buttons after verified stable releases. Drafts, prereleases and local builds stay quiet. The launcher has no webhook credential.

Maintainers update RELEASE.md before each release. The Discord release announcement workflow checks the installer and Quantum archive against the GitHub digests and SHA256SUMS.txt. It then checks the configured destination before posting. Keep DISCORD_RELEASE_WEBHOOK in repository Actions secrets. If delivery fails, check the channel before rerunning the job to avoid duplicates. Use Python 3.11 or later for test_announce.py, which runs offline.

## Building on Windows

Use PowerShell 7.4 or later from a Visual Studio x64 developer environment with the Windows SDK and DXC. Install the Rust toolchain specified in Quantum-source.zip. See NOTICE.txt and the upstream README inside the archive for native dependencies.

- Run ./test.ps1 for launcher tests.
- Run ./runtime.ps1 to extract and compile Quantum and collect its redistributable dependencies. Native builds use a new Vice6Build folder on the system drive. Set VICE6_BUILD_ROOT to a writable folder outside user profiles to select another drive.
- Run ./package.ps1 to test, build and check the installer with WiX 3.14.1. The script downloads WiX on first use and checks its archive hash.

Quantum is derived from VODKA. See NOTICE.txt, Quantum-source.zip and the bundled GPL license for attribution and corresponding source. Microsoft DirectX components retain their own license in Quantum/D3D12. Third-party projects retain their respective licenses.

---

Vice 6 is an unofficial GTA 6 PC Port developed by DriizzyyB with the help of Astra 6.3 AI Model.

