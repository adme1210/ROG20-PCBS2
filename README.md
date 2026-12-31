# ROG Edition 20 for PC Building Simulator 2

Unofficial fan mod for PCBS2 1.17.0 on Windows x64. This snapshot covers RC15.16 R3, including the Helios Edition 20 case and both Anniversary and Eye designs for 120 mm and 140 mm fans.

## Build and review

See [BUILD.txt](BUILD.txt) for the plugin and Windows launcher commands. Supply your own initialized BepInEx IL2CPP be.794 directory via the Loader build property. The project uses a portable loader path in this snapshot. The three binary resources embed fan artwork, icons and case decoration.

- [Manual installer](installers/Manual/setup.py) applies the game data patches and manages backup and restoration.
- [GUI launcher](Launcher.cs) starts the bundled Python interpreter. [Setup UI](installers/Setup/start.py) checks the loader and can download the pinned BepInEx release if missing.
- [Setup installer](installers/Setup/setup.py) checks hashes against files.json. The manifests and installation guides correspond to the distributed archives.
- [Package checksums](SHA256.txt) identify the two release ZIPs.

This source snapshot omits the game, patch payloads and third-party runtimes. For installation, use a complete release archive. Never run the installer from this incomplete source tree.
