using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace FunniModInstaller
{
    public enum ModState { Missing, Outdated, Current }

    /// <summary>One Gorilla Tag folder and the mods inside it.</summary>
    public sealed class Game
    {
        public readonly string Folder;

        public Game(string folder) { Folder = folder; }

        public string Plugins => Path.Combine(Folder, "BepInEx", "plugins");
        public bool HasLoader => File.Exists(Path.Combine(Folder, "winhttp.dll"))
            && File.Exists(Path.Combine(Folder, "BepInEx", "core", "BepInEx.dll"));

        public static bool IsGame(string folder) =>
            !string.IsNullOrWhiteSpace(folder) && File.Exists(Path.Combine(folder, "Gorilla Tag.exe"));

        public static bool IsRunning
        {
            get
            {
                var found = Process.GetProcessesByName("Gorilla Tag");
                foreach (var p in found) p.Dispose();
                return found.Length > 0;
            }
        }

        public static string Find()
        {
            var spots = new List<string>();
            if (Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) is string steam)
            {
                string libraries = Path.Combine(steam, @"steamapps\libraryfolders.vdf");
                if (File.Exists(libraries))
                    foreach (Match m in Regex.Matches(File.ReadAllText(libraries), "\"path\"\\s+\"([^\"]+)\""))
                        spots.Add(Path.Combine(m.Groups[1].Value.Replace(@"\\", @"\"), @"steamapps\common\Gorilla Tag"));
                spots.Add(Path.Combine(steam, @"steamapps\common\Gorilla Tag"));
            }
            spots.Add(@"C:\Program Files (x86)\Steam\steamapps\common\Gorilla Tag");
            spots.Add(@"C:\Program Files\Oculus\Software\Software\another-axiom-gorilla-tag");
            var match = spots.FirstOrDefault(IsGame);
            return match == null ? null : Path.GetFullPath(match);
        }

        /// <summary>Every copy of a mod, wherever it was put inside the plugins folder.</summary>
        public string[] Copies(string dll) =>
            Directory.Exists(Plugins) ? Directory.GetFiles(Plugins, dll, SearchOption.AllDirectories) : new string[0];

        public ModState StateOf(string dll, RemoteFile newest)
        {
            var copies = Copies(dll);
            if (copies.Length == 0) return ModState.Missing;
            return copies.All(c => newest.Matches(File.ReadAllBytes(c))) ? ModState.Current : ModState.Outdated;
        }

        /// <summary>Updates the mod where it already is, or adds it to the plugins folder.</summary>
        public void InstallMod(string dll, byte[] data)
        {
            Directory.CreateDirectory(Plugins);
            var targets = Copies(dll);
            if (targets.Length == 0) targets = new[] { Path.Combine(Plugins, dll) };
            foreach (string target in targets) SafeWrite(target, data);
        }

        public void RemoveMod(string dll)
        {
            foreach (string copy in Copies(dll)) File.Delete(copy);
        }

        public void InstallLoader(byte[] zip)
        {
            string root = Path.GetFullPath(Folder).TrimEnd('\\') + "\\";
            using (var archive = new ZipArchive(new MemoryStream(zip)))
            {
                foreach (var entry in archive.Entries)
                {
                    string target = Path.GetFullPath(Path.Combine(root, entry.FullName));
                    if (!target.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                        throw new InstallException("The BepInEx download looked wrong, so it wasn't installed.");
                    if (entry.Name == "") { Directory.CreateDirectory(target); continue; }
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    using (var from = entry.Open())
                    using (var to = new MemoryStream())
                    {
                        from.CopyTo(to);
                        SafeWrite(target, to.ToArray());
                    }
                }
            }
        }

        // Written next to the target first, so a crash can't leave half a file behind.
        private static void SafeWrite(string target, byte[] data)
        {
            string temp = target + ".funni";
            File.WriteAllBytes(temp, data);
            if (File.Exists(target)) File.Replace(temp, target, null);
            else File.Move(temp, target);
        }
    }
}
