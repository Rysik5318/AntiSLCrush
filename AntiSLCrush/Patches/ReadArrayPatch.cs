using HarmonyLib;
using Mirror;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace AntiSLCrush.Patches
{
    // Mirror allocates arrays and lists using the length sent by the client, before checking that the data exists.
    // Every game method that calls reader.ReadArray<T>() / reader.ReadList<T>() is redirected to the checked versions below.
    internal static class ReadArrayPatch
    {
        // The two replacements. They only add a check and then call the original method.
        public static T[] ReadArray<T>(NetworkReader reader)
        {
            CheckLength(reader);
            return NetworkReaderExtensions.ReadArray<T>(reader);
        }

        public static List<T> ReadList<T>(NetworkReader reader)
        {
            CheckLength(reader);
            return NetworkReaderExtensions.ReadList<T>(reader);
        }

        private static void CheckLength(NetworkReader reader)
        {
            // Too short to contain a length: let Mirror handle it.
            if (reader.Remaining < sizeof(int))
                return;

            int start = reader.Position;
            int length = reader.ReadInt();
            int remaining = reader.Remaining;
            reader.Position = start;

            // Each element takes at least one byte. Mirror catches this exception and disconnects the sender.
            if (length > remaining)
            {
                NetworkServerUnpackPatch.BanCurrentSender("ReadArray");
                throw new EndOfStreamException($"Rejected array: length={length}, but only {remaining} bytes remain.");
            }
        }

        // Returns the number of patched methods.
        internal static int Apply(Harmony harmony)
        {
            CheckFormat();

            var transpiler = new HarmonyMethod(typeof(ReadArrayPatch), nameof(Transpiler));
            List<MethodBase> targets = FindCallers().ToList();

            foreach (MethodBase method in targets)
                harmony.Patch(method, transpiler: transpiler);

            return targets.Count;
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            foreach (CodeInstruction instruction in instructions)
            {
                if (IsUncheckedRead(instruction.operand, out MethodInfo read))
                    instruction.operand = AccessTools.Method(typeof(ReadArrayPatch), read.Name).MakeGenericMethod(read.GetGenericArguments());

                yield return instruction;
            }
        }

        private static bool IsUncheckedRead(object operand, out MethodInfo method)
        {
            method = operand as MethodInfo;
            return method != null
                && method.IsGenericMethod
                && method.DeclaringType == typeof(NetworkReaderExtensions)
                && (method.Name == "ReadArray" || method.Name == "ReadList");
        }

        // All methods of the game and Mirror that take a NetworkReader and call ReadArray / ReadList.
        private static IEnumerable<MethodBase> FindCallers()
        {
            return AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => a.GetName().Name == "Assembly-CSharp" || a.GetName().Name == "Mirror")
                .SelectMany(AccessTools.GetTypesFromAssembly)
                .Where(t => !t.ContainsGenericParameters)
                .SelectMany(t => t.GetMethods(AccessTools.allDeclared))
                .Where(m => !m.ContainsGenericParameters
                    && m.GetParameters().Any(p => p.ParameterType == typeof(NetworkReader))
                    && HasUncheckedRead(m));
        }

        private static bool HasUncheckedRead(MethodInfo method)
        {
            try
            {
                return method.GetMethodBody() != null
                    && PatchProcessor.ReadMethodBody(method).Any(i => IsUncheckedRead(i.Value, out _));
            }
            catch (Exception e)
            {
                // One unreadable method must not leave all the others unprotected.
                Main.Log($"[ReadArrayPatch] Skipped {method.DeclaringType?.FullName}.{method.Name}: {e.Message}", true);
                return false;
            }
        }

        // CheckLength expects a plain 4-byte length. Newer Mirror versions use another format,
        // where this check would reject normal messages, so refuse to patch instead.
        private static void CheckFormat()
        {
            var writer = new NetworkWriter();
            writer.WriteArray(new byte[3]);

            var reader = new NetworkReader(writer.ToArraySegment());
            if (reader.Remaining != sizeof(int) + 3 || reader.ReadInt() != 3)
                throw new NotSupportedException("Unknown Mirror array format.");
        }
    }
}
