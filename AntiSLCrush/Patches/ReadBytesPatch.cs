using HarmonyLib;
using Mirror;
using System.IO;

namespace AntiSLCrush.Patches
{
    // Mirror allocates the array before checking that the data exists. ReadBytesAndSize uses this method too.
    [HarmonyPatch(typeof(NetworkReaderExtensions), nameof(NetworkReaderExtensions.ReadBytes), typeof(NetworkReader), typeof(int))]
    internal static class ReadBytesPatch
    {
        private static void Prefix(NetworkReader reader, int count)
        {
            // Mirror catches this exception and disconnects the sender.
            if (count < 0 || count > reader.Remaining)
            {
                NetworkServerUnpackPatch.BanCurrentSender("ReadBytes");
                throw new EndOfStreamException($"Rejected bytes: count={count}, but only {reader.Remaining} bytes remain.");
            }
        }
    }
}
