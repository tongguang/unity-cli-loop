# Tuanjie CLI Loop (`tloop`)

This branch targets Tuanjie only. The CLI discovers the Editor automatically from
`ProjectSettings/ProjectVersion.txt`, using a version such as `2022.3.62t15`.
It does not launch a Unity Editor or substitute a different release when the
requested Tuanjie version is missing.

The command is `tloop`. It installs alongside the original `uloop` used by Unity
projects. This branch does not install an `uloop` alias, read its environment
variables, reuse its cache, or migrate its installed skills.

| Surface | Tuanjie identity |
| --- | --- |
| Dispatcher / project runner | `tloop` / `tloop-project-runner` |
| Windows install directory | `%LOCALAPPDATA%\Programs\tloop\bin` |
| macOS / Linux command | `~/.local/bin/tloop` |
| Environment variables | `TLOOP_*` |
| Download cache | `tloop` under the platform cache directory |
| Project state / outputs / pin | `.tloop/` |
| Offline compiler state | `Library/tloop/` |
| Windows IPC | `\\.\pipe\tloop-TuanjieCliLoop-<project hash>` |
| macOS / Linux IPC | `/tmp/tloop-<uid>/TuanjieCliLoop-<project hash>.sock` |
| Installed skills | `tloop-*` |
| Optional skill group directory | `tuanjie-cli-loop/` |
| UPM package | `io.github.tongguang.tloop` |
| Releases and update source | `tongguang/unity-cli-loop` |

There is no TCP listener or starting port to configure. Both transports derive
their endpoint from the canonical project path, with a separate Tuanjie prefix.
Installing, updating, or uninstalling `tloop` must leave the original `uloop`
command, PATH block, caches, skills, and project state intact.

Skill names, descriptions, command examples, references, and the generated tool
catalog come from the package sources. The package's Editor installer and the CLI
use those same sources. `tloop skills install --global` installs the Tuanjie skills
with their own names; it does not replace `uloop-*` skills.

Builds write `dist/<platform>/tloop` and `tloop-project-runner` (with `.exe` on
Windows). Use these local binaries until this fork has published its own release.
Release automation owns the versions and signed pin manifests; existing upstream
archive hashes are not relabeled by hand. A missing Tuanjie release is an error,
not permission to download the original Unity CLI.

## GitHub packaging and first release

Native CLI packaging does not require an installed Editor. The existing Go build
jobs produce `tloop-dispatcher-<platform>` archives containing `tloop`, and
`tloop-project-runner-<platform>` archives containing `tloop-project-runner`.
Windows archives contain the corresponding `.exe` files. Installer assets,
checksums, release asset verification, and attestation policy use the fork's
repository identity. Project runner tags use `tloop-project-runner-v<version>`;
dispatcher tags remain `dispatcher-v<version>` within this repository.

The package release creates an ordinary UPM tarball from the complete package
tree without launching Unity or Tuanjie or using Unity Cloud signing. Its asset is
`io.github.tongguang.tloop-<version>.tgz`, including the source skills. Existing
workflow filenames and the `unity-package` release component are automation
identifiers and do not select an Editor.

Use the explicit [Release workflow](releasing.md) to publish native assets and
stamp their verified hashes into a later package commit. It uses the ordinary
workflow token and requires no GitHub App, approval environment, or cloud secrets.
Do not reuse upstream archives or manually relabel their pin entries.

Homebrew and winget publication are not configured. This branch does not publish
to OpenUPM; `tloop package install` uses the fork's Git URL, following `main` by
default or a release tag with `--version`.

