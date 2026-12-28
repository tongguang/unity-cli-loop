using System;
using UnityEditor;

namespace io.github.hatayama.UnityCliLoop.ToolContracts
{
    /// <summary>
    /// Tells a batch Editor that tloop launched from every other Unity process, so that what tloop changes in its own
    /// batch Editors leaves GUI Editors and CI test or build runs alone.
    /// </summary>
    internal static class TloopBatchEditor
    {
        private const string LaunchedByTloopArgument = "-launchedByTloop";

        /// <summary>
        /// Returns whether this process is a batch Editor that tloop launched. Call it on the main thread.
        /// </summary>
        internal static bool IsThisProcess()
        {
            return Matches(
                UnityEngine.Application.isBatchMode,
                Environment.GetCommandLineArgs(),
                AssetDatabase.IsAssetImportWorkerProcess());
        }

        /// <summary>
        /// Returns whether a Unity process with these properties is a batch Editor that tloop launched.
        /// </summary>
        internal static bool Matches(bool isBatchMode, string[] commandLineArgs, bool isAssetImportWorker)
        {
            // Why not an import worker: it inherits the batch and launch arguments of the main Editor, but it never
            // runs games or tools.
            return isBatchMode
                && !isAssetImportWorker
                && Array.IndexOf(commandLineArgs, LaunchedByTloopArgument) >= 0;
        }
    }
}
