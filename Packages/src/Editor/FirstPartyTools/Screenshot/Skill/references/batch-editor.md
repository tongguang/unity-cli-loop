# Batch Editor captures

`tloop launch --batch` starts the Editor with no window. This page covers offscreen rendering and how to open a Game View for a larger image.

## Without a window (default)

- `--capture-mode rendering` (and `auto` in Play Mode) renders the Play Mode cameras into an offscreen texture on each capture.
- The image is 640x480. `GameViewWidth` and `GameViewHeight` report that size. `--resolution-scale` still applies on top of it.
- Screen Space - Overlay canvases and IMGUI (`OnGUI`) are drawn. With no Play Mode camera the rest of the image is black.
- Only cameras that target Display 1 are rendered.
- Nothing draws between captures, so `OnGUI` runs only while a capture or a recording frame renders.
- Without a Game window, Play Mode can run at thousands of frames per second unless the game sets `Application.targetFrameRate`. Movement based on `Time.deltaTime` can be tiny per frame.
- Window captures (`--window-name`, or `--capture-mode auto` outside Play Mode) and window recordings fail until that window is open.
- On Windows, entering Play Mode, closing the last Game window during play, or starting a capture or recording creates a hidden 1x1 Editor window (`UnityCliLoopOffscreenRenderHost`) if needed. Tuanjie uses it to reset the size and render cameras safely. It has no taskbar button.
- On a Null graphics device (for example `-nographics`, which `tloop launch` does not pass), offscreen rendering is not used. Rendering capture and recording then fail at once instead of waiting.

## Larger image (opens a window)

These open a visible Game window in the batch Editor. Captures then read that window at its size:

- `tloop game-view-mode --to GameView` opens the Game view at the window's current size.
- `tloop set-game-view-size --width W --height H` opens it at that size and adds an entry to the user-wide Game View size list (`GameViewSizes.asset`, shared by every project). `--reset` removes the entry and closes the window that this command opened.

The window stays visible on screen, which is why this is opt-in. It does not come back by itself on the next batch start.

Closing the last view restores `Screen`, camera pixel sizes, captures, and input coordinates to 640x480 within a frame in Play Mode. The next Play Mode session starts at that size.

## Why no window by default

A window in batch mode shows UI, and batch Editors are started so that they run without one. The offscreen path keeps the default windowless.

## GUI Editor with no Game View

On macOS and Linux, closing both Game View and Simulator also enables 640x480 offscreen rendering for screenshots and Game View recordings. Opening either view restores capture at that view's size.

On Windows, the GUI keeps the last view's size. Open a Game View or Simulator before taking a rendering screenshot or recording the Game View.