No CI job starts a Unity or Tuanjie Editor. The inherited GameCI jobs tested
Unity and ran only when a `UNITY_LICENSE` secret was set, which this fork never
had, so they were removed. The unified `CI` workflow retains the five Editor-free
.NET unit test projects. A Tuanjie CI job would need a machine with an
installed and activated Tuanjie Editor, which GitHub-hosted runners do not
provide. Use the [local Tuanjie check](#local-tuanjie-check) instead.

## Editor discovery and local validation

Tuanjie also writes a product version such as `m_TuanjieEditorVersion: 1.10.3`.
Discovery uses `m_EditorVersion` (`2022.3.62t15` in that example), which matches the
installed Editor directory. Use that value when passing `--editor-version`.

Discovery checks `TuanjieHub/editors-v2.json` under the user's configuration
directory, then Tuanjie's default Hub install directories. Manually located Editors
registered in Hub work without additional options. Both `launch` and `compile-check`
use this discovery.

```sh
tloop launch
tloop compile-check
```

For installations outside these locations, pass the executable explicitly:

```powershell
tloop launch --editor-path 'D:\Engines\Tuanjie\Editor\Tuanjie.exe'
tloop compile-check --editor-path 'D:\Engines\Tuanjie\Editor\Tuanjie.exe'
```

`--editor-version` selects a different release through automatic discovery.
`--editor-path` selects an executable directly and bypasses project version lookup.
The two options are mutually exclusive. Replacing an already running Editor requires
`launch --restart`.

Process discovery recognizes `Tuanjie.exe` on Windows, `Tuanjie.app` on macOS,
and the `Tuanjie` executable on Linux. A batch Editor with `-launchedByTloop`
belongs to tloop. Other batch Editors can answer project commands if their
server is ready, but `launch` refuses to reuse, restart or quit them. This
protects running builds and test jobs. Asset import workers remain excluded.

`tloop launch --batch` passes `-ignorecompilererrors` and normally keeps graphics
enabled. On Linux with an unset or blank `DISPLAY`, it adds `-nographics`.
Both launch and reuse report `NoGraphics: true` for that process. To render,
set `DISPLAY` to an X display such as Xvfb and restart the batch Editor.
With graphics enabled, `tloop set-game-view-size` can change the windowless
resolution for the session without adding a user-wide size entry.
Plain launch reuses a batch Editor and reports how to switch back to the GUI.
Save any work before switching modes with `--restart`. Batch Editors do not need
focus for rendering. See [batch capture limits](../Packages/src/Editor/FirstPartyTools/Screenshot/Skill/references/batch-editor.md).

Crash diagnostics search Tuanjie's default Editor logs and check that a log
belongs to the requested project before using it. Tuanjie uses
`%LOCALAPPDATA%\Tuanjie\Editor\Editor.log` on Windows,
`~/Library/Logs/Tuanjie/Editor.log` on macOS, and
`~/.config/tuanjie/Editor.log` on Linux, as documented in the
[Tuanjie manual](https://docs.unity.cn/cn/tuanjiemanual/Manual/LogFiles.html).

Assembly and extension API names retain their existing spellings. The internal
JSON-RPC metadata key `uloop` also stays unchanged, so this branding change does
not require a new protocol version. Tuanjie still exposes `UnityEngine` and
`UnityEditor` APIs. Bundled compiler discovery already probes the Editor's actual
`Data` or `Contents` layout instead of depending on the executable's name.

The project's recorded Editor version must name a Tuanjie installation. A project
last saved by Unity must first be opened and saved in Tuanjie; `--editor-version`
or `--editor-path` can also select a Tuanjie Editor explicitly.

This repository's own development project uses Tuanjie 1.9.1 (`2022.3.62t9`).
Opening it in that Editor raised Input System to the Editor-bundled `1.14.4-t1`
and the Universal Render Pipeline to the built-in `14.2.0-t1`, and switched the
default registry to `packages.tuanjie.cn`.

These discovery changes do not establish compatibility with every Tuanjie release.
Tools using private Editor APIs, the bundled compiler, or hot reload still need
validation against the intended Editor version. Do not rewrite Unity version defines
or assembly names solely because they contain `Unity`.

Local validation on Windows imported this package into a separate project with
Tuanjie 1.10.3 (`2022.3.62t15`) and loaded all 50 package assemblies successfully.
With the headless Editor running, `status` reported `Ready`, `get-hierarchy`
succeeded, and `get-logs --log-type Error` returned no errors. `compile-check --all`
automatically found Tuanjie's bundled compiler and compiled 52 project assemblies
with zero errors and warnings.

After the `tloop` rename, the new Windows named pipe returned `Ready` and served a
hierarchy request. The old `uloop` binary could not connect to that same project,
confirming transport isolation. Tuanjie's batch Test Runner passed all 90 scoped
tests for endpoint contracts, CLI installers, pin synchronization, skill roots,
frontmatter parsing, line endings, and rejection of original `uloop-*` skill sources
and installed directories. The final `tloop compile-check --all` compiled 57
assemblies with zero errors and warnings, including the isolated test assemblies.
The CLI generated 22 skills for each of the repository's `.agents` and `.claude`
targets from the renamed sources.

In a headless Editor, the CLI compile wait currently excludes the batch process
from its process scan and can report `UNITY_NOT_RUNNING` across a domain reload
while the Editor is still alive. The scoped tests therefore used the batch Test
Runner directly. This does not establish graphical compile or startup behavior.

The existing POSIX manifest CR rejection test fails under this host's Git Bash
both before and after these changes. Native Windows pin-resolution tests passed;
the Bash text-mode difference remains outside this rename.

Graphical Editor startup did not reach CLI readiness during this session; a later
desktop session verified it (see below). The successful headless checks do not
establish that graphical startup completed.

That project used Input System 1.7.0: the Tuanjie package registry did not provide
the development project's Input System 1.14.2. Package versions in an existing
project still need to be available from its configured registry.

With Tuanjie 1.9.1 the development project opened from Tuanjie Hub reached
`Ready` in the graphical Editor, and the released dispatcher `3.14.1` compiled it
with zero errors and warnings. A scoped EditMode run of the third-party migration,
pause-point, transform-worker, and hot-reload package-source tests passed 957 of
958 tests with one skipped and none failed. The pause-point tests need Debug code
optimization; in an Editor running in Release, run
`tloop set-code-optimization debug` before them.

A later graphical-Editor session with Tuanjie 1.9.1 on Windows exercised the
runtime tools with a dispatcher built from this checkout. `launch` started the
Editor and returned once it was ready; run again, it reported `AlreadyRunning`.
`launch -r` asked the Editor to quit (`StopMethod: Quit`) and was ready again
after 49 seconds. `compile` returned zero errors and warnings after the domain
reload that its C# changes caused. `control-play-mode` started and stopped Play
Mode. In Play Mode, `screenshot --capture-mode rendering` captured the 1080x1920
Game View, and `record-video --seconds 3` recorded 96 frames of the
HotReloadSpinningImage harness, 95 of them different from the previous frame.
`scripts/regression-harness-hot-reload.sh` passed: the patched method body
changed the logged marker, and `--revert-all` restored it. On the
KeyStateAfterPauseInterruption harness, a file:line
`enable-pause-point --await --trigger "simulate-keyboard --action Press --key Space --duration 5"`
hit after 1.9 seconds and captured `isHeld = True`, with Debug code
optimization. `scripts/check-tuanjie.ps1` passed.

The development project enters Play Mode with Domain Reload disabled, so that
session did not exercise a Play-entry domain reload. `focus-window` failed
because Windows refused the foreground change for a caller that was not in the
foreground itself (foreground lock); click the Editor window or its taskbar icon
instead. When `launch` runs from a shell that ends every child process as a
command returns, the Editor it started exits with that command. That comes from
the calling environment: an Editor launched from a detached job kept running.

The historical release-please config uses the upstream import commit as
`bootstrap-sha`, so its first release notes contain this fork's changes rather
than replaying the full upstream history. Version fields are still generated by
release-please. Current explicit releases are described in [Releasing](releasing.md).

The first published fork-native releases are dispatcher `3.14.0` and project
runner `3.13.0`. The package requires dispatcher `3.14.0`, because earlier
dispatcher versions belong to the upstream CLI and are not published under this
fork's identity. The pin's archive digests were generated from the published
dispatcher's verified attestations. The public Windows dispatcher archive passed
the product's own offline attestation verifier and returned `3.14.0` when run
from an isolated extraction directory; both tagged installer scripts were reachable.

On this Windows host, GitHub CLI 2.97.0 reported `verifying with issuer
"sigstore.dev"` without details when checking the public archive. The product's
embedded verifier succeeded against that same downloaded bundle and tag commit;
the publisher's GitHub-hosted Linux verification also succeeded.

## Local Tuanjie check

### Affected tests and Editor diagnostics

The import through `f2f9119e6` includes upstream #3904 through #3912.
`tloop run-tests --affected --list-only` previews the test classes reached
from changed files. Add `--since origin/main` to include branch commits.
Dynamic dependencies can escape detection. Review the list and use scoped
filters for the local release check below.

Object searches and hierarchy nodes follow the upstream C# signatures.
`FindGameObjectsAdvanced` returns a result with `Matches`, and
`FindSelectedGameObjects` returns a selection with `Found`. Read `ActiveSelf`
for the object's switch and `ActiveInHierarchy` for its effective state.
The fork keeps the handling of unregistered dependencies and protocol 5. The
project runner also matches file references that differ in case and use
Windows separators. Upstream release metadata and the Unity CLI comparison
are excluded.

On Windows with Tuanjie 1.9.1 in batch mode, compilation reported zero
errors and warnings. All 538 EditMode tests in 23 scoped classes passed.
The preview against `e08004556` included all 18 changed test classes.
Live checks rejected a missing log search text and layer 32, and suggested
`UnityEngine.Transform` for a misspelled component.

### Direct dependencies resolved without registration

On Windows with Tuanjie 1.9.1 targeting Android, an isolated project using
`com.qq.weixin.minigame` 0.1.21 (Git revision `3d141a9620`) listed 16 packages
without errors and registered 15. The SDK was the only difference. Adding a
blank line to the manifest triggered package resolution in 3.31.0 and blocked
both compile and the compile before tests. The blank line changed the file
fingerprint without changing any dependency.

The fix remembers direct dependencies already unregistered when the Editor
first loads tloop. A matching locked Git revision or registry version and
source, successful resolution and an existing package manifest now let
compilation proceed with a warning. This does not assume why the Editor left
the SDK unregistered. In the Android project a missing local dependency still
blocked compilation and an intentional C# error still reported its file and
line. After restoring the script, the Android target assertion passed.

The import through `215c8da0e` adds Play Mode profiling down to a source
line, incremental Console reads, Prefab asset inspection and test discovery
by category. Dynamic code supports type declarations, structured results and
Edit Mode undo. A custom tool can be one attributed static method. Commands
wait for the running command, and compilation refreshes packages edited on
disk and reports forced builds. Launch can diagnose an early exit or a
missing tloop server. The fork keeps Tuanjie discovery, the explicit
`--editor-path` option, its own package identity and IPC protocol 5. Unity
Hub install links, input replay and upstream release metadata are excluded.

Callers that deserialize `execute-dynamic-code` should accept JSON values
in `Result` as well as strings. For `get-logs`, use the returned `Next`
value with `--after`. The original `LogEntry` and `GetLogsResponse`
constructors remain available.

On Windows with Tuanjie 1.9.1 in batch mode, all 1,988 scoped EditMode
and 56 PlayMode tests passed. Both ordinary and forced compilation reported
zero errors and warnings. A two-second profile captured 120 frames, and
line timing measured 121 calls of `SpinningImageRotator.Update`. A snippet
returned a nested JSON array and the next Console read found only the new
marker. An intentionally failing undoable snippet left no new object or
dirty scene. The CLI read a two-node Prefab, called the static method
sample and listed five tests without running them. GUI, macOS and Linux
Editors were not exercised live.

The import through `4500f4a54` adds screenshot triggers, delays, file names
and frame timing, recording before a trigger, and padding for odd video
dimensions. `game-view-mode --to None` closes the view. A batch Editor keeps
the requested size when the first camera appears and rests between idle
updates. Launch and status report compile errors and stalled startup.
Pause points can filter by object name and return counts or a history file.
Consecutive identical logs share one entry with a count, and repeated stack
traces refer to the first copy. The original three-argument `LogEntry`
constructor still creates one occurrence.

On Windows with Tuanjie 1.9.1 in batch mode, compilation reported zero
errors and warnings. All 420 scoped EditMode tests passed with Debug code
optimization, and all 83 scoped PlayMode tests passed. A triggered screenshot
captured the expected green frame at 853x481. With a 0.45 s lead, the video
showed green before the trigger and blue afterwards. FFmpeg decoded all
46 H.264 frames at 854x482 with no skipped captures. Closing the Game view
restored 853x481 and resetting restored 640x480. Five log messages became
two entries with counts of two and three and one shared stack trace.
A trace filtered by `this.name` counted three of four calls, skipped the
other object and saved only the three matching hits in its history file.
GUI, macOS and Linux Editors were not exercised live.

The import through `2ef564b40` adds Play Mode audio (#3828) and per-frame
values (#3838) to `record-video`. It fixes canceled key releases (#3825),
drag-only click feedback and offscreen annotations (#3826), and a batch
Game view opening when a script clears an absent pause (#3833). uGUI
clicks report disabled or covered controls (#3832). Path searches explain
inactive objects and filtering (#3835). That version kept the original
`FindGameObjectsAdvanced` array return type and the `IsActive` field.
The import through `f2f9119e6` removes both in favor of the upstream API.
The audio module is enabled in the development project and remains optional
for package users.

On Windows with Tuanjie 1.9.1 in batch mode, compilation had zero errors
and warnings. All 495 scoped EditMode and 154 PlayMode cases passed.
A recording with both options produced 62 H.264 frames with no skips,
two values on every frame, and non-silent 48 kHz stereo AAC. FFmpeg
decoded both streams and the video retained its colour metadata.
A live path search distinguished a missing child from one under an
inactive parent. The latter returned `IsActive` and `ActiveSelf` as true
and `ActiveInHierarchy` as false with `--include-inactive`. GUI, macOS
and Linux Editors were not exercised in this check.

The import through `62bfb8e4e` brings windowless batch sizing (#3809),
Console error classification (#3813), offscreen rendering during repaint
(#3814), Windows GUI sizing without a Game view (#3815), and click points
that account for both uGUI and UI Toolkit (#3816). It also includes Linux
launch without an X display (#3819) and the corresponding window and size
guards (#3823). The fork keeps its own launch marker, session keys and release
metadata. Unity-only CI, V2 launch and disabled input replay paths are excluded.

On Windows with Tuanjie 1.9.1, compilation had zero errors and warnings.
All 357 scoped EditMode and 88 PlayMode cases passed. With no Game view,
a batch Editor switched from 640x480 to 1280x720. Clicking the annotated
button at (1024, 576) changed the camera background from red to green in
the screenshots and recording. The recording encoded 61 frames with no
skips. Reset restored 640x480 and removed no size entries. The Console
reported no errors. Linux display selection and reuse were tested with Go
fixtures. GUI, macOS and Linux Editor behavior was not exercised live.

The import through `649ffe210` adds missing virtual input devices on Windows
batch startup (#3788), keeps resume from opening a Game View (#3790), and
waits for Debug recompilation (#3794). It also narrows focus warnings (#3797),
keeps CLI-started play running in the background across domain reloads (#3800),
restores focus on macOS (#3801), measures recording speed before requesting
focus (#3799), lets interrupted commands clean up (#3802), and selects a
covered Game tab before capture (#3806). The regression scripts share a
development binary resolver from #3791. The Unity Linux container workflow
and disabled input recording and replay paths remain excluded.

On Windows with Tuanjie 1.9.1, switching from Release to Debug completed
with the Editor ready for the next command. Compilation had zero errors and
warnings. All 486 scoped EditMode cases, the PlayMode pause/resume test and
the three keyboard interruption scenarios passed. With domain reload enabled
and Run In Background initially off, the CLI enabled background play and
restored the original setting on stop. An injected click turned the camera
background from red to green in 640x480 screenshots and a recording with
41 captured frames and no skips. Ctrl+C stopped a separate 35-second recording
after 12.3 seconds and the resulting H.264 file decoded successfully. The tab
test used a dock area without a window. Desktop focus switching and the macOS
and Linux Editors were not exercised live.

The import through `6bacea2f7` queues simulated key and mouse releases for the
first gameplay input update after a pause (#3774). Closing the last Play Mode
view restores the windowless size in a Windows batch Editor and in macOS and
Linux Editors (#3777, #3779, #3780). In a batch Editor with graphics enabled,
`set-game-view-size --reset` now closes a Game View it opened on Windows too.
The capture changes cover macOS and Linux without a Game View (#3782),
OpenGL orientation (#3785), and synchronous shader compilation during
offscreen rendering (#3786). The demo controller restores the previous frame
rate (#3775). Replay tests remain disabled and the Unity container job
(#3784) is excluded.

On Windows with Tuanjie 1.9.1 and Direct3D 11, the upstream shader tests
initially crashed the batch Editor by calling the camera bridge without a
host window. They now use the same offscreen render path as captures, which
prepares the hidden host. Compilation reported zero errors and warnings.
All 168 scoped EditMode cases and 78 PlayMode cases passed. With a virtual
keyboard, the pause-interruption harness passed all three scenarios.
Closing the Game View during play restored the camera from 625x499 to
640x480. Both the screenshot and the recording showed the red marker above
the green one before and after closing the view. OpenGL and the macOS and
Linux Editors were not exercised live.

The import through `2518798e3` adds guidance to `tloop status` and BUSY
responses when a compile needs Play Mode to end (#3767). Missing windows in
batch mode now come with capture and recording instructions (#3769). On macOS
and Linux with graphics enabled, closing the last Game View restores the
windowless size (#3768), and `set-game-view-size --reset` closes only a window
opened by the size command (#3771). Windows keeps its hidden render host and
leaves the Game View open on reset. The retired replay-input skill stays out.

On Windows, the Tuanjie 1.9.1 batch Editor compiled with zero errors and
warnings. Across 20 EditMode classes, 147 cases passed and six platform-specific
cases were skipped. The new PlayMode size test also skipped on Windows. Live
requests for missing Game and Inspector windows returned the expected
`tloop` instructions. The macOS and Linux Editor paths were not run live.

The import through `2d51440e8` (#3764) lets `tloop control-play-mode --action Stop`
end Play Mode when the Editor holds a pending compile until playback ends.
`tloop compile` reports `COMPILE_BLOCKED_BY_PLAY_MODE` immediately. If the Debug
switch for a pause point triggered the compile, the project runner directs the
caller back to `tloop enable-pause-point` after stopping. The development project
does not use UniMutation, so its upstream update (#3763) is excluded.

On Windows with Tuanjie 1.9.1 in batch mode, compilation reported zero errors
and warnings. All 133 tests across ten EditMode classes passed. The Editor
started a Debug recompile immediately and correctly rejected Stop while it ran.
To exercise the pending case, the probe selected Recompile After Finished Playing
and temporarily locked assembly reloads. The CLI returned the refusal in 161 ms,
Stop succeeded, and the queued compile completed after the probe released the
lock on Play Mode exit. The original preference was restored and the Editor
returned to Ready with no Console errors.

The import through `b409a9d5f` includes batch launch and offscreen Game View
capture (#3749), Windows render and startup fixes (#3754), camera size resets
after a Game window closes (#3758 and #3760), and the screenshot overlay test
correction (#3761). The fork retains its Editor discovery, launch marker,
protocol version 5, package identity and release workflow. The upstream V2 CLI
paths and game-ci workflow pin are excluded. When a process scan fails, IPC
alone cannot identify the Editor mode, so `--batch` reports the scan failure.

On Windows with Tuanjie 1.9.1 and Direct3D 11, the batch Editor compiled with
zero errors and warnings. The 21 scoped EditMode classes had 247 passes and
four platform skips for the macOS/Linux display bridge. Both plain launch and
batch launch reused the same process. The focus command refused a batch Editor.
A 640x480 screenshot included a Screen Space Overlay image, and a recording
captured its movement. Opening and closing a Game window left the camera at
1194x660 until the next screenshot restored 640x480. No Console errors appeared.
In a separate project with this local package, a batch Editor started with an
intentional script error. `tloop compile` reported CS1029 at the expected file
and line, then compiled cleanly in the same process after the script was fixed.
The macOS and Linux Editor paths were not exercised live.

The December 2026 upstream import through `5a6120916` includes hot-reload
reference-path deduplication (#3736), snapshot scanning and MVID allocation
improvements (#3745), targeted compiled-type PDB reads (#3746), and pause-point
method filtering by source file (#3743). It also imports the cached compilation
assembly test helpers (#3735), migration-test corrections (#3730), and redundant
pause-point test removals (#3727 and #3737).

Go builds use 1.27.5 with the updated x/net, x/crypto and x/sys dependencies
(#3740, #3732 and #3733). CodeQL 4.39.5 and its 2.27.6 SARIF guard (#3660)
are integrated into the fork's unified CI. Tuanjie identities, protocol version
5, independent release metadata, package dependencies and explicit release
workflow are preserved. UniMutation updates, Unity-only CI changes, the Unity
6.7 unsafe-code conditional and upstream README comparisons are excluded.

On Windows with Tuanjie 1.9.1 in Debug optimization, compilation reported zero
errors and warnings. The scoped EditMode runs covered 1,656 distinct cases with
none skipped. Three existing snapshot tests initially exceeded Mono's legacy
Windows path limit (272-279 characters); their temporary-root prefix was shortened
without changing production paths. The complete snapshot class and nine classes
using the changed shared test helpers then passed all 197 cases. New regressions
cover both path separators for snapshot filenames and changed-sibling detection.
C# complexity, file length, asmdef reference policy and Actions security checks
also passed.

The November 2026 upstream dialog and hot-reload import was verified on Windows
with Tuanjie 1.9.1 (`2022.3.62t9`). Compilation reported zero errors and warnings.
The 34 affected EditMode test classes covered 997 cases: 972 passed initially;
the remaining 25 required Debug optimization and all passed after switching the
current session to Debug. The Go CLI checks and all four platform builds passed.

The subsequent explicit interface property accessor import (upstream #3535) was
verified on the same Tuanjie version on Windows, with Debug optimization.
`scripts/check-tuanjie.ps1` compiled with zero errors and warnings and passed all
442 cases across eight affected EditMode test classes, with none skipped. These
covered explicit interface getter/setter apply and revert, compiled accessor name
matching, getter signature changes, retained declarations, added properties,
indexer regressions, and skip-reason text. Skill size, generated tool catalog,
file length, and C# complexity checks also passed.

The implicit-call guard import (upstream #3532) was verified on Tuanjie 1.9.1
on Windows, with Debug optimization. `scripts/check-tuanjie.ps1` compiled with
zero errors and warnings and passed all 265 scoped EditMode cases, with none
skipped. Coverage included compiler-generated calls in closures and async bodies,
members declared in files outside the reload, public-call controls, apply/revert,
existing accessor and internal-member regressions, and skip-reason text. The
imported async tests fail explicitly on unexpected cancellation. Skill size,
generated tool catalog, file length, and C# complexity checks also passed.

A live `EditorUtility.DisplayDialog` smoke check preserved Chinese message text
and button labels. `get-dialogs` listed it, `status` reported `BlockedByDialog`,
and `get-hierarchy` was refused with `CommandNotRun: true`. The running snippet
was reported as already started with `SafeToRetry: false`. Pressing the Chinese
button label through `press-dialog-button` closed the prompt and restored `Ready`.
This uses Win32 inspection: Tuanjie 1.9.1 does not expose Unity 6000.7 dialog events.
It does not establish live macOS or Linux Editor behavior.

The next upstream import includes init accessor bodies (#3536), internal extension
method calls from closures and async bodies (#3539), startup Safe Mode prompt
handling (#3551), and project discovery below a repository root (#3552). It keeps
Tuanjie's Editor discovery, explicit `--editor-path`, package identity, and release
metadata. The new async EditMode tests explicitly fail on unexpected cancellation.
On Windows with Tuanjie 1.9.1 in Debug optimization, `scripts/check-tuanjie.ps1`
compiled with zero errors and warnings and passed all 512 cases in 12 affected
EditMode test classes, with none skipped. These cover init accessor apply/revert,
public-class internal extension calls, existing indexers and implicit calls,
transform-worker binding, and skip-reason text.
Safe Mode handling matches the English `Enter Safe Mode?` title and its three
button labels exactly; a translated or different prompt still requires an answer
through the normal dialog flow. The launch tests simulate the prompt and do not
establish live localized Safe Mode behavior.

The dispatcher self-update and older-package launch import (upstream #3557 and
#3558) retains the Tuanjie update repository, installer paths, and release metadata.
Periodic updates and version holds use only `TLOOP_*` settings and the Tuanjie
config directory. Go regressions cover update throttling, concurrent installer
locks, version holds, required-update floors, older-protocol launch responses,
and config paths on Windows, macOS, and Linux, including rejection of the
original CLI config override. On Windows with Tuanjie 1.9.1, the rebuilt
dispatcher launched this project successfully. `scripts/check-tuanjie.ps1`
compiled with zero errors and warnings and passed all 21 `CliVersionComparerTests`
cases with none skipped. No C# implementation or IPC protocol version changed.
The older-package protocol response is covered by simulated IPC tests, not a
live installation of an older package.

The unknown-command import (upstream #3561) reports misspelled commands outside
a project as `UNKNOWN_COMMAND`, with suggestions and Tuanjie-specific guidance.
It retains the fork's versions and pins for the explicit Release workflow.
The full Go CLI checks and all four platform builds passed. On Windows with
Tuanjie 1.9.1, `scripts/check-tuanjie.ps1` compiled with zero errors and warnings
and passed all 21 `CliVersionComparerTests` cases with none skipped. The rebuilt
Windows dispatcher reported `UNKNOWN_COMMAND` and suggested `update` for both
`tloop upadte` and `tloop upadte --help` outside a project; the valid `get-logs`
command still reported `PROJECT_NOT_FOUND`. The file-length check also passed.

The hot-reload import from upstream #3564, #3565, #3566, #3568, and #3575
skips individual members that require unsafe code and detects inaccessible
implicit calls in lambdas and async bodies, including calls involving types
declared in a file omitted from the reload. It also distinguishes the public
Span and Memory types from internal copies in referenced assemblies. On
Windows with Tuanjie 1.9.1 in Debug optimization, `scripts/check-tuanjie.ps1`
compiled with zero errors and warnings. All 572 EditMode cases in the 12
affected test classes passed, including patch, skip, and revert checks.

The import through upstream 3.36.0 (#3579 through #3619) brings the hot-reload
binding fixes, compile fast path, background tool cache write, and domain reload
timing to Tuanjie. On Windows with Tuanjie 1.9.1 in Debug optimization, the
43 affected EditMode classes passed all 1,187 distinct cases across scoped runs,
with none skipped. A live compile after a script edit reported zero errors and
warnings and a 3.97-second domain reload. The next compile reported that it
skipped the reload and returned a null `DomainReloadSeconds`.

The import through upstream `111c59af` (hot-reload fixes #3620, #3622, #3623,
#3626, and #3629, plus the dispatcher terminal dependency update #3563) retains
Tuanjie identities and the explicit release workflow. On Windows with Tuanjie
1.9.1 in Debug optimization, `scripts/check-tuanjie.ps1` compiled with zero
errors and warnings and passed all 547 cases across the nine affected EditMode
test classes, with none skipped. Coverage includes added generic calls, ref
extension calls in closures and async bodies, field references across awaits,
explicit implementations of internal interfaces from omitted files, keyword
namespace and nested type names, hidden overload selection, and apply/revert.
Newly imported async tests fail explicitly on unexpected cancellation. The full Go CLI checks and all four platform builds passed. Skill
size, generated tool catalog, file length, and C# complexity checks passed.
The upstream release-PR checks change (#3621) is excluded because this fork
publishes through the explicit Release workflow.

The import through upstream `677e03d3` includes Safe Mode prompt latency (#3634),
the Sigstore dependency update (#3641), and hot-reload fixes for same-name
extension calls (#3643), renamed generic parameters (#3644), non-public extension
class binding (#3652), partial-type extension calls (#3655), and private protected
base members (#3656). It also includes the compiler-independent test fixtures
and assertions from #3647 and #3651. Tuanjie identities, protocol version 5,
independent release metadata, and the explicit Release workflow are preserved.
The upstream Unity 6 EditMode CI sharding (#3657) does not apply to this fork.
Imported async tests fail explicitly on unexpected cancellation. Safe Mode
handling still requires the exact English title and button set; simulated dialog
tests do not establish live localized Safe Mode behavior.

On Windows with Tuanjie 1.9.1 in Debug optimization, compilation reported zero
errors and warnings. All 481 cases across 13 scoped EditMode classes passed:
477 in the initial run and the remaining four after adapting two assertions to
the existing Tuanjie diagnostic wording. No cases were skipped. The full Go CLI
checks and all four platform builds passed, as did skill size, generated tool
catalog, asmdef reference policy, file length, and C# complexity checks.

The import through upstream `e421f63d` includes the focus-return Scene handling
fix (#3665). Returning focus or leaving Play Mode no longer saves, recreates,
or reloads Scene and Prefab files through the package. Native external-change
dialogs handle conflicts; explicit compile and hot-reload refresh still check
Scene fingerprints. Windows and macOS can inspect and answer those dialogs;
Tuanjie 1.9.1 on Linux still requires manual dialog handling. The upstream Unity
2022.3 CI sharding (#3664) is excluded, and fork release metadata is preserved.

On Windows with Tuanjie 1.9.1, `scripts/check-tuanjie.ps1` compiled with zero
errors and warnings and passed all 67 cases in six scoped EditMode classes,
with none skipped. These cover Scene conflict resolution, snapshot restoration
and pruning, file fingerprints, compile orchestration, hot-reload Auto Refresh,
and CLI version comparison. C# complexity, file length, and asmdef policy checks
passed. This scoped check does not establish live focus-return dialog behavior
on every supported platform.

The running-command dialog and local-tarball skill imports (upstream #3667,
#3671, and #3672) were verified on Windows with Tuanjie 1.9.1. The scoped
`scripts/check-tuanjie.ps1` run compiled with zero errors and warnings and passed
all 126 cases across seven affected EditMode test classes, with none skipped.
Coverage includes heartbeat timing and request entry, JSON-RPC compatibility,
tool execution, and skill discovery from local tarballs, directories, and missing
paths. Imported skill fixtures use the fork's `tloop-*` names; request tests
complete pending tools on assertion failures and reject unexpected cancellation.

A live `execute-dynamic-code` snippet opened a harmless modal dialog with Chinese
message and button text. The rebuilt Windows CLI reported `BLOCKED_BY_DIALOG`
2.34 seconds after the snippet recorded the opening timestamp, with `had already
started` and `SafeToRetry: false`. Pressing its sole button restored `Ready`.
This establishes the running-command dialog path on this Windows Editor; macOS
and Linux behavior was not exercised live. The additive heartbeat field keeps
the existing IPC protocol version, and the fork retains its release metadata
and excludes the upstream Unity-only CI dependency updates.

The buttonless modal window import (upstream #3681, through `c8c082b13`) adds
`press-dialog-button --close-window` on Windows and macOS. It keeps the Tuanjie
identities, protocol version 5, independent release metadata, and explicit
Release workflow. macOS dialog inspection and answers now use Accessibility
directly and no longer require Automation access to System Events.

On Windows with Tuanjie 1.9.1, the rebuilt development CLI passed
`scripts/check-tuanjie.ps1`: zero compile errors or warnings and all 21
`CliVersionComparerTests` cases passed, with none skipped. Live checks using
`ModalWindowCloseProbe` confirmed that a UI Toolkit modal with unreadable
buttons closes with its initial `Cancel` result, no open dialog returns
`DIALOG_NOT_OPEN` while the Editor remains Ready, and a native message box
returns `DIALOG_HAS_BUTTONS` without closing until `--label Cancel` is used.
Nested modals were listed and closed inner first, then outer; their logs
confirmed both closes, and the Editor returned to Ready. The full Go CLI checks
and all four platform builds passed, as did skill size, generated tool catalog,
file length, asmdef policy, and C# complexity checks. This establishes live
Windows behavior; the imported shell harness targets macOS, whose Editor
behavior was not exercised locally.

The output-size and installer import (upstream #3690, #3699, and #3704, through
`4af8843f8`) compacts piped JSON, returns hierarchies up to 16 KB inline, omits
empty screenshot metadata, and removes duplicate dynamic-code failure fields.
The POSIX installer leaves shell profiles untouched when its directory is
already on PATH or its managed block is current, preserves permissions when
updating a stale block, and refuses unterminated blocks. Tuanjie identities,
protocol version 5, independent release metadata, and the explicit Release
workflow are preserved. Upstream Unity marketing comparisons and legacy npm
cleanup do not apply to this fork and are excluded.

On Windows with Tuanjie 1.9.1, `scripts/check-tuanjie.ps1` compiled with zero
errors and warnings. All 143 cases across ten affected EditMode classes passed,
with none skipped. The imported hierarchy tests and touched dynamic-code tests
fail explicitly on unexpected cancellation. Live development-CLI checks returned
a small hierarchy inline as one-line JSON (617 bytes), and a deliberately invalid
snippet returned its compilation diagnostics without duplicate fields or wrapped
source (754 bytes). These checks establish Windows Editor behavior; the POSIX
installer regressions run on Linux CI rather than this Windows Editor.

The import through upstream `bedf0eb46` includes visible internal assertion
failures (#3710), the background-read test race fix (#3712), worker source hash
reuse (#3717), global-using scan reuse (#3719), and metadata-reference reuse
(#3721). These reduce repeated hot-reload file reads and reference allocations.
It also includes the test cleanup and stronger production-patcher coverage from
#3715, #3716, and #3725. Tuanjie identities, protocol version 5, independent
release metadata, and the explicit Release workflow are preserved. UniMutation
and its test-framework upgrade (#3709, #3711, and #3724) are excluded, as are
upstream Unity-only CI workflows. The fork's existing standalone .NET CI tests
now run in Debug so System.Diagnostics assertions remain active.

On Windows with Tuanjie 1.9.1 in Debug optimization, the scoped
`scripts/check-tuanjie.ps1` run compiled with zero errors and warnings and
passed all 829 cases across 27 affected EditMode classes, with none skipped.
C# complexity, file length, and asmdef reference policy checks also passed.

New cache tests cover content changes distinguished by size or write time,
recent writes whose timestamp can repeat, and deleted references. Imported
asynchronous cache tests and the affected background-read tests explicitly fail
on unexpected cancellation. The standalone CompileCheckWorker tests expose an
existing Windows cleanup limitation: five analyzer cases cannot delete loaded
DLLs during teardown. A representative failure also reproduces with the original
Release configuration; Linux CI remains the validation for these cases.

`scripts/check-tuanjie.ps1` checks this project against the Tuanjie Editor that
already has it open. It confirms the Editor can take a command, compiles the
project and fails on any error or warning, then runs the `CliVersionComparerTests`
EditMode tests. It exits 1 at the first failing step. Run it after merging
upstream changes and before starting an explicit release.

```powershell
pwsh -NoProfile -File ./scripts/check-tuanjie.ps1
pwsh -NoProfile -File ./scripts/check-tuanjie.ps1 -TestFilterType regex -TestFilterValue CliPin
pwsh -NoProfile -File ./scripts/check-tuanjie.ps1 -SkipTests
```

The default tests only show that the Test Runner works under Tuanjie. To cover a
change, pass `-TestFilterType` and `-TestFilterValue` with the values
`tloop run-tests` accepts, except `all`: the unfiltered suite takes far too long
for this check.

For hot-reload and source pause-point tests, first run the development binary's
`set-code-optimization debug` command and wait until `status` reports `Ready`.
This changes the current Editor session only. Release optimization can inline
the fixture methods and rejects source pause points, so it is not a valid mode
for tests that require Debug behavior. Do not use `--startup` for this check.

The script uses this checkout's `dist` binary; rebuild it with
`scripts/build-go-cli.sh` after CLI source changes, or pass `-TloopPath`. It never
launches, restarts, or focuses the Editor. It stops when the Editor is in Play
Mode, because a compile would discard the Play session, and it runs the tests
with `--unsaved-changes fail`, so unsaved Scene changes stop the test run instead
of being saved. `scripts/test-check-tuanjie.ps1` covers these outcomes with a
fake `tloop`.
