# Better Explosives Class

A standalone, server-side **Core Keeper** mod that makes the Explosives class scale cleanly alongside Melee, Ranged, and Magic while respecting vanilla mechanics and allowing unmodded (vanilla) clients to join freely.

## What It Fixes

In vanilla Core Keeper, explosions run with the explosion entity—not the player—as the attacker, so player explosions miss out on universal buffs, conditional damage amplification, and critical hits.

**BetterExplosivesClass** injects an explicit allowlist of Explosives-valid stats onto ready player-owned explosions (`cameFromExplosive == true` — explosive weapons, thrown grenades, player-placed bombs, and explosive perks) right before vanilla `ExplosionDamageSystem` executes:

- **Universal damage buffs (`AllDamage`):** Food and potions (e.g., Tornis Kingfish) scale **additively** with `ExplosivesDamage` (`1 + Explosives% + All%`), matching Melee, Ranged, and Magic.
- **Critical hits:** Explosions can now crit using your `CritChance`, `CriticalDamagePercentage`, and `CritDamageAgainstBurning`.
- **State-effect & conditional damage bonuses:** `DamagePercentageAgainstBosses`, `DamageAgainstPoisoned` (e.g., Potent Poison), `DamageAgainstBurning` (e.g., Smithing Glove), `DamageAgainstStunned`, `DamageBasedOnTargetRemainingHealth`, and `ChanceToDealTripleDamage` (without double-rolling).
- **Zero class leakage:** Explosions stay strictly Explosives-only (never receiving Melee/Range/Magic damage, Thunder Beam on Crit, or generic on-hit procs). Direct ranged hits from mortars stay untouched vanilla Ranger damage.
- **Configurable Self-Damage & Friendly Fire:** Toggle `Self-Damage` (`On`/`Off`, default `On`). When world Friendly Fire (PvP) is disabled, your explosions deal zero damage to teammates; when Friendly Fire is enabled, teammates follow Core Keeper's PvP rules.
- **Vanilla stays vanilla:** Enemy, trap, and environmental explosions, non-Explosives condition procs (`OilCombust`, `AmassThenReciprocate`, `SpawnConditionDeathExplosion`), and player-spawned napalm puddles stay 100% vanilla.

## Installation

### Single-Player / Peer-to-Peer Host
1. Copy the `BetterExplosivesClass` folder (containing `ModManifest.json` and `Scripts/`) into:
   `<Core Keeper>\CoreKeeper_Data\StreamingAssets\Mods\BetterExplosivesClass\`
2. Vanilla clients can join your hosted world without installing this mod (`requiredOn: 0`).

### Dedicated Server
1. Copy `BetterExplosivesClass` (`ModManifest.json` and `Scripts/`) into:
   `<Core Keeper Server>\CoreKeeperServer_Data\StreamingAssets\Mods\BetterExplosivesClass\`
2. Vanilla clients can connect freely with no client mod required.

## Configuration

- **In-Game (Single-Player / Host):** Open **Settings → Gameplay Settings → Explosives** to toggle **Self-Damage** or **Reset to Defaults**.
- **Config File (Host & Dedicated Server):** `BetterExplosivesClass/Options.json` in Core Keeper's mod config directory:
  ```json
  {
    "SelfDamage": true
  }
  ```

## In-Game Verification Matrix

| Scenario | Expected Behavior |
|---|---|
| Explosive weapons (`HandMortar`, `Burnzooka`, `ScarabMortar`, etc.), grenades, placed bombs | Scale additively with `ExplosivesDamage` + `AllDamage` (e.g., Tornis Kingfish); benefit from Potent Poison, Smithing Glove, boss damage, and crits; grant Explosives skill XP and Multiboom |
| Mortar direct ranged hit | Remains untouched vanilla Ranger damage (does not receive `ExplosivesDamage`) |
| Melee/Range/Magic gear & Thunder Beam on Crit | Zero leakage into explosion hits |
| `Settings → Gameplay Settings → Explosives` | Toggles `Self-Damage` live and persists to `Options.json`; `Reset to Defaults` restores `SelfDamage: true` |
| `Self-Damage: Off`, Friendly Fire Off | Zero damage to self and teammates; full damage to enemies |
| `Self-Damage: Off`, Friendly Fire On | Zero damage to self; damages opposing PvP players |
| `Self-Damage: On`, Friendly Fire Off | Damages self; zero damage to teammates |
| `Self-Damage: On`, Friendly Fire On | Damages self and opposing PvP players |
| Enemy / trap / environmental explosions, napalm, condition procs (`OilCombust`, etc.) | 100% vanilla behavior |
| Vanilla client joining modded host / dedicated server | Connects without error; server applies authoritative buffed/critting explosion damage |

## License 

[MIT](LICENSE)
