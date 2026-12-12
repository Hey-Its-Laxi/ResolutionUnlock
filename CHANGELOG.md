# Changelog

## 1.3.0

- Add `Scale` (0 = fit, 2 = double, 3 = triple, reduced if it does not fit).
- Keep the game's size keys distinct: F1 is the full fit, F2 is 2/3 of it.
- Learn and save the biggest size (`BaseWidth`, `BaseHeight`).
- Use both `Width` and `Height` when both are set.
- Apply `Mode` on the chained `SetResolution` call.
- Keep the shape at very small or very wide values. Minimum 64 px on the short side.
- Rename the plugin ID to `resolutionunlock`.

## 1.2.0

- Fit to the Windows work area instead of a fixed margin.
- Add `Width` and `Height` settings.

## 1.1.0

- Fit the game's shape to the screen.
- Add the graphics log.

## 1.0.0

- First build. Replace the game's `Screen.SetResolution` calls.
