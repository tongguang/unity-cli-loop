using System;
using UnityEngine;

namespace io.github.hatayama.UnityCliLoop.FirstPartyTools
{
    /// <summary>
    /// How one attempt to make Unity load the packages ended: loaded, refused with Unity's reasons, or cut short
    /// because Unity did not start the script compilation the load needs.
    /// </summary>
    internal sealed class PackageLoadOutcome
    {
        private PackageLoadOutcome(string[] errors, CompileStartPendingDiagnostics compileNotStarted, string warning)
        {
            Errors = errors;
            CompileNotStarted = compileNotStarted;
            Warning = warning;
        }

        /// <summary>
        /// Unity's reason for every package it could not load.
        /// </summary>
        public string[] Errors { get; }
        public string Warning { get; }

        /// <summary>
        /// The Editor state when the wait for the script compilation was given up, or null when it was not.
        /// </summary>
        public CompileStartPendingDiagnostics CompileNotStarted { get; }

        public bool HasErrors => Errors.Length > 0;

        /// <summary>
        /// Creates the outcome of a completed load, including any non-blocking registration warning.
        /// </summary>
        internal static PackageLoadOutcome Finished(string[] errors, string warning = null)
        {
            Debug.Assert(errors != null, "errors must not be null");
            return new PackageLoadOutcome(errors, null, warning);
        }

        internal static PackageLoadOutcome WithoutCompileStart(CompileStartPendingDiagnostics diagnostics)
        {
            Debug.Assert(diagnostics != null, "diagnostics must not be null");
            return new PackageLoadOutcome(Array.Empty<string>(), diagnostics, null);
        }
    }
}
