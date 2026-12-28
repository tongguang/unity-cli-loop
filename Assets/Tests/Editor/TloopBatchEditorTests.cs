using NUnit.Framework;

using io.github.hatayama.UnityCliLoop.ToolContracts;

namespace io.github.hatayama.UnityCliLoop.Tests.Editor
{
    /// <summary>
    /// Verifies which Unity processes count as a batch Editor that tloop launched. Each rejected case changes one
    /// condition from the accepted one, so one rejection cannot hide another.
    /// </summary>
    public sealed class TloopBatchEditorTests
    {
        private static readonly string[] TloopBatchArguments = { "Tuanjie", "-batchmode", "-launchedByTloop" };

        /// <summary>
        /// Verifies a batch Editor that tloop launched is recognized.
        /// </summary>
        [Test]
        public void Matches_ABatchEditorThatTloopLaunched()
        {
            Assert.That(TloopBatchEditor.Matches(true, TloopBatchArguments, false), Is.True);
        }

        /// <summary>
        /// Verifies a GUI Editor is not one, even when tloop launched it.
        /// </summary>
        [Test]
        public void Matches_NeedsBatchMode()
        {
            Assert.That(TloopBatchEditor.Matches(false, TloopBatchArguments, false), Is.False);
        }

        /// <summary>
        /// Verifies a batch Editor without tloop's exact launch flag, such as a CI run, is not one.
        /// </summary>
        [TestCase("-nographics")]
        [TestCase("-launchedByTloopX")]
        [TestCase("-launchedByUloop")]
        public void Matches_NeedsTheLaunchFlag(string otherArgument)
        {
            string[] commandLineArgs = { "Tuanjie", "-batchmode", otherArgument };

            Assert.That(TloopBatchEditor.Matches(true, commandLineArgs, false), Is.False);
        }

        /// <summary>
        /// Verifies an asset import worker, which inherits the launch arguments, is not one.
        /// </summary>
        [Test]
        public void Matches_RejectsAnImportWorker()
        {
            Assert.That(TloopBatchEditor.Matches(true, TloopBatchArguments, true), Is.False);
        }
    }
}
