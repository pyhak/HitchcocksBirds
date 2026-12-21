# Kada • headshot prototype

The Unity project inputs, item icon and starter generator are in `art/Kada/`. No live hooks, no change to alpha.4. Keep these sources outside the shipped Mods folder.

| Bird | Awake | Asleep before impact |
| --- | ---: | ---: |
| Normal | 95% | 100% |
| Feral | 80% | 95% |
| Radiated | 60% | 75% |
| Screamer (scout itself) | 75% | 90% |
| Titan | 10% | 10% |
| Behemoth | 0% | 0% |

Other non-scout tiers currently retain normal damage until tuned.

## Integration checklist

- Host creates one KadaShot for each accepted hbKada projectile using its actual draw duration. Minimum full draw is 1.2 s. Consume one resourceRockSmall per released shot, none on cancellation. Scope to the weapon, never all thrown stones.
- Keep the shot bound to its shooter and projectile. Resolve the first authoritative collision once. Read the actual head hit zone, scout identity and sleep state before waking or damaging the bird. Ignore client-reported kills.
- Impact returning true requests lethal damage through normal game attribution. Never issue a separate second damage event. On false keep normal damage. Preserve XP, loot and Clear credit.
- After damage, call TakeImpactCue(killedByThisImpact) once on the host. PrivateCrack means only HB_KRRK.wav on the shooter's client, with no bird thud, AI noise or broadcast. Bird means a normal HB_Bird_1 through 3 impact. None means no custom bird sound. Delay impact playback until the host decides. Check the original projectile's audio too. Dispose shot state on hit, expiry, disconnect and world close.
- Verify host and guest, body hits, partial draw, duplicate collision events, ordinary lethal headshots, surviving birds and Behemoth immunity to the bonus. Verify the installed vulture hitboxes actually distinguish head from body.

## Local handoff

1. Read art/Kada/README.md. Use a separate Unity project with the game's editor version. Build the bundle locally. Keep Unity intermediates and game files out of Git.
2. Check the installed game's item and projectile implementation, especially actual vulture head hitboxes. Do not silently substitute body hits. Add the hbKada adapter on this branch only.
3. Build and run the focused core tests. Check a single draw and release, cancellation, starter inventory, ammo, attribution, headshots, surviving hits and audio routing with host and guest. Record observed and unverified outcomes separately.
