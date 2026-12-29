using System;
using System.Collections;
using System.Threading;
using System.Threading.Tasks;

namespace io.github.hatayama.UnityCliLoop.Tests.Editor.LineTimingFixtures
{
    /// <summary>
    /// Methods of the shapes a game has. The line measurement tests run them while they are measured.
    /// </summary>
    internal sealed class LineTimingFixture
    {
        private int _steps;

        internal int Steps => _steps;

        internal void SleepBetweenTwoSteps()
        {
            _steps++;
            DoWork(20);
            _steps++;
        }

        internal int AddUp(int count)
        {
            int sum = 0;
            for (int i = 0; i < count; i++)
            {
                sum += i;
            }

            DoWork(20);
            return sum;
        }

        // A short CPU workload gives the profiler a measurable line without sleeping the Editor thread.
        internal static void DoWork(int milliseconds)
        {
            var timer = System.Diagnostics.Stopwatch.StartNew();
            while (timer.ElapsedMilliseconds < milliseconds)
            {
                System.Threading.Thread.SpinWait(100);
            }
        }

        internal void CallHelper()
        {
            _steps++;
            SleepInHelper(20);
            _steps++;
        }

        internal void SleepInHelper(int milliseconds)
        {
            _steps += milliseconds;
            DoWork(milliseconds);
            _steps -= milliseconds;
        }

        internal int CatchFromHelper()
        {
            try
            {
                ThrowInHelper("expected");
            }
            catch (InvalidOperationException)
            {
                _steps = 100;
            }
            finally
            {
                _steps++;
            }

            DoWork(20);
            return _steps;
        }

        private void ThrowInHelper(string message)
        {
            _steps++;
            throw new InvalidOperationException(message + _steps);
        }

        internal int CatchWithFilter()
        {
            DoWork(20);
            try
            {
                ThrowInHelper("expected");
            }
            catch (InvalidOperationException) when (_steps == 1)
            {
                _steps = 100;
            }

            return _steps;
        }

        internal int CallCatchWithFilter()
        {
            int caught = CatchWithFilter();
            return caught + 1;
        }

        internal void RepeatFromTheFirstStatement()
        {
            do
            {
                _steps++;
            }
            while (_steps < 5);
        }

        internal int CountDown(int number)
        {
            if (number == 0)
            {
                return 0;
            }

            return CountDown(number - 1) + 1;
        }

        internal void RunLambda()
        {
            int milliseconds = 20;
            Invoke(() =>
            {
                _steps += milliseconds;
                DoWork(milliseconds);
            });
        }

        private static void Invoke(Action action)
        {
            action();
        }

        internal void WaitForAnotherThread(ThreadStart run)
        {
            Thread thread = new Thread(run);
            thread.Start();
            if (!thread.Join(1000))
            {
                throw new TimeoutException("The worker did not finish.");
            }
        }

        internal IEnumerator WaitTwice()
        {
            _steps++;
            yield return null;
            DoWork(20);
            yield return null;
            _steps++;
        }

        internal async Task<int> SleepAfterAwait()
        {
            _steps++;
            await Task.CompletedTask;
            DoWork(20);
            return _steps;
        }

        internal void Add(int number)
        {
            _steps += number;
        }

        internal void Add(string number)
        {
            _steps += int.Parse(number);
        }

        internal T ReturnAnything<T>(T value)
        {
            _steps++;
            return value;
        }

        internal struct Counter
        {
            internal int Count;

            internal void CountTo(int number)
            {
                while (Count < number)
                {
                    Count++;
                }
            }
        }
    }

    /// <summary>
    /// A method without code, and a type that inherits one.
    /// </summary>
    internal abstract class LineTimingFixtureBase
    {
        internal int Steps;

        internal abstract void StepInDerivedType();

        internal void StepInBaseType()
        {
            Steps++;
            Steps += Steps;
        }
    }

    internal sealed class DerivedLineTimingFixture : LineTimingFixtureBase
    {
        internal override void StepInDerivedType()
        {
            Steps++;
        }
    }
}
