![Meitou Raid Warning](images/banner.jpg)

# Meitou Raid Warning

Shows who's coming to your base, how many there are and when they get there.

| | |
|---|---|
| **Website** | [mods.sivert.io/raid-warning](https://mods.sivert.io/raid-warning) |
| **Tested on** | Meitou 0.53.0 |
| **License** | [PolyForm Noncommercial 1.0.0](LICENSE.md) |

An unofficial community mod for [Meitou](https://github.com/VlcekM/MeitouClient), the open-source Kenshi client. The Meitou team didn't make it and doesn't endorse it.

## Install

1. [Subscribe on the Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3863589442).
2. Enable **RaidWarning** in the Meitou launcher's mod list.
3. Click **Main menu** in the launcher and load your save from there. Don't use **Continue** the first time. It loads the mods your save was made with, so this one won't be on.

![Main menu in the Meitou launcher, next to Continue](images/launcher.jpg)

Steam keeps it up to date.

<details>
<summary><b>Install without Steam</b></summary>

1. Download **RaidWarning.zip** from the [latest release](https://github.com/sivert-io/meitou-raid-warning/releases/latest).
2. Unzip it into Kenshi's `mods` folder, so you get `Kenshi\mods\RaidWarning\RaidWarning.dll`. With Steam that's usually `C:\Program Files (x86)\Steam\steamapps\common\Kenshi\mods`.
3. Enable it and start with **Main menu**, as above.

To update, close the game and unzip the new release over the old folder. The game locks the mod while it runs.

</details>

<details>
<summary><b>Build from source</b></summary>

Needs the .NET 11 SDK. Run `.\build.ps1`. It builds the mod and copies it to Kenshi's `mods\RaidWarning`. Set `KENSHI_PATH` or pass `-KenshiPath` if Kenshi isn't in Steam's default folder.

</details>

## How to use it

**1. Look in the top right corner.** There's nothing to open. The list shows up when somebody is heading for your base. The time is in-game time. Hold the mouse over it to see how long that is in real minutes.

![30 people from the south, here in 2 hours](images/rw_1_list.jpg)

**2. See them before they leave.** Raids are in the list before they set off. You don't see how many they are until they're on the road.

![A raid that hasn't left yet](images/rw_2_plan.jpg)

**3. Get a second warning.** When a raid is 2 in-game hours away the horn sounds again, the time turns red and you get a message. If you have my Alarm Bell mod too, the message reminds you to ring it.

![The message you get when a raid is close](images/rw_3_message.jpg)

**4. Go and have a look.** Click **Show** and the camera goes to them. Click **Hide** to take one off the list. It comes back when it sets off, and when it's close.

![Ten minutes away, with the Show button](images/rw_4_show.jpg)

**5. Put it where you like.** Is the list in the way of a minimap or something else? Go to **Settings, Interface, Edit HUD layout** and drag it anywhere. You can make it bigger or smaller there too. This needs Meitou 0.51.0 or newer.

Under **Settings, Mods** you can change how early raids show up and when you get the second warning, or turn off the horn. You can also have the game go back to normal speed when a raid is close.

## Good to know

- The time is a good guess. Near your base raiders walk around walls and cliffs, so it can shift a little.
- It needs the Meitou interface, not the classic one.
- It saves nothing, so you can remove it whenever you like.

## Something not working?

- Check that the mod is on in the launcher, and that you started with **Main menu**, not **Continue**.
- No list? Then nobody is on their way right now. It shows up by itself.
- No **Show** button? They're still too far from your people for the camera to go there.
- Still stuck? [Open an issue](https://github.com/sivert-io/meitou-raid-warning/issues) with your Meitou version and what you see. A screenshot helps a lot.

<details>
<summary><b>Releasing (for maintainers)</b></summary>

- **GitHub:** push a tag like `v0.2.0`. GitHub Actions builds the mod and attaches the zip to a release.
- **Steam Workshop:** run `.\publish.ps1 -Note "What changed"` on Windows. It uploads through the Steam that's running, so there's nothing to sign in to. You need Kenshi installed. The first run creates a private item and saves its id in `workshop/id.txt` (commit it). Add `-Public` to make it public. An optional `workshop/preview.png` (under 1 MB) becomes the Workshop picture.

</details>

## License

[PolyForm Noncommercial 1.0.0](LICENSE.md). Free to use, share and change for anything noncommercial. Commercial use isn't allowed.

## My other mods

Each mod works on its own. [Get them all in one collection.](https://steamcommunity.com/sharedfiles/filedetails/?id=3861093187) Or see them all at [mods.sivert.io](https://mods.sivert.io).

[![Meitou Work Manager](https://raw.githubusercontent.com/sivert-io/meitou-work-manager/main/images/banner.jpg)](https://github.com/sivert-io/meitou-work-manager)

**[Meitou Work Manager](https://github.com/sivert-io/meitou-work-manager)**: Puts everyone in your base on the job they're best at.

[![Meitou Alt Overview](https://raw.githubusercontent.com/sivert-io/meitou-alt-overview/main/images/banner.jpg)](https://github.com/sivert-io/meitou-alt-overview)

**[Meitou Alt Overview](https://github.com/sivert-io/meitou-alt-overview)**: Hold Alt to see what every farm and machine is doing.

[![Meitou Recruit](https://raw.githubusercontent.com/sivert-io/meitou-recruit/main/images/banner.jpg)](https://github.com/sivert-io/meitou-recruit)

**[Meitou Recruit](https://github.com/sivert-io/meitou-recruit)**: Pay people to join, or turn your prisoners into recruits.

[![Meitou Item Finder](https://raw.githubusercontent.com/sivert-io/meitou-item-finder/main/images/banner.jpg)](https://github.com/sivert-io/meitou-item-finder)

**[Meitou Item Finder](https://github.com/sivert-io/meitou-item-finder)**: Type a name, and every chest, machine and person that has it lights up.

[![Meitou Alarm Bell](https://raw.githubusercontent.com/sivert-io/meitou-alarm-bell/main/images/banner.jpg)](https://github.com/sivert-io/meitou-alarm-bell)

**[Meitou Alarm Bell](https://github.com/sivert-io/meitou-alarm-bell)**: Ring a bell when raiders come. Fighters take their posts, everyone else hides.

[![Meitou Auto Equip](https://raw.githubusercontent.com/sivert-io/meitou-auto-equip/main/images/banner.jpg)](https://github.com/sivert-io/meitou-auto-equip)

**[Meitou Auto Equip](https://github.com/sivert-io/meitou-auto-equip)**: One click, and everyone puts on the best gear you own.

[![Meitou Shop](https://raw.githubusercontent.com/sivert-io/meitou-shop/main/images/banner.jpg)](https://github.com/sivert-io/meitou-shop)

**[Meitou Shop](https://github.com/sivert-io/meitou-shop)**: People from the towns near you come to your base and buy your stuff.

[![Meitou Rescuer](https://raw.githubusercontent.com/sivert-io/meitou-rescuer/main/images/banner.jpg)](https://github.com/sivert-io/meitou-rescuer)

**[Meitou Rescuer](https://github.com/sivert-io/meitou-rescuer)**: Your wounded get carried to a bed.

[![Meitou Stock Warning](https://raw.githubusercontent.com/sivert-io/meitou-stock-warning/main/images/banner.jpg)](https://github.com/sivert-io/meitou-stock-warning)

**[Meitou Stock Warning](https://github.com/sivert-io/meitou-stock-warning)**: Tells you before the food runs out.

[![Meitou Unload](https://raw.githubusercontent.com/sivert-io/meitou-unload/main/images/banner.jpg)](https://github.com/sivert-io/meitou-unload)

**[Meitou Unload](https://github.com/sivert-io/meitou-unload)**: Everyone empties their bags into the right chests.

[![Meitou Sell Junk](https://raw.githubusercontent.com/sivert-io/meitou-sell-junk/main/images/banner.jpg)](https://github.com/sivert-io/meitou-sell-junk)

**[Meitou Sell Junk](https://github.com/sivert-io/meitou-sell-junk)**: Sell all your rusted swords with one click.
