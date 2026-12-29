# Edited packages

`tloop compile` compares `Packages/manifest.json`, `Packages/packages-lock.json` and the package folders inside `Packages/` with what Tuanjie has loaded. When they differ, it makes Tuanjie load the packages, waits for the import and the domain reload, and then compiles. One `tloop compile` is enough after editing the manifest, also when a script that uses the new package was added in the same step. When nothing differs, no package work is done; that includes packages Tuanjie already loaded by itself, for example when its window got the focus or through the Package Manager window. The compile that `tloop run-tests` runs first does the same.

- `Message` ends with `Packages loaded before this compile:` and the packages that were added, removed or changed, including the ones that came along as dependencies. `run-tests` repeats that sentence in `CompileNote`.
- When Tuanjie does not start compiling the scripts of the loaded packages for 60 seconds, the answer is `COMPILE_NOT_STARTED`, as for any compile. The next `tloop compile` loads the packages again.
- Loading packages compiles changed scripts too. When nothing is left to compile afterwards, `WarningCount` is 0 and the warnings of that compile are only in the Console (`tloop get-logs --log-type Warning`).

## COMPILE_PACKAGES_NOT_LOADED

Tuanjie could not load every package: an unknown name or version, a manifest that is not valid JSON, a missing folder, or an unreachable registry. The project was not compiled. `Errors` holds Tuanjie's reason for each package, or `Tuanjie found version <version> but did not load it` when the registry became reachable only during the compile. Correct the files and run `tloop compile` again; it tries again even when no file changed, for example once the network is back.

Tuanjie still loads the packages it can, so until the files are corrected the Editor may run with some packages changed and others not.

## When packages are not loaded

- In Play Mode, when compile answers `COMPILE_BLOCKED_BY_PLAY_MODE`: nothing is loaded. Stop Play Mode and compile again. When the project's setting lets compile stop Play Mode, the packages are loaded after it stopped.
- With `--no-wait-for-domain-reload`: the project is compiled with the packages loaded before, and `Message` says so when the files in `Packages/` differ. Run `tloop compile` without the option to load them.
- With `--stop-on-external-scene-changes`, when an open Scene changed on disk: compile stops before it loads anything.
- `tloop hot-reload` never loads packages. Only the compile it may fall back to does.

A changed script inside a package needs none of this: a plain compile picks it up. A changed `package.json` counts only for package folders inside `Packages/`, not for a `file:` package elsewhere.
