---
name: tloop-launch
description: "Launch or restart Tuanjie Editor when it is closed, stays frozen after retries, or compile recommends a restart for slow domain reloads. Use --batch to run without a window. GUI launches bring the window forward."
---

# tloop launch

Launch Tuanjie Editor with the correct version for a project.

`tloop launch` is not fire-and-forget. When Tuanjie needs to start or restart, the command waits
until Tuanjie is actually ready for CLI operations before it exits.

## Usage

```bash
tloop launch [project-path] [options]
```

## Parameters

| Parameter | Type | Description |
|-----------|------|-------------|
| `project-path` | string | Optional. Use only when the target Tuanjie project is not in the current directory. |
| `-r, --restart` | flag | Quit running Tuanjie and restart |
| `-q, --quit` | flag | Quit an existing Tuanjie process for the project without launching |
| `--batch` | flag | Start or reuse a windowless Editor with graphics enabled. To replace a running GUI Editor, add `--restart` after saving your work. |
| `--editor-version <version>` | string | Use this Tuanjie Editor version instead of ProjectVersion.txt |
| `--editor-path <path>` | string | Use an explicit Editor executable instead of automatic discovery; cannot be combined with --editor-version |
| `-p, --platform <P>` | string | Build target (e.g., StandaloneOSX, Android, iOS) |
| `--log-file <path>` | string | Write this Editor's log to `<path>` instead of the log every Editor shares. A relative path starts from the current directory |
| `--max-depth <N>` | number | Search depth when project-path is omitted (default: 3, -1 for unlimited) |

## Output

May print status/progress lines before the final JSON payload, such as project path, detected Tuanjie version, or readiness wait messages.

The final JSON payload includes:

- `Success`: whether the command completed
- `Ready`: whether Tuanjie CLI Loop is ready for commands
- `ServerReady`: whether the Tuanjie CLI Loop server accepted requests
- `ProjectIpcReady`: whether the project IPC path accepted tool requests
- `AlreadyRunning`: whether an existing Tuanjie process was reused
- `Launched`: whether this command launched a Tuanjie process
- `Restarted`: whether this command stopped an existing process and launched a new one
- `Quit`: whether this command stopped Tuanjie without launching a new process
- `PreviousProcessId`: process ID stopped by restart or quit, when available
- `StopMethod`: how restart or quit stopped that process, omitted when there was none — `Quit` when Tuanjie exited on request, `ForceKill` when it had to be killed
- `CurrentProcessId`: current Tuanjie process ID, when available
- `SafeModePromptIgnored`: `true` when launch pressed Ignore on Tuanjie's "Enter Safe Mode?" prompt; omitted otherwise
- `OlderPackageProtocol`: `true` when the dispatcher speaks a newer IPC protocol than the project's package, so launch confirmed only that the Editor answers; omitted otherwise
- `ProjectRoot`: resolved project root
- `Message`: readiness summary

## When not to use

A single failed, cancelled, or busy command (e.g. right after a domain reload) is not a reason
to launch — retry the command instead. Running launch while the Editor is up brings the Tuanjie
window to the foreground, which disrupts the user. Reach for launch only when Tuanjie is not
running, still does not respond after retries, or a `tloop compile` result's `Warning` recommends
`tloop launch -r` because domain reloads have slowed down. That restart discards unsaved scene
changes, so ask the user before running it.

## Notes

- Automatically finds the Tuanjie version recorded in `ProjectSettings/ProjectVersion.txt`, checking Tuanjie Hub's registered installs and default directories
- Custom installs registered in Hub are discovered automatically; use `--editor-path` only for an executable outside those locations
- If a GUI Editor is already running, focuses the existing window and verifies tool readiness
- `--restart` and `--quit` ask Tuanjie to quit first: it saves its window layout and discards unsaved scene changes without a save dialog. Tuanjie is force-killed instead, losing the layout, when it cannot take the request (frozen, or a package that predates it) or does not exit within 30 seconds
- If process scan is blocked (e.g. sandboxed `ps`), plain launch falls back to IPC probing; `--restart`, `--quit`, `--log-file`, and `--batch` still fail because they need the process scan
- Every Editor this command starts carries `-launchedByTloop` in its command line, which tells it apart in a process list from one started by Tuanjie Hub or by hand. Tuanjie ignores the argument, and drops it together with `--log-file` when it relaunches itself (a setting that asks for an Editor restart), so a missing mark does not prove the Editor never came from this command. `-ignorecompilererrors` appears beside the mark on a batch Editor, and without it on an Editor started by an older dispatcher
- `--editor-version` and `--editor-path` only affect new processes; use either with `--restart` to replace an already-running Editor
- `--batch` starts Tuanjie with `-batchmode` and keeps graphics enabled. It also passes `-ignorecompilererrors`, because a batch Editor otherwise exits at startup when scripts do not compile; run `tloop compile` to list the errors. Only an Editor that launch started is recognized as the project's batch Editor; a `-batchmode` run started by other means is not listed. A batch Editor has no window, so launch does not bring it forward at startup. A running batch Editor is reused: plain `tloop launch` then says in `Message` that it runs in batch mode, and `tloop launch --restart` replaces it with a GUI Editor. `tloop focus-window` fails on a batch Editor. Game View captures still work without a window: `screenshot` (rendering mode) and `record-video` draw the Game cameras offscreen at 640x480. Window captures (`--window-name`, or `auto` outside Play Mode) and window recordings need that window open. For a larger image, run `tloop game-view-mode --to GameView` once (`tloop set-game-view-size` also opens one): it opens a visible Game window, and captures then use its size. On Windows, tloop supplies a virtual keyboard and mouse at batch startup when either device is missing.
- Without `--log-file`, every Editor on the machine uses the same log: each start renames it to `Editor-prev.log` and deletes the older one. Starting one Editor moves another running Editor's log away from `Editor.log`, and the next start deletes it. When several Editors run at once, pass `--log-file` on every launch
- `--log-file` only affects new Tuanjie processes; use it with `--restart` to replace an already-running Editor. A start overwrites that file and keeps no previous copy, so read it first after a crash. The step other commands print after an abnormal exit, which names this Editor's log, only looks at the shared log: it does not know this path, and can name an older log of the same project
- The command waits until Tuanjie finishes startup and the CLI can connect before returning
- If a modal dialog holds Tuanjie while launch waits (such as a package prompt while a project opens), launch stops within a few seconds with `BLOCKED_BY_DIALOG` instead of waiting out its timeout; the Editor keeps running. Read `Details.Dialogs`, answer it as `NextActions` say, then run `tloop launch` again. macOS and Windows only
- When Tuanjie offers Safe Mode because the project has compile errors, launch presses Ignore on that prompt itself (macOS and Windows), keeps waiting, and returns `SafeModePromptIgnored: true`; if launch still stops with `BLOCKED_BY_DIALOG` or `UNITY_STARTUP_TIMEOUT`, the error's `Details` carries it instead. The compile errors remain: run `tloop compile` to list them. Any other dialog still stops launch as above
