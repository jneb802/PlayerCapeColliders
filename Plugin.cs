using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using MagicaCloth2;
using UnityEngine;

namespace PlayerCapeColliders
{
    // Port of the idea behind HugotheDwarf's More and Modified Player Cloth Colliders to the
    // MagicaCloth2 capes Valheim uses now: extra capsule colliders on the head, arms, legs and feet
    // are added to VisEquipment.m_clothColliders, which SetupCloth copies into every cape.
    [BepInPlugin(Guid, Name, Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "odin.playercapecolliders";
        public const string Name = "Player Cape Colliders";
        public const string Version = "0.3.1";

        internal static ManualLogSource Log;
        internal static ConfigEntry<float> RadiusScale;
        internal static ConfigEntry<ColliderCollisionConstraint.Mode> CollisionMode;
        internal static bool LoggedVanilla;

        private void Awake()
        {
            Log = Logger;
            RadiusScale = Config.Bind("General", "RadiusScale", 1f, "Multiplier on every added collider radius.");
            CollisionMode = Config.Bind("General", "CollisionMode", ColliderCollisionConstraint.Mode.Edge, "Cape collision mode. Edge tests cape edges against the colliders, so limbs cannot pass between cape vertices.");
            new Harmony(Guid).PatchAll();
            Log.LogInfo($"{Name} {Version} loaded");
        }

        // Some mod prefabs were saved for the old Unity Cloth, so their VisEquipment.m_clothColliders still holds
        // UnityEngine.CapsuleCollider objects in a List<ColliderComponent> (Dreanegade Hunter Legacy 1.0.8 armor
        // stands). MagicaCloth2 crashes natively on them when a cape is attached, so drop every entry that is not
        // a ColliderComponent. The check uses the runtime type; a cast or a member call on such an entry is unsafe.
        internal static void DropWrongTypeColliders(VisEquipment ve)
        {
            List<ColliderComponent> list = ve.m_clothColliders;
            if (list == null)
            {
                return;
            }
            int removed = list.RemoveAll(c => ((object)c) != null && !(((object)c) is ColliderComponent));
            if (removed > 0)
            {
                Log.LogWarning($"removed {removed} cloth colliders of the old Unity type from {ve.transform.root.name}/{ve.name}; MagicaCloth2 cannot use them");
            }
        }
    }

    // A capsule from bone Bone toward bone Toward (or along Bone's up axis), on Bone,
    // lengthened by Pad metres at both ends.
    internal struct Segment
    {
        public string Name;
        public string Bone;
        public string Toward;
        public float Radius;
        public float FallbackLength;
        public float Pad;

        public Segment(string name, string bone, string toward, float radius, float fallbackLength, float pad = 0f)
        {
            Name = name;
            Bone = bone;
            Toward = toward;
            Radius = radius;
            FallbackLength = fallbackLength;
            Pad = pad;
        }
    }

    [HarmonyPatch(typeof(VisEquipment), "Awake")]
    internal static class VisEquipmentAwakePatch
    {
        private static readonly Segment[] Segments =
        {
            new Segment("Head", "Head", "HeadTop_End", 0.12f, 0.2f),
            new Segment("LeftUpperArm", "LeftArm", "LeftForeArm", 0.07f, 0.28f),
            new Segment("RightUpperArm", "RightArm", "RightForeArm", 0.07f, 0.28f),
            new Segment("LeftForeArm", "LeftForeArm", "LeftHand", 0.07f, 0.26f),
            new Segment("RightForeArm", "RightForeArm", "RightHand", 0.07f, 0.26f),
            new Segment("LeftHand", "LeftHand", "LeftHandMiddle1", 0.065f, 0.1f, 0.03f),
            new Segment("RightHand", "RightHand", "RightHandMiddle1", 0.065f, 0.1f, 0.03f),
            new Segment("LeftThigh", "LeftUpLeg", "LeftLeg", 0.13f, 0.42f),
            new Segment("RightThigh", "RightUpLeg", "RightLeg", 0.13f, 0.42f),
            new Segment("LeftShin", "LeftLeg", "LeftFoot", 0.115f, 0.42f, 0.04f),
            new Segment("RightShin", "RightLeg", "RightFoot", 0.115f, 0.42f, 0.04f),
            new Segment("LeftFoot", "LeftFoot", "LeftToeBase", 0.08f, 0.16f, 0.07f),
            new Segment("RightFoot", "RightFoot", "RightToeBase", 0.08f, 0.16f, 0.07f),
            new Segment("Hips", "LeftUpLeg", "RightUpLeg", 0.19f, 0.2f, 0.06f),
            new Segment("Waist", "Spine", "Spine2", 0.19f, 0.3f),
            new Segment("Chest", "LeftArm", "RightArm", 0.15f, 0.35f),
        };

        private static void Postfix(VisEquipment __instance)
        {
            Plugin.DropWrongTypeColliders(__instance);
            if (!__instance.m_isPlayer || __instance.m_clothColliders == null)
            {
                return;
            }
            Transform root = __instance.transform;
            if (!Plugin.LoggedVanilla)
            {
                Plugin.LoggedVanilla = true;
                foreach (ColliderComponent c in __instance.m_clothColliders)
                {
                    if (c == null) continue;
                    Plugin.Log.LogInfo($"vanilla collider {c.name} on {c.transform.parent?.name} type={c.GetColliderType()} size={c.GetSize()} scale={c.GetScale():F4} center={c.center}");
                }
            }
            int added = 0;
            foreach (Segment s in Segments)
            {
                Transform bone = Find(root, s.Bone);
                if (bone == null || bone.Find("PCC_" + s.Name) != null)
                {
                    continue;
                }
                Transform toward = Find(root, s.Toward);
                GameObject go = new GameObject("PCC_" + s.Name);
                go.SetActive(false);
                Transform t = go.transform;
                t.SetParent(bone, false);
                t.localPosition = Vector3.zero;
                t.position = bone.position;
                Vector3 ps = bone.lossyScale;
                t.localScale = new Vector3(1f / Mathf.Abs(ps.x), 1f / Mathf.Abs(ps.y), 1f / Mathf.Abs(ps.z));
                float length = s.FallbackLength;
                Vector3 worldDir = bone.up;
                if (toward != null && toward != bone)
                {
                    Vector3 d = toward.position - bone.position;
                    if (d.magnitude > 0.01f)
                    {
                        length = d.magnitude;
                        worldDir = d.normalized;
                    }
                }
                t.rotation = Quaternion.FromToRotation(Vector3.up, worldDir);
                t.position = bone.position - worldDir * s.Pad;
                length += 2f * s.Pad;
                MagicaCapsuleCollider cap = go.AddComponent<MagicaCapsuleCollider>();
                cap.direction = MagicaCapsuleCollider.Direction.Y;
                cap.alignedOnCenter = false;
                float r = s.Radius * Plugin.RadiusScale.Value;
                cap.SetSize(r, r, length);
                go.SetActive(true);
                __instance.m_clothColliders.Add(cap);
                added++;
            }
            if (added > 0)
            {
                Plugin.Log.LogDebug($"added {added} cape colliders to {__instance.name}");
            }
        }

        private static Transform Find(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                Transform r = Find(t.GetChild(i), name);
                if (r != null) return r;
            }
            return null;
        }
    }

    [HarmonyPatch(typeof(VisEquipment), "SetupCloth")]
    internal static class VisEquipmentSetupClothPatch
    {
        private static void Prefix(VisEquipment __instance, GameObject item)
        {
            Plugin.DropWrongTypeColliders(__instance);
            if (!__instance.m_isPlayer || item == null)
            {
                return;
            }
            foreach (MagicaCloth cloth in item.GetComponentsInChildren<MagicaCloth>())
            {
                cloth.SerializeData.colliderCollisionConstraint.mode = Plugin.CollisionMode.Value;
            }
        }

        private static void Postfix(VisEquipment __instance, GameObject item)
        {
            if (!__instance.m_isPlayer || item == null)
            {
                return;
            }
            foreach (MagicaCloth cloth in item.GetComponentsInChildren<MagicaCloth>())
            {
                ColliderCollisionConstraint.SerializeData c = cloth.SerializeData.colliderCollisionConstraint;
                Plugin.Log.LogInfo($"cape {item.name}/{cloth.name}: colliders={c.colliderList.Count} mode={c.mode} on {__instance.name}");
            }
        }
    }
}
