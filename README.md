# RePrint Fixed (刷新打印舱 fixed)

An Oxygen Not Included mod for the Printing Pod. It is a fixed fork of
[RePrint](https://steamcommunity.com/sharedfiles/filedetails/?id=3615308766) (Steam Workshop 3615308766).

## Features

- **Reshuffle any slot.** Every Duplicant and Care Package card has its own reshuffle button.
- **Reshuffle All** button next to Print / Reject.
- **Standard or Bionic per Duplicant slot** (Bionic Booster Pack). The picker now works; it did nothing in the original mod.
- **Choose what each of the 4 slots offers.** Click *Switch to Item* / *Switch to Duplicant* above a card. The
  layout is remembered in `mods/config/RePrintFixed.slots.txt` (`D` = Duplicant, `I` = Item, default `DIDI`).
  When Care Packages are disabled in the world settings, all 4 slots are Duplicants and the switch buttons are hidden.
- **Pick a specific care package.** Each Care Package card has a dropdown listing every package currently available
  (same availability rules as the random roll). Pick one to put exactly that package on the card, or pick *Random*.
- **Bionic interests get the matching booster.** In vanilla, Research, Hauling, Tidying and Piloting have no starting
  booster, so a Bionic with one of these interests got a random booster instead. This fix also applies on the
  new-game screen.
- Reject skips the confirmation dialog (same as the original).
- Translations: English, 简体中文, 한국어, Русский, Українська.

## What was wrong with the original

The original replaced the game's container setup and overwrote the cards' button handlers. This broke the vanilla
`model dropdown → Reshuffle` flow on the Printing Pod. Its per-card reshuffle also called `RemoveLast()`, which
deselects whichever card was picked last, not the card you clicked. This fork keeps the vanilla card wiring and
only adds to it:

- `CharacterSelectionController.InitializeContainers` is replaced for the Printing Pod only. It builds the 4 slots
  from the saved layout, as active, normally wired cards.
- The Duplicant cards' dropdown popups are parented to the Printing Pod screen so that they render on top.
- `DropDown.Update` no longer closes the list on a click that lands inside it.

## Building

Requires the .NET SDK (any version that can target `netstandard2.1`) and a local copy of the game.

```sh
dotnet build src/RePrintFixed.csproj -c Release
```

The game path defaults to `C:\Program Files (x86)\Steam\steamapps\common\OxygenNotIncluded`. To change it, create a
`Directory.Build.props.user` next to `Directory.Build.props`:

```xml
<Project><PropertyGroup><GameDir>D:\Program Files (x86)\Steam\steamapps\common\OxygenNotIncluded</GameDir></PropertyGroup></Project>
```

The build output goes to:

- `dist/RePrintFixed/`: the folder you upload to the Workshop;
- `Documents/Klei/OxygenNotIncluded/mods/Dev/RePrintFixed/`: copied there for local testing. Add `-p:DeployToGame=false` to skip this copy.

See [docs/steam-workshop.md](docs/steam-workshop.md) for how to publish.

## Credits

The original RePrint mod is by its Workshop author. This fork rewrites the Printing Pod patches.

## License

MIT
