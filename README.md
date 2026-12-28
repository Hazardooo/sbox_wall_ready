# Wall Ready

[Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3865299340) · [Русский](README.ru.md)

Wall Ready raises your weapon as you approach a wall in **s&box Sandbox**. Back up or turn away and the barrel comes down. Other players see your character lift the weapon, too.

![Side view of a player raising an M4A1 next to a wall](Workshop/side.png)

## Try it

1. Subscribe on Steam Workshop and enable **Wall Ready** in Sandbox.
2. Walk toward a closed door with an M4A1. Switch to a USP at the same spot. The pistol needs less clearance.
3. Move right up to the door and try primary fire. The trigger is blocked and the magazine count stays the same. Step back to fire again.

No keybinds or other addons are required. If you hold the trigger on an automatic weapon, firing can resume as soon as the barrel clears the obstacle.

## Compatibility

The addon uses the weapon's hold type to estimate its length. It supports standard pistols, SMGs, rifles and shotguns. The Tool Gun and Physics Gun keep their usual behavior. Custom input, animation graphs or damage handling may need separate integration.

Each client uses the player's eye position and facing direction to animate the weapon. The host checks clearance independently when a hit reaches `Component.IDamageable.IEvents.OnDamaging`. This cancels blocked hits on players and other targets that use that event. It does not reject the underlying shot request or control client-side ammo and effects.

## Development

Clone the repository, open [wall_ready.sbproj](wall_ready.sbproj) in s&box Studio and run `scenes/testing_scene.scene`. The [addon script](Assets/wall_ready.csx) contains the distance presets in `Reach` and the firing threshold in `ContactLimit`.

For a multiplayer check, host the scene and connect a second instance. Watch the shooter from the side as they approach a wall and back away. Check the magazine on the shooter’s screen and the target’s health on the host.

[Workshop description](Workshop/description.en.txt) · [Change notes](Workshop/changelog.txt)
