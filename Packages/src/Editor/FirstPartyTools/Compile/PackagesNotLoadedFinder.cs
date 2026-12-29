using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace io.github.hatayama.UnityCliLoop.FirstPartyTools
{
    /// <summary>
    /// Finds where the packages Unity has loaded are not the ones the package files ask for.
    /// </summary>
    internal static class PackagesNotLoadedFinder
    {
        /// <summary>
        /// Unchanged dependencies already absent at startup only warn. A registered package must still match.
        /// </summary>
        internal static PackageLoadOutcome Find(
            Dictionary<string, LoadedPackage> wanted,
            Dictionary<string, LoadedPackage> loaded,
            ISet<string> unchanged)
        {
            Debug.Assert(wanted != null, "wanted must not be null");
            Debug.Assert(loaded != null, "loaded must not be null");

            List<string> errors = new();
            List<string> unregistered = new();
            foreach (var package in wanted)
            {
                if (!loaded.ContainsKey(package.Key) && unchanged.Contains(package.Key))
                {
                    unregistered.Add($"{package.Key} {package.Value.Version}");
                }
                else if (!IsLoaded(package.Key, package.Value, loaded))
                {
                    errors.Add($"{package.Key}: Unity found version {package.Value.Version} but did not load it");
                }
            }
            foreach (string name in loaded.Keys.Except(wanted.Keys))
            {
                errors.Add($"{name}: no longer needed, but Unity did not unload it");
            }
            errors.Sort(System.StringComparer.Ordinal);
            unregistered.Sort(System.StringComparer.Ordinal);
            string warning = unregistered.Count == 0 ? null :
                $"Tuanjie resolved but did not register these unchanged dependencies at startup: {string.Join(", ", unregistered)}. Compiling without them.";
            return PackageLoadOutcome.Finished(errors.ToArray(), warning);
        }

        private static bool IsLoaded(string name, LoadedPackage wanted, Dictionary<string, LoadedPackage> loaded)
        {
            return loaded.TryGetValue(name, out LoadedPackage package) &&
                package.Version == wanted.Version &&
                package.Source == wanted.Source;
        }
    }
}
