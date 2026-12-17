using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace RazorEnhanced
{
    internal sealed class ClassicUOSettings
    {
        internal string ProfileName { get; set; }
        internal string Host { get; set; }
        internal uint Port { get; set; }
        internal string UOFolder { get; set; }
        internal int Encryption { get; set; }
        internal string ClassicUODirectory { get; set; }
    }

    /// <summary>
    /// macOS-only path discovery and runtime setup for Razor Enhanced.
    /// The launcher talks to ClassicUO directly and does not need
    /// ClassicUOLauncher to be installed.
    /// </summary>
    internal static class MacDefaults
    {
        private static readonly string[] ClassicUOBinaryNames =
        {
            "ClassicUO.bin.osx",
            "ClassicUO.bin.x86_64"
        };

        private static readonly string[] ClassicUODirectories =
        {
            "/Applications/ClassicUO",
            "/Applications/ClassicUO.app/Contents/MacOS",
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Applications", "ClassicUO"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "ClassicUO")
        };

        private static ClassicUOSettings m_Settings;
        private static bool m_SettingsLoaded;

        internal static string HomeDirectory =>
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        internal static string DefaultClassicUODirectory()
        {
            foreach (string dir in ClassicUODirectories)
            {
                if (FindClassicUOBinary(dir) != null)
                    return dir;
            }
            return "/Applications/ClassicUO";
        }

        internal static string DefaultUOFolder()
        {
            ClassicUOSettings settings = ReadClassicUOSettings();
            if (settings != null && !string.IsNullOrEmpty(settings.UOFolder) && Directory.Exists(settings.UOFolder))
                return settings.UOFolder;

            string home = HomeDirectory;
            string[] candidates =
            {
                Path.Combine(home, "UOClassic"),
                Path.Combine(home, "uo"),
                Path.Combine(home, "UO"),
                Path.Combine(home, "Ultima Online"),
                Path.Combine(home, "Applications", "Ultima Online"),
                "/Applications/Ultima Online",
                Path.Combine(home, "Library", "Application Support", "Ultima Online"),
                Path.Combine(home, "Library", "Application Support", "ClassicUO", "Data"),
                "/opt/uo",
                "/usr/local/games/uo"
            };

            foreach (string dir in candidates)
            {
                if (!Directory.Exists(dir))
                    continue;
                if (File.Exists(Path.Combine(dir, "client.exe")) ||
                    File.Exists(Path.Combine(dir, "art.mul")) ||
                    File.Exists(Path.Combine(dir, "artidx.mul")) ||
                    File.Exists(Path.Combine(dir, "tiledata.mul")))
                {
                    return dir;
                }
            }

            return Path.Combine(home, "UOClassic");
        }

        private static string FindClassicUOBinary(string directory)
        {
            if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory))
                return null;

            foreach (string name in ClassicUOBinaryNames)
            {
                string candidate = Path.Combine(directory, name);
                if (File.Exists(candidate))
                    return candidate;
            }
            return null;
        }

        /// <summary>
        /// Accepts a directory, a ClassicUO.exe/wrapper path or the native
        /// ClassicUO.bin.osx binary and returns the native macOS executable.
        /// </summary>
        internal static string ResolveClassicUO(string configured)
        {
            if (!string.IsNullOrWhiteSpace(configured))
            {
                string value = configured.Trim();
                if (Directory.Exists(value))
                {
                    string binary = FindClassicUOBinary(value);
                    if (binary != null)
                        return binary;
                }
                else if (File.Exists(value))
                {
                    string name = Path.GetFileName(value);
                    if (ClassicUOBinaryNames.Any(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase)))
                        return value;

                    // ClassicUO.exe / ClassicUO wrapper are not used on macOS;
                    // prefer the native binary next to them.
                    string directory = Path.GetDirectoryName(value);
                    string binary = FindClassicUOBinary(directory);
                    if (binary != null)
                        return binary;
                    return value;
                }
                else
                {
                    // A Windows-style path or stale profile entry.
                    string directory = Path.GetDirectoryName(value);
                    string binary = FindClassicUOBinary(directory);
                    if (binary != null)
                        return binary;
                }
            }

            foreach (string dir in ClassicUODirectories)
            {
                string binary = FindClassicUOBinary(dir);
                if (binary != null)
                    return binary;
            }

            return null;
        }

        internal static ClassicUOSettings ReadClassicUOSettings()
        {
            if (m_SettingsLoaded)
                return m_Settings;

            m_SettingsLoaded = true;
            try
            {
                string dir = DefaultClassicUODirectory();
                if (!Directory.Exists(dir))
                    return null;

                string[] files = Directory.GetFiles(dir, "settings_*.json");
                if (files.Length == 0)
                    return null;

                string file = files.OrderBy(f => f, StringComparer.OrdinalIgnoreCase).First();
                JObject json = JObject.Parse(File.ReadAllText(file));
                ClassicUOSettings settings = new()
                {
                    ProfileName = Path.GetFileNameWithoutExtension(file).Substring("settings_".Length),
                    Host = (string)json["ip"],
                    UOFolder = (string)json["ultimaonlinedirectory"],
                    Encryption = json["encryption"]?.Value<int>() ?? 0,
                    ClassicUODirectory = dir
                };
                uint port = 0;
                if (uint.TryParse(json["port"]?.ToString(), out port))
                    settings.Port = port;
                m_Settings = settings;
            }
            catch
            {
                m_Settings = null;
            }
            return m_Settings;
        }

        internal static Shard CreateDefaultShard(string description = null)
        {
            ClassicUOSettings settings = ReadClassicUOSettings();
            string uoFolder = DefaultUOFolder();
            string cuo = ResolveClassicUO(DefaultClassicUODirectory());
            string host = settings?.Host;
            if (string.IsNullOrWhiteSpace(host) || !IsValidHost(host))
                host = "127.0.0.1";
            uint port = settings?.Port > 0 ? settings.Port : 2593;
            string name = description;
            if (string.IsNullOrWhiteSpace(name))
                name = !string.IsNullOrWhiteSpace(settings?.ProfileName) ? settings.ProfileName : "MyUO";

            return new Shard(
                name,
                Path.Combine(uoFolder, "client.exe"),
                uoFolder,
                cuo ?? string.Empty,
                host,
                port,
                true,
                settings != null && settings.Encryption != 0,
                true);
        }

        private static bool IsValidHost(string host)
        {
            return !string.IsNullOrWhiteSpace(host) &&
                   Regex.IsMatch(host.Trim(), @"^[A-Za-z0-9._:-]+$");
        }

        private static string NormalizePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return string.Empty;
            try
            {
                return Path.GetFullPath(path.Trim()).TrimEnd(Path.DirectorySeparatorChar);
            }
            catch
            {
                return path.Trim();
            }
        }

        internal static bool RepairShard(Shard shard)
        {
            if (shard == null)
                return false;

            bool changed = false;
            ClassicUOSettings settings = ReadClassicUOSettings();

            if (string.IsNullOrWhiteSpace(shard.ClientFolder) || !Directory.Exists(shard.ClientFolder))
            {
                string folder = DefaultUOFolder();
                if (folder != null && !string.Equals(shard.ClientFolder, folder, StringComparison.Ordinal))
                {
                    shard.ClientFolder = folder;
                    changed = true;
                }
            }

            string expectedClient = string.IsNullOrWhiteSpace(shard.ClientFolder)
                ? string.Empty
                : Path.Combine(shard.ClientFolder, "client.exe");
            if (!string.IsNullOrWhiteSpace(expectedClient) &&
                (!File.Exists(shard.ClientPath) ||
                 !string.Equals(NormalizePath(Path.GetDirectoryName(shard.ClientPath ?? "")),
                     NormalizePath(shard.ClientFolder), StringComparison.Ordinal)))
            {
                shard.ClientPath = expectedClient;
                changed = true;
            }

            string resolvedCuo = ResolveClassicUO(shard.CUOClient);
            if (!string.IsNullOrEmpty(resolvedCuo) &&
                !string.Equals(resolvedCuo, shard.CUOClient, StringComparison.Ordinal))
            {
                shard.CUOClient = resolvedCuo;
                changed = true;
            }

            if (string.IsNullOrWhiteSpace(shard.Host) || !IsValidHost(shard.Host))
            {
                string host = settings?.Host;
                if (string.IsNullOrWhiteSpace(host) || !IsValidHost(host))
                    host = "127.0.0.1";
                shard.Host = host;
                changed = true;
            }

            if (shard.Port == 0)
            {
                shard.Port = settings?.Port > 0 ? settings.Port : 2593;
                changed = true;
            }

            return changed;
        }

        internal static void RepairAllShards(List<Shard> shards)
        {
            bool changed = false;
            foreach (Shard shard in shards)
            {
                if (RepairShard(shard))
                    changed = true;
            }
            if (changed)
                Shard.Save();
        }

        /// <summary>
        /// Creates the libgdiplus compatibility symlinks required by
        /// ClassicUO's Mono dllmap (it asks for libgdiplus.0.dylib).
        /// </summary>
        internal static void EnsureRuntimeLinks()
        {
            try
            {
                string root = Assistant.Engine.RootPath;
                string x11 = Path.Combine(root, "libgdiplus-x11.dylib");
                if (!File.Exists(x11))
                    return;

                foreach (string name in new[] { "libgdiplus.0.dylib", "libgdiplus.dylib" })
                {
                    string link = Path.Combine(root, name);
                    if (!File.Exists(link))
                        RunProcess("/bin/ln", $"-sfn \"libgdiplus-x11.dylib\" \"{link}\"");
                }
            }
            catch (Exception e)
            {
                Assistant.Utility.Logger.Debug($"EnsureRuntimeLinks failed: {e.Message}");
            }
        }

        internal static string GetLaunchDisplay()
        {
            string display = Environment.GetEnvironmentVariable("DISPLAY");
            if (!string.IsNullOrWhiteSpace(display))
                return display.Trim();

            try
            {
                string output = CaptureProcess("/bin/launchctl", "getenv DISPLAY");
                if (!string.IsNullOrWhiteSpace(output))
                    return output.Trim();
            }
            catch
            {
            }

            return ":0";
        }

        internal static string BuildDyldFallbackPath()
        {
            List<string> paths = new()
            {
                Assistant.Engine.RootPath,
                "/opt/X11/lib",
                "/Library/Frameworks/Mono.framework/Versions/Current/lib",
                "/usr/local/lib",
                "/usr/lib"
            };

            string existing = Environment.GetEnvironmentVariable("DYLD_FALLBACK_LIBRARY_PATH");
            if (!string.IsNullOrWhiteSpace(existing))
            {
                foreach (string part in existing.Split(':'))
                {
                    if (!string.IsNullOrWhiteSpace(part) && !paths.Contains(part))
                        paths.Add(part);
                }
            }

            return string.Join(":", paths);
        }

        private static string CaptureProcess(string fileName, string arguments)
        {
            using Process process = new();
            process.StartInfo = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            process.Start();
            string output = process.StandardOutput.ReadToEnd();
            process.WaitForExit(2000);
            return output;
        }

        private static void RunProcess(string fileName, string arguments)
        {
            using Process process = new();
            process.StartInfo = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            process.Start();
            process.WaitForExit(2000);
        }
    }
}
