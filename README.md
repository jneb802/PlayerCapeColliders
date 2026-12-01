# Player Cape Colliders

BepInEx plugin for Valheim capture profiles. Valheim now simulates capes with MagicaCloth2, so
HugotheDwarf's More and Modified Player Cloth Colliders 3.1.0 (written for Unity Cloth
`CapsuleCollider[]`) throws `MissingFieldException: VisEquipment.m_clothColliders` and adds nothing.
This plugin does the same job for MagicaCloth2:

- adds `MagicaCapsuleCollider`s to the player's head, upper arms, forearms, hands, thighs, shins,
  feet, hips, waist and chest (`VisEquipment.Awake` postfix, appended to `m_clothColliders`, which
  `SetupCloth` copies into every cape);
- sets the cape's collider collision mode to `Edge` (`SetupCloth` prefix), so limbs cannot pass
  between the cape's few vertices.

The cape is simulated during cameraTools replay playback, so takes recorded without this plugin
render without clipping once it is loaded.

Build: copy `assembly_valheim.dll`, `MagicaClothV2.dll`, `UnityEngine.dll`,
`UnityEngine.CoreModule.dll` (from `valheim_Data/Managed`) and `BepInEx.dll`, `0Harmony.dll`
(from `BepInEx/core`) into `lib/`, then `dotnet build -c Release`.

Config (`odin.playercapecolliders.cfg`): `RadiusScale` (multiplier on added radii), `CollisionMode`
(`Edge` default).

Made for odin#284 (Armory Moder Short v3).
