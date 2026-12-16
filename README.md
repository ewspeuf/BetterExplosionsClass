# Better Explosions Class

A standalone server-side mod for Core Keeper that fixes the Explosions class so player explosions scale like other combat classes while keeping vanilla clients compatible.

## What It Changes

- Player explosions from explosive weapons, thrown grenades, and placed bombs can now deal critical hits.
- Universal damage buffs from food, potions, and gear (such as Tornis Kingfish) apply additively alongside Explosions damage, matching Melee, Ranged, and Magic.
- State-effect and conditional damage bonuses apply (damage against bosses, poisoned, burning, stunned, and remaining health targets).
- Explosions stay strictly Explosions-only and do not inherit Melee, Ranged, or Magic damage or unrelated on-hit procs.
- Mortar direct projectile hits stay vanilla Ranged damage.
- Enemy, trap, environmental, napalm, and non-explosive proc explosions stay vanilla.
- Self-damage can be turned on or off, and teammate damage respects the world Friendly Fire (PvP) setting.
- Vanilla clients can join modded hosts and dedicated servers without installing the mod.

## Installation

### Steam Workshop
Subscribe on Steam Workshop (https://steamcommunity.com/sharedfiles/filedetails/?id=3857257957) and enable it in the in-game Mods menu.

### Single-Player / Host (Manual)
1. Download or copy the BetterExplosionsClass folder (ModManifest.json and Scripts).
2. Place it into: <Core Keeper>\CoreKeeper_Data\StreamingAssets\Mods\BetterExplosionsClass\

### Dedicated Server
1. Place the BetterExplosionsClass folder into: <Core Keeper Server>\CoreKeeperServer_Data\StreamingAssets\Mods\BetterExplosionsClass\

## Configuration

- In-Game (Single-Player / Host): Settings -> Gameplay Settings -> Explosions
- Config File: BetterExplosionsClass/Options.json (inside Core Keeper's mod config directory, default SelfDamage is true)

## License

[MIT](LICENSE)
