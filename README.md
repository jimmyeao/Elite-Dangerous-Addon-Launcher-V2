# Elite Dangerous Addon Launcher V2

[![CodeQL](https://github.com/jimmyeao/Elite-Dangerous-Addon-Launcher-V2/actions/workflows/codeql.yml/badge.svg)](https://github.com/jimmyeao/Elite-Dangerous-Addon-Launcher-V2/actions/workflows/codeql.yml)
[![GitHub tag](https://img.shields.io/github/tag/jimmyeao/Elite-Dangerous-Addon-Launcher-V2?include_prereleases=&sort=semver&color=blue)](https://github.com/jimmyeao/Elite-Dangerous-Addon-Launcher-V2/releases/)
[![License](https://img.shields.io/badge/License-MIT-blue)](LICENSE.txt)
[![Issues](https://img.shields.io/github/issues/jimmyeao/Elite-Dangerous-Addon-Launcher-V2)](https://github.com/jimmyeao/Elite-Dangerous-Addon-Launcher-V2/issues)

Start Elite Dangerous together with the apps and websites you use alongside it, in the order you choose. When you finish playing, the launcher can close those apps for you.

![The launcher showing a VR profile with its apps in launch order](docs/images/main.png)

## Install

1. Download `setup.exe` from the [latest release](https://github.com/jimmyeao/Elite-Dangerous-Addon-Launcher-V2/releases/latest) and run it. It installs .NET 10 if you need it.
2. Open **Elite Dangerous Add On Launcher** from the Start menu.

The launcher checks for updates when it starts. If an update leaves you with a message asking for .NET, install the [.NET 10 Desktop Runtime (x64)](https://dotnet.microsoft.com/download/dotnet/10.0) and open the launcher again.

## Get started

### 1. Create a profile

A profile is a list of apps that start together. Make one for each way you play, such as VR, non-VR or mining. Click **New profile** and give it a name.

The profile with the star opens when the launcher starts. To change it, open the **...** menu beside **Add app** and choose **Use as default**.

### 2. Add Elite Dangerous

A new profile offers to add the game for you. Choose where you got it, then pick any options you want.

<img src="docs/images/elite.png" alt="Choosing how Elite Dangerous is started" width="420">

Support for Epic Games and Legendary is in beta. If you use either, [feedback is welcome](https://github.com/jimmyeao/Elite-Dangerous-Addon-Launcher-V2/issues).

### 3. Add your other apps

Click **Add app**, then choose a program or a website. If an app needs time to load, set how long to wait before the next one starts. Programs that need arguments, such as a T.A.R.G.E.T script, have a box for them.

<img src="docs/images/add-app.png" alt="Adding a program" width="420">

### 4. Launch

Click **Launch**. The apps start from top to bottom. If one doesn't start, the window stays open and shows why.

## Tips

- **Change the order:** drag an app, or select it and press Alt+Up or Alt+Down.
- **Skip an app for now:** turn off its switch. It stays in the profile.
- **Use an app in another profile:** open its **...** menu and choose **Copy to profile**.
- **Start one app by itself:** open its **...** menu and choose **Launch only this**.

## Settings

![The Settings page](docs/images/settings.png)

**Close the apps that were launched** waits until both the game and the Frontier launcher have closed. It only closes apps that this launcher started. Some apps that run only in the system tray may stay open.

You can also export your profiles as a backup, and switch to a light theme:

![The launcher in the light theme](docs/images/main-light.png)

## Start from a shortcut

Add these to a shortcut to open a profile and launch it straight away:

```
/profile="VR" /autolaunch
```

If there is no profile with that name, the launcher shows a message, opens your default profile and doesn't launch anything.

## Arguments for the Frontier launcher

The options for Elite Dangerous add these for you. You only need them if you set up `edlaunch.exe` yourself.

| Argument | What it does |
| --- | --- |
| `/autorun` | Starts the game without waiting at the Frontier launcher |
| `/autoquit` | Closes the Frontier launcher when the game closes |
| `/vr` | Starts the game in VR |

## Problems

Please [open an issue](https://github.com/jimmyeao/Elite-Dangerous-Addon-Launcher-V2/issues) and attach the log. You can find it with **Open log** in Settings. Check it for personal details first, such as your Windows user name in folder paths.

Profiles and settings are kept in `%LocalAppData%\Elite Dangerous Addon Launcher V2`.

## License

[MIT](LICENSE.txt)
