# Player Cape Colliders

BepInEx plugin for Valheim that stops capes and cloaks passing through the player's body.

Valheim now simulates capes with MagicaCloth2. HugotheDwarf's
[More and Modified Player Cloth Colliders](https://thunderstore.io/c/valheim/p/HugotheDwarf/More_and_Modified_Player_Cloth_Colliders/)
3.1.0 was written for Unity Cloth `CapsuleCollider[]`, so on current builds it throws
`MissingFieldException: VisEquipment.m_clothColliders` and adds nothing. This plugin does the same job for MagicaCloth2:

- adds `MagicaCapsuleCollider`s to the player's head, upper arms, forearms, hands, thighs, shins,
  feet, hips, waist and chest (`VisEquipment.Awake` postfix, appended to `m_clothColliders`, which
  `SetupCloth` copies into every cape);
- sets the cape's collider collision mode to `Edge` (`SetupCloth` prefix), so limbs cannot pass
  between the cape's few vertices.

Capes are simulated on every client, so recordings replayed with a replay or camera mod also render
without clipping once the plugin is loaded.

## Install

Copy `PlayerCapeColliders.dll` into `BepInEx/plugins/PlayerCapeColliders/`. The log shows
`Loading [Player Cape Colliders 0.3.0]`.

## Config

`BepInEx/config/odin.playercapecolliders.cfg`:

- `RadiusScale` (default 1): multiplier on every added collider radius.
- `CollisionMode` (default `Edge`): `Point` or `Edge`.

## Build

Copy these into `lib/` (not committed):

- from `valheim_Data/Managed`: `assembly_valheim.dll`, `MagicaClothV2.dll`, `UnityEngine.dll`, `UnityEngine.CoreModule.dll`
- from `BepInEx/core`: `BepInEx.dll`, `0Harmony.dll`

Then run `dotnet build -c Release`. The DLL is in `bin/Release/net48/`.

## Credits

The idea and the body parts covered come from HugotheDwarf's More and Modified Player Cloth Colliders.
