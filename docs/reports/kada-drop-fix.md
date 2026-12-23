# Dropped slingshot: red console errors

23 December 2026, branch `feat/hb-kada-tiers`, V3.5.0 (b16). Affects alpha.5 and alpha.6, all three slingshots.

## Error

Owner's log of 23 December, 844 times in one session:

```
NullReferenceException
  at UnityEngine.Renderer.set_enabled
  at EntityItem.VisiblityCheck
  at World.SetEntitiesVisibleNearToLocalPlayer
  at GameManager.UpdateTick
```

## Cause

`KadaView.Build` puts our model on a vanilla bow prefab and removed the bow's renderers with `Destroy`. Unity carries that out at the end of the frame. A dropped item (`EntityItem.createMesh`) lists its renderers in the same frame, so it kept three that were gone a moment later, and set `enabled` on them at every visibility check. The exception also cut that tick short, and our own renderer, last in the list, was probably never switched on, leaving the dropped slingshot invisible (read from the code, not looked at in the old build).

A held slingshot has no such list, so the fault showed only on the ground. The three slingshots share this code.

## Fix

The bow's renderers stay alive with `forceRenderingOff`, so the game may switch `enabled` as it likes and they still never draw. Its LOD group is only disabled. Stats, sounds, models and items are unchanged.

## Verified in the game

Isolated trial profile, one client as host, two sessions, 0 exceptions.

| Check | Result |
| --- | --- |
| Slingshots on the ground (all three) | 0 destroyed renderers, 1 drawing (ours), 3 hidden; visible in the picture |
| Drop with the key, all three; Hunter in the middle of a draw | on the ground, loaded ball kept |
| Drop from the inventory window | Hunter |
| Collect with E | all three |
| Equip, change weapon, bag to toolbelt | Hunter and Tactical |
| Bag to crate and back | Hunter and Tactical |
| Shot after collecting | Hunter with iron, full draw, damage 50 |
| Save and load with all three on the ground | still there and visible, loaded ball and ammo kept |
| Drop through the vanilla guest package (written, read, processed on the host) | all three, loaded ball and ammo kept |

## Verified offline only

- `test_vanilla_renderers_are_hidden_not_destroyed` fails on the old code and passes now. Full check: Python OK, build OK, C# 159/159.
- Read in the game code: a guest builds a dropped item with the same `EntityItem.createMesh`, and collecting goes through the vanilla package. The mod has no patch on either.

## Not verified

A second player seeing and collecting a dropped slingshot in a real session. Every player needs the fixed package, because each computer builds its own model of the item.

## Package

`build/HitchcocksBirds-0.1.0-alpha.7-coop.zip`, SHA256 `eb33b6e735a2d3f5382e825219917450818883b7ca003bed8afcb901a33183a8`. Only the DLL differs from alpha.6. Published as pre-release `v0.1.0-alpha.7-coop` at the owner's request.
