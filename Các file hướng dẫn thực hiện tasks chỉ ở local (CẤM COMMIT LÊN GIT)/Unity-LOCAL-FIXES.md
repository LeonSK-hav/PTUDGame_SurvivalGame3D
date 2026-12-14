# Unity local fixes

These are machine-local fixes for this checkout. Do not commit or push them.

## Issue fixed

Unity generated `PlayerInputs` twice from `Assets/InputSystem_Actions.inputactions`:

- The importer output was `Assets/PlayerInputs.cs`.
- The repository already contains the same generated `PlayerInputs` class at `Assets/Scripts/PlayerInputs.cs`.

Both files had the same SHA-256 hash. Compiling both defined the same members repeatedly, causing C# `CS0102` and `CS0111` duplicate-definition errors (including the `OnSprint` and `OnNavigate` errors shown in the Console).

## Local changes

- `Assets/InputSystem_Actions.inputactions.meta`: changed `wrapperCodePath` to `Scripts/PlayerInputs`, so generated code lands at the existing tracked script instead of creating a duplicate at the Assets root.
- `Assets/PlayerInputs.cs`: removed the duplicate generated file from this local checkout.
- `Assets/PlayerInputs.cs.meta`: removed the metadata for that duplicate local file.

The generated wrapper in `Assets/Scripts/PlayerInputs.cs` is retained. No project source or settings other than the local importer output path were changed to address this compiler error.

## Additional local diagnostics

- `Assets/Scripts/ItemGenerator.cs`: removed the unused `iconFolderPath` local (`CS0219`).
- `Assets/Scripts/InventoryManager.cs`: replaced obsolete `FindObjectOfType<Canvas>()` with `FindFirstObjectByType<Canvas>()` (`CS0618`), consistent with the Unity API already used in this project.
- `Assets/Scripts/WorldItem.cs`: removed the unused `isBeingPulled` flag and its no-op proximity/update code (`CS0414`). The pickup flow is handled by `PlayerInteraction`; the removed flag was not read by it and had no effect on pickup behavior.
- `Assets/Gentleland/SteampunkUI/Scripts/BarsFillAnimations.cs`: replaced obsolete `FindObjectsOfType<Slider>()` with `FindObjectsByType<Slider>(FindObjectsSortMode.InstanceID)`, preserving the previous sorted order while removing the Unity API deprecation warning found during build.
- `Assets/ForPlayer/SSG_Guns_Pack_01_Demo/Built`: Unity has created this directory locally; its folder metadata is present. The warning in the screenshot was logged before the directory existed. The separately deleted package `.meta` file in this checkout was left untouched.

The Burst `Assembly-CSharp-Editor` resolution message in the screenshot predates the successful editor assembly build recorded later in `Editor.log` (`Assembly-CSharp-Editor.dll` was rebuilt at 23:35:58). It is not a current C# compiler diagnostic; verify the Console after Unity finishes the next compile/import.

## Verification

Built `Assembly-CSharp-Editor.csproj` with `dotnet build --no-restore` after the local changes: build succeeded with 0 warnings and 0 errors. Unity's `Editor.log` still contains historical diagnostics from earlier compiles; its latest recorded script assembly build completed successfully.

## Git safety

This report is excluded by this checkout's `.git/info/exclude`. The importer metadata change is an unstaged local modification; do not stage or commit it. No commit or push was performed.
