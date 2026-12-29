---
name: tloop-focus-window
description: "Bring the Tuanjie Editor window to front. Use only when the user asks to see Tuanjie, or when a tloop warning or error says to. It takes the user's screen, and captures, input, and Play Mode work without it."
---

# tloop focus-window

Bring Tuanjie Editor window to front using OS-level commands.

## When not to use it

This takes the screen and the keyboard away from what the user is doing. Do not run it before `tloop screenshot`, `tloop record-video`, `tloop simulate-keyboard`, or `tloop simulate-mouse-*`, or to keep Play Mode running: they work while Tuanjie is behind other windows, hidden, or minimized.

## Usage

```bash
tloop focus-window
```

## Output

Returns JSON with:

- `Success`: Whether the focus operation succeeded
- `Message`: Status message (e.g. `Tuanjie Editor window focused (PID: 12345)`, or the failure reason such as `Tuanjie project not found` / `No running Tuanjie process found for this project` / `Failed to focus Tuanjie window: <reason>` / `The Tuanjie Editor for this project runs in batch mode, which focus-window does not support. ...`)

## Notes

- A batch Editor (`tloop launch --batch`, or one another tool started with `-batchmode`) is not supported: the command fails there and focuses nothing, even after a Game window was opened in it. A batch Editor is not throttled while unfocused, so captures, recordings, and Play Mode do not need the focus
