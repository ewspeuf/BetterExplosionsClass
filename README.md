# Better Explosives Class

A standalone server-side mod for Core Keeper that fixes the Explosives class so player explosions scale like other combat classes while keeping vanilla clients compatible.

## What It Changes

- Player explosions from explosive weapons, thrown grenades, and placed bombs can now deal critical hits.
- Universal damage buffs from food, potions, and gear (such as Tornis Kingfish) apply additively alongside Explosives damage, matching Melee, Ranged, and Magic.
- State-effect and conditional damage bonuses apply (damage against bosses, poisoned, burning, stunned, and remaining health targets).
- Explosions stay strictly Explosives-only and do not inherit Melee, Ranged, or Magic damage or unrelated on-hit procs.
- Mortar direct projectile hits stay vanilla Ranged damage.
- Enemy, trap, environmental, napalm, and non-explosive proc explosions stay vanilla.
- Self-damage can be turned on or off, and teammate damage respects the world Friendly Fire (PvP) setting.
- Vanilla clients can join modded hosts and dedicated servers without installing the mod.

## Installation

### Single-Player / Host
1. Download or copy the BetterExplosivesClass folder (ModManifest.json and Scripts).
2. Place it into: <Core Keeper>\CoreKeeper_Data\StreamingAssets\Mods\BetterExplosivesClass\

### Dedicated Server
1. Place the BetterExplosivesClass folder into: <Core Keeper Server>\CoreKeeperServer_Data\StreamingAssets\Mods\BetterExplosivesClass\

## Configuration

- In-Game (Single-Player / Host): Settings -> Gameplay Settings -> Explosives
- Config File: BetterExplosivesClass/Options.json (inside Core Keeper's mod config directory, default SelfDamage is true)

## License

[MIT](LICENSE)
