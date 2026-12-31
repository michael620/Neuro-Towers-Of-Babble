# Neuro Towers of Babble

This is a [BepInEx 5](https://github.com/BepInEx/BepInEx) plugin for integrating [Towers of Babble](https://store.steampowered.com/app/4984400/Towers_of_Babble/) with [Neuro SDK](https://github.com/VedalAI/neuro-sdk).

## Overview

Neuro can see in-game context and take actions similar to what a human player has access to (i.e. no access to extra dictionaries or in-game stats).

### Features

- Menu navigation
- Typing, submitting, and placing words (including attaching mods, and holding in inventory)
- Rerolling and buying upgrades

## Building

1. Install .NET SDK 9 or later.
2. From the repo root, build:

   ```
   dotnet build -c Release "-p:GameManagedDir=C:\path\to\TowersOfBabble_Data\Managed"
   ```

The output is in `src/NeuroTowersOfBabble/bin/Release/net472/`.

## Installing

1. Install **BepInEx** (tested with 5.4.23.6) and unzip it into the game folder (`winhttp.dll` should be in the same directory as `TowersOfBabble.exe`). Launch the game once so BepInEx creates its folders.
2. Copy `NeuroTowersOfBabble.dll` and `NeuroTowersOfBabble.Core.dll` from [Building](#building) into `BepInEx/plugins/NeuroTowersOfBabble/`.
3. Set the WebSocket URL:

   ```
   set NEURO_SDK_WS_URL=ws://localhost:8000
   ```
4. Launch the game.

## Configuration

See `BepInEx/config/neuro.towersofbabble.cfg` (created from [Installing](#installing) step 1) for configurable options.

## Logs

Logs written to `BepInEx/LogOutput.log`.

## Contributing

The mod references game classes decompiled with [ILSpy's command-line tool](https://github.com/icsharpcode/ILSpy):

```
ilspycmd -p -o decompiled/main "<game folder>/TowersOfBabble_Data/Managed/Assembly-CSharp.dll"
```

Member names may change and need a new decompile after a game update.

## License

[MIT](LICENSE)
