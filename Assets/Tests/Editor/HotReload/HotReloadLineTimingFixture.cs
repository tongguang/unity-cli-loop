using System;
using System.Collections;
using System.Runtime.CompilerServices;

namespace io.github.hatayama.UnityCliLoop.Tests.Editor.HotReload
{
    /// <summary>
    /// Methods the line timing tests reload. A reload copies the new code of the first one into it, and lets the others
    /// call their new code.
    /// </summary>
    public sealed class HotReloadLineTimingFixture
    {
        // A short CPU workload gives the profiler a measurable line without sleeping the Editor thread.
        internal static void DoWork(int milliseconds)
        {
            var timer = System.Diagnostics.Stopwatch.StartNew();
            while (timer.ElapsedMilliseconds < milliseconds)
            {
                System.Threading.Thread.SpinWait(100);
            }
        }

        private int _total;

        public int Total => _total;

        [MethodImpl(MethodImplOptions.NoInlining)]
        public void AddUp(int count)
        {
            for (int i = 0; i < count; i++)
            {
                _total += i;
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public void AddUpInLambda(int count)
        {
            Action add = () =>
            {
                for (int i = 0; i < count; i++)
                {
                    _total += i;
                }
            };
            add();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public IEnumerator AddUpInCoroutine(int count)
        {
            for (int i = 0; i < count; i++)
            {
                _total += i;
                yield return null;
            }
        }
    }
}
