using System;
using System.Diagnostics;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    internal static class PrefsMigration
    {
        private const string OldKey = @"HKCU\Software\Project B\Project B";
        private const string Done = "prefsMigrated";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Run()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            try
            {
                if (PlayerPrefs.HasKey(Done)) return;
                string newKey = @"HKCU\Software\" + Application.companyName + @"\" + Application.productName;
                if (Reg("query \"" + OldKey + "\"") == 0 && Reg("copy \"" + OldKey + "\" \"" + newKey + "\" /s /f") == 0)
                    UnityEngine.Debug.Log("Settings copied from the client's old name (" + OldKey + "); login remembered: " + (PlayerPrefs.HasKey("user") ? "yes" : "no"));
                PlayerPrefs.SetInt(Done, 1);
                PlayerPrefs.Save();
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("Settings not copied from the client's old name: " + e.Message); }
#endif
        }

        private static int Reg(string args)
        {
            using (var p = Process.Start(new ProcessStartInfo("reg.exe", args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true }))
            {
                p.StandardOutput.ReadToEnd(); p.StandardError.ReadToEnd();
                return p.WaitForExit(10000) ? p.ExitCode : -1;
            }
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
