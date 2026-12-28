using HarmonyLib;
using Mirror;
using UnityEngine;

namespace AntiSLCrush.Patches
{
    // NaN passes the range checks of the game, because every comparison with it is false.
    // Only data from clients is changed.
    internal static class InvalidNumberPatches
    {
        private static void Fix(ref float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
                value = 0;
        }

        [HarmonyPatch(typeof(NetworkReaderExtensions), nameof(NetworkReaderExtensions.ReadFloat))]
        private static class ReadFloatPatch
        {
            private static void Postfix(ref float __result)
            {
                if (NetworkServerUnpackPatch.IsReadingClientMessage)
                    Fix(ref __result);
            }
        }

        [HarmonyPatch(typeof(NetworkReaderExtensions), nameof(NetworkReaderExtensions.ReadDouble))]
        private static class ReadDoublePatch
        {
            private static void Postfix(ref double __result)
            {
                if (NetworkServerUnpackPatch.IsReadingClientMessage && (double.IsNaN(__result) || double.IsInfinity(__result)))
                    __result = 0;
            }
        }

        [HarmonyPatch(typeof(NetworkReaderExtensions), nameof(NetworkReaderExtensions.ReadVector2))]
        private static class ReadVector2Patch
        {
            private static void Postfix(ref Vector2 __result)
            {
                if (!NetworkServerUnpackPatch.IsReadingClientMessage)
                    return;

                Fix(ref __result.x);
                Fix(ref __result.y);
            }
        }

        // ReadRay uses this method too.
        [HarmonyPatch(typeof(NetworkReaderExtensions), nameof(NetworkReaderExtensions.ReadVector3))]
        private static class ReadVector3Patch
        {
            private static void Postfix(ref Vector3 __result)
            {
                if (!NetworkServerUnpackPatch.IsReadingClientMessage)
                    return;

                Fix(ref __result.x);
                Fix(ref __result.y);
                Fix(ref __result.z);
            }
        }

        [HarmonyPatch(typeof(NetworkReaderExtensions), nameof(NetworkReaderExtensions.ReadVector4))]
        private static class ReadVector4Patch
        {
            private static void Postfix(ref Vector4 __result)
            {
                if (!NetworkServerUnpackPatch.IsReadingClientMessage)
                    return;

                Fix(ref __result.x);
                Fix(ref __result.y);
                Fix(ref __result.z);
                Fix(ref __result.w);
            }
        }

        [HarmonyPatch(typeof(NetworkReaderExtensions), nameof(NetworkReaderExtensions.ReadQuaternion))]
        private static class ReadQuaternionPatch
        {
            private static void Postfix(ref Quaternion __result)
            {
                if (!NetworkServerUnpackPatch.IsReadingClientMessage)
                    return;

                // NaN and infinity in any component also make the sum invalid.
                float sqrMagnitude = __result.x * __result.x + __result.y * __result.y + __result.z * __result.z + __result.w * __result.w;

                if (float.IsNaN(sqrMagnitude) || float.IsInfinity(sqrMagnitude) || sqrMagnitude < 0.0001f)
                    __result = new Quaternion(0, 0, 0, 1);
            }
        }
    }
}
