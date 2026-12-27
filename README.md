# Toolbar Cooldown

Client plugin for Space Engineers 1, loaded by [Pulsar](https://github.com/SpaceGT/Pulsar).

It shows the reload time in the toolbar as a circle that fills clockwise, like the cooldowns of an MMORPG. It replaces the dark bar of the game.

| Slot | The circle is full when |
|---|---|
| Weapon type of the ship | the next gun of this type is ready (same rule as the game) |
| Single block (weapon, turret, jump drive, block with a capacitor) | this block is ready |
| Block group | all blocks of the group are ready; damaged and switched off blocks are ignored |

- The circle is only visible while something is reloading.
- With several guns of one type the circle can start again when the next gun is still reloading.
- Only the toolbar of the HUD is changed, not the toolbar in the G menu and not the gamepad display.
- Hand weapons have no circle, the game does not provide a reload progress for them. The same goes for fixed gatling guns and autocannons.
- Client side only, nothing is changed on the blocks or the server.

## How it works

No Harmony patches. The plugin adds its own control to the toolbar of the HUD, which it finds by reflection (one private field). The progress comes from the same functions that the game uses. After an error it turns itself off, the reason is in the game log, marked with `[ToolbarCooldown]`.

## Build

```
dotnet build ClientPlugin -c Release
dotnet run --project Tests
```

The game folder is detected from Steam. To override it, add `-p:Bin64="<path>\Bin64"` to the first command.
Copy `ClientPlugin\bin\Release\net472\ToolbarCooldown.dll` to `<Pulsar>\Legacy\Local\`.

## License

[MIT](LICENSE)
