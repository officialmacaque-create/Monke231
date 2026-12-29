# Monke 231

231 Gorilla Tag mods in one hand menu, for the PC (Steam) version.

| Folder | Mods | What's in it |
| --- | --- | --- |
| [Legal Mods](Legal%20Mods/README.md) | 116 | HUD, trails, colors, weather, sound and performance. No gameplay advantage. |
| [Illegal Mods](Illegal%20Mods/README.md) | 115 | Speed, fly, platforms, long arms, noclip, ESP and more. |

> [!CAUTION]
> ## WE ARE NOT RESPONSIBLE FOR BANS
> If you use these mods and get banned, that's on you. Illegal mods only turn on offline or in **MODDED** lobbies, and they switch themselves off when you join a normal one.

"Legal" means the mod gives you no advantage over other players. It doesn't mean the game's developers approved it, so no mod here is guaranteed to be ban-proof.

## Install the easy way

1. Download [Funni Mod Installer](Download/Funni%20Mod%20Installer.exe) and close Gorilla Tag.
2. Open it and click **Install**.

It installs Monke 231, the newest [Utilla](https://github.com/sirkingbinx/Utilla) and [BepInEx](https://github.com/BepInEx/BepInEx) if you don't have it. Open it again any time to update or remove the mods.

Windows may warn you because the app isn't signed. The full source is in [FunniModInstaller](FunniModInstaller) if you'd rather check it or build it yourself.

## Install by hand

1. Install [BepInEx 5](https://github.com/BepInEx/BepInEx/releases) (x64) into your Gorilla Tag folder and run the game once.
2. Download [Monke231.dll](Download/Monke231.dll).
3. Put it in `Gorilla Tag/BepInEx/plugins`.
4. Start the game.

## Use the menu

- Hold **Y** on your left controller to open it.
- Poke the buttons with your right hand.
- The bottom of the menu tells you what each mod does.
- **Turn everything off** is on the home page.

If another menu already uses Y, set `OpenWithX = true` in `BepInEx/config/com.monke231.menu.cfg`.

## Build it yourself

You need the [.NET 8 SDK](https://dotnet.microsoft.com/download) and Gorilla Tag with BepInEx installed.

```powershell
dotnet build -c Release
```

If your game is somewhere else, add `-p:GamePath="D:\path\to\Gorilla Tag"`. The mod ends up in `bin/Release`.

To build the installer, run the same command inside `FunniModInstaller`.

## Add a mod

Add an entry to any file in `Legal Mods` or `Illegal Mods`:

```csharp
c.Add("Jetpack", "Hold A to blast upwards")
    .Fixed(() => { if (Keys.A) Me.Push(Vector3.up * 24f); });
```

It shows up in the menu by itself.

---

Not affiliated with or endorsed by Another Axiom.
