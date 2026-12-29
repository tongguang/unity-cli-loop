# When launch keeps waiting

`tloop launch` waits up to 10 minutes for the Editor to finish startup and answer a command.

## A main thread that does not run

While it waits, launch asks the Editor every 5 seconds how long its main thread has been still. Once that is 30 seconds or more, it says so:

```
Tuanjie's main thread has not run for 272s. A dialog, a long import, or startup code in the project or a package is holding it; tloop launch keeps waiting until its 10-minute timeout. Run tloop status in another shell for details.
```

- In a terminal the line replaces the waiting spinner; through a pipe it is printed at most once a minute.
- Nothing is printed while the Editor's server is not up yet, because there is nothing to ask.
- launch does not stop early on it: a first asset import can also hold the main thread for minutes. Decide yourself whether to keep waiting.
- `tloop status` reports `MainThreadBlocked` in the same situation, even though launch's own readiness probe holds the command slot.

## Before the tloop server is up

Until the package's C# loads, there is no server to ask. In that stretch launch reads the Editor log instead (the `-logFile` the Editor was started with, or the default log). When the log has not grown for 60 seconds, it says so with the last line:

```
The tloop server is not up yet, and Tuanjie has not written to its Editor log for 95s (last line: "..."). Tuanjie may be waiting before it loads C#, for example on a package registry it cannot reach; tloop launch keeps waiting until its 10-minute timeout.
```

`tloop status` reports the same as `ServerUnavailable` with `EditorLogSilentSeconds` and `EditorLogLastLine`.

## Tuanjie opened the project without tloop

When Tuanjie is done opening the project and tloop's code is not in it, no server can come up. Launch then stops with `TLOOP_NOT_LOADED` instead of waiting out its 10 minutes, and the Editor keeps running. It makes sure first: 10 seconds without tloop, or 30 for an Editor with a window that was running already, because Tuanjie may be about to compile changed files.

| `Message` says | What to do |
|---|---|
| Compile errors | Fix them, then launch again as `NextActions` say. They are in code that tloop needs, or in an assembly definition, which keeps Tuanjie from compiling anything. For a file under `Library/PackageCache`, choose another version of that package |
| Tuanjie is in Safe Mode | Fix the errors and run `tloop launch`: Tuanjie compiles and leaves Safe Mode by itself. Or, on macOS and Windows, run `tloop launch --restart` to open the project with its errors |
| The project does not contain the tloop package | `tloop package install`, then launch again. In Safe Mode, fix the errors too |
| The log names no compile error | Read `Details.EditorLog` |

- `Details.CompileErrors` holds the first 5 errors of the last compile, those in scripts under `Assets` last because tloop needs none of them. `Details.CompileErrorCount` says how many there are, and `Details.EditorLog` has them all.
- Errors in code that tloop does not need do not stop launch: it returns ready, with `CompileErrorCount`.
- After a repair, Tuanjie looks for changed files when `tloop launch` brings its window to the front. A window that was in front already does not look, and launch then shows the old errors again: run `tloop launch --restart`, which discards unsaved scene changes. On Linux tloop cannot bring the window to the front, so `NextActions` say `--restart` at once. An Editor without a window never looks by itself, so it needs `--restart --batch`.

## When the wait runs out

The error is `UNITY_STARTUP_TIMEOUT`. When the main thread was still for 30 seconds or more at that point, `Details.MainThreadStalledSeconds` gives the seconds; when the server never came up and the log was silent for 60 seconds or more, `Details.EditorLogSilentSeconds` and `Details.EditorLogLastLine` do. Either way the first next action names the `sample` command with the Editor's process ID. On macOS, `sample <pid> 5` prints every thread's native stack; C# methods appear as `???` in it, so it shows where Tuanjie waits but not which package's code.

If Tuanjie started with plain `-batchmode`, without tloop, stalls the same way, the cause is in the project or a package.

## When the Editor ends before it is ready

launch stops a few seconds later with `UNITY_NOT_RUNNING`. Its first next action sends you to that Editor's log, and `Details` has:

- `EditorLog`: where that log is. This is the `--log-file`, or else the log every Editor shares.
- `EditorLogLastLines`: the last eight lines of it that have text.

What the last lines show depends on why the Editor ended:

| Why it ended | `EditorLogLastLines` |
|---|---|
| A package or `Packages/manifest.json` cannot be resolved | The reason, for example `com.example.missing: The file [...] cannot be found` |
| Code quit it with `EditorApplication.Exit` | Shutdown messages only. Search the project and its packages for that call |
| A native crash | On macOS, the outermost stack frames. The code that crashed stands in the first frames, below `Obtained <N> stack frames.` in the log |
| It was killed | Whatever Tuanjie wrote last |

- Read the log before the next launch, which renames or overwrites it.
- "may have crashed" in the message only means that the Editor left `Temp/UnityLockfile` behind. It also does that when it gives up on a package.
- Both fields are missing when launch cannot tell which log is that Editor's, for example because the Editor ended before it wrote one.
