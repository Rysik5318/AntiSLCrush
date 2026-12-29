using Cryptography;
using HarmonyLib;
using System;
using System.IO;

namespace AntiSLCrush.Patches
{
    // Clients send their public key and signatures as raw data. BouncyCastle needs quadratic time for deeply
    // nested data, so a single 64 KB message freezes the server for seconds. Real ones are much smaller.
    [HarmonyPatch(typeof(ECDSA), "PublicKeyFromString")]
    internal static class EcdsaPublicKeyPatch
    {
        // The largest key used by the game (P-521) has less than 300 characters.
        private const int MaxKeyLength = 1024;

        private static void Prefix(string key)
        {
            // Mirror catches this exception and disconnects the sender.
            if (key != null && key.Length > MaxKeyLength)
            {
                NetworkServerUnpackPatch.BanCurrentSender("PublicKey");
                throw new InvalidDataException($"length={key.Length}, limit={MaxKeyLength}");
            }
        }

        // The original stack trace of nested data has more than 100 000 characters. Keep it out of the log.
        private static Exception Finalizer(Exception __exception) =>
            __exception == null ? null : new InvalidDataException($"Invalid public key: {__exception.Message}");
    }

    [HarmonyPatch(typeof(ECDSA), "VerifyBytes")]
    internal static class EcdsaVerifyPatch
    {
        // The largest possible signature (P-521) has less than 150 bytes.
        private const int MaxSignatureLength = 256;

        private static readonly LogLimiter Limiter = new();

        private static bool Prefix(byte[] signature, ref bool __result)
        {
            if (signature == null || signature.Length <= MaxSignatureLength)
                return true;

            NetworkServerUnpackPatch.BanCurrentSender("Signature");

            // Not Main.Log: join requests are checked on another thread, and Time.time only works on the main thread.
            // Limited, because any address can send a join request.
            if (Limiter.Allow())
                Logger.Error($"[ECDSA] Rejected signature: length={signature.Length}, limit={MaxSignatureLength}.");

            __result = false;
            return false;
        }
    }
}
