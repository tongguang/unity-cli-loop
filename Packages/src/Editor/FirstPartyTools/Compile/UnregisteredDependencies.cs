using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.PackageManager;

namespace io.github.hatayama.UnityCliLoop.FirstPartyTools
{
    // Tuanjie can resolve a direct dependency without registering it in the Editor.
    // Only the initial omissions can qualify. A reload or a failed edit must never add new ones.
    internal static class UnregisteredDependencies
    {
        private const string SessionKey = "io.github.tongguang.tloop.Compile.UnregisteredDependencies";

        internal static JObject Refresh(string packagesDirectory, ICollection<string> registered)
        {
            string saved = SessionState.GetString(SessionKey, "");
            if (saved == "{}")
            {
                return new JObject();
            }

            JObject current = Read(packagesDirectory, registered);
            if (current == null)
            {
                // A transient read failure grants no exception and cannot establish a new baseline on retry.
                if (saved.Length == 0)
                {
                    SessionState.SetString(SessionKey, "{}");
                }
                return new JObject();
            }
            if (saved.Length != 0)
            {
                KeepUnchanged(current, JObject.Parse(saved));
            }
            SessionState.SetString(SessionKey, current.ToString(Formatting.None));
            return current;
        }

        internal static bool Matches(JObject unchanged, string name, PackageSource source, string packageId, string hashOrUrl)
        {
            if (unchanged[name] is not JObject entry || string.IsNullOrEmpty(hashOrUrl) ||
                packageId != name + "@" + (string)entry["version"])
            {
                return false;
            }

            // A Git package ID contains its URL. Only the locked commit identifies the resolved revision.
            return source switch
            {
                PackageSource.Git => (string)entry["source"] == "git" && hashOrUrl == (string)entry["hash"],
                PackageSource.Registry => (string)entry["source"] == "registry" && hashOrUrl == (string)entry["url"],
                _ => false
            };
        }

        internal static void KeepUnchanged(JObject current, JObject saved)
        {
            foreach (JProperty entry in current.Properties().ToArray())
            {
                if (!JToken.DeepEquals(entry.Value, saved[entry.Name]))
                {
                    entry.Remove();
                }
            }
        }

        private static JObject Read(string packagesDirectory, ICollection<string> registered)
        {
            string lockPath = Path.Combine(packagesDirectory, "packages-lock.json");
            if (!File.Exists(lockPath))
            {
                return null;
            }

            try
            {
                string manifest = File.ReadAllText(Path.Combine(packagesDirectory, "manifest.json"));
                return Capture(manifest, File.ReadAllText(lockPath), registered);
            }
            catch (IOException)
            {
                return null;
            }
        }

        internal static JObject Capture(string manifestJson, string lockJson, ICollection<string> registered)
        {
            JObject result = new();
            try
            {
                if (JObject.Parse(manifestJson)["dependencies"] is not JObject requests ||
                    JObject.Parse(lockJson)["dependencies"] is not JObject resolved)
                {
                    return null;
                }

                foreach (JProperty request in requests.Properties())
                {
                    if (!registered.Contains(request.Name) && resolved[request.Name] is JObject entry &&
                        request.Value.Type == JTokenType.String && JToken.DeepEquals(request.Value, entry["version"]) &&
                        JToken.DeepEquals(entry["depth"], new JValue(0)))
                    {
                        result[request.Name] = entry;
                    }
                }
            }
            catch (JsonReaderException)
            {
                // The Package Manager reports invalid JSON during resolution.
                return null;
            }
            return result;
        }
    }
}
