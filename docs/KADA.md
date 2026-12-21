# Kada • headshot prototype

Core logic and offline tests only. No live hooks, no change to alpha.4.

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
- After damage, pass the death result for that exact impact to TakeShooterCue. Play a single HB_Headshot_1..3 on the firing player's client only. No AI noise from that private cue. Avoid host double playback. Dispose shot state on hit, expiry, disconnect and world close.
- Verify host and guest, body hits, partial draw, duplicate collision events, ordinary lethal headshots, surviving birds and Behemoth immunity to the bonus. Verify the installed vulture hitboxes actually distinguish head from body.
