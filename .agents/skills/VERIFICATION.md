# Compilation And Test Verification

**Last Updated**: 2026-08-25

Use this procedure after changing runtime code, editor code, tests, examples, serialized assets,
or assembly definitions.

## Environment

| Thing | Value |
| --- | --- |
| Unity project root | `C:\Users\serge\Documents\UnityProjects\GuildMaster` |
| Plugin repository | `Assets/Plugins/DragAndDropSystem` (this is the git repo) |
| Unity | `6000.0.68f1` — always re-check `ProjectSettings/ProjectVersion.txt` |
| Unity executable | `C:/Program Files/Unity/Hub/Editor/6000.0.68f1/Editor/Unity.exe` |
| EditMode test assembly | `DragAndDropSystem.Tests.Editor` (contains the whole suite) |

The shell is Git Bash on Windows, not WSL: use `/c/Program Files/...` or Windows paths, never
`/mnt/c/...`.

**Only the .NET runtime is installed, not the SDK.** `dotnet build` and `dotnet run` fail with
"No .NET SDKs were found". Do not put them in a verification plan.

Unity CLI batchmode is available and the user is fine with it being driven directly. It is the
authoritative check: it compiles every assembly and runs the tests that need real GameObjects.

## Unity EditMode Tests

The Editor must be closed. Check `Temp/UnityLockfile` first; the Hub itself may keep running.

Run the whole suite:

```bash
'/c/Program Files/Unity/Hub/Editor/6000.0.68f1/Editor/Unity.exe' -batchmode -nographics -projectPath 'C:/Users/serge/Documents/UnityProjects/GuildMaster' -runTests -testPlatform EditMode -testResults '<scratchpad>/tests.xml' -logFile '<scratchpad>/tests.log'
```

Run a focused fixture first while iterating (`-testFilter` takes a fully qualified fixture or test):

```bash
'/c/Program Files/Unity/Hub/Editor/6000.0.68f1/Editor/Unity.exe' -batchmode -nographics -projectPath 'C:/Users/serge/Documents/UnityProjects/GuildMaster' -runTests -testPlatform EditMode -testFilter 'UDND.Tests.Inventories.HexPlacementTests' -testResults '<scratchpad>/tests.xml' -logFile '<scratchpad>/tests.log'
```

`-assemblyNames 'DragAndDropSystem.Tests.Editor'` also works, but every EditMode test in the project
already belongs to that assembly, so it is identical to an unfiltered run.

A full run takes roughly 40 seconds, most of it import and compilation.

Read the results out of the XML, not the log:

```bash
head -c 400 tests.xml | grep -o 'total="[0-9]*" passed="[0-9]*" failed="[0-9]*"'
grep -o '<test-case[^>]*result="Failed"[^>]*' tests.xml | grep -o 'fullname="[^"]*"' | sort -u
```

**Never pass `-quit` together with `-runTests`.** The Editor then shuts down before the test runner
starts: Unity compiles, logs `Exiting batchmode successfully now!`, returns exit code 0 and writes no
result file. That reads like a green run while nothing executed. The test runner ends the batch
session itself, so `-quit` is unnecessary as well as harmful.

Treat the XML as authoritative. A successful build is not a successful test run, and exit code 0 on
its own is not either — a run that never started the runner also exits 0. If the result file is
missing, the tests did not run: report that, do not report a pass.

## Compilation Without Unity

Useful as a fast syntax pass between Unity runs; it is not a substitute for `-runTests`.

Extract the `<HintPath>` entries from the Unity-generated `.csproj` at the project root into
`/reference:"..."` lines, then compile with Unity's bundled Roslyn:

```bash
dotnet exec '/c/Program Files/Unity/Hub/Editor/6000.0.68f1/Editor/Data/DotNetSdkRoslyn/csc.dll' '@build.rsp'
```

with `/target:library /nostdlib+ /langversion:9.0` plus the source list.

Pick the csproj by grepping for the source path, not by name: the root holds both
`UniversalDragAndDrop.*.csproj` and stale `DragAndDropSystem.*.csproj`. Currently
`UniversalDragAndDrop.Runtime.csproj` covers `Scripts/`, `UniversalDragAndDrop.Examples.csproj`
covers `Examples/`, and `UniversalDragAndDrop.Tests.Helpers.csproj` carries the NUnit reference.

Do **not** define `UDND_TMP`: the csproj reference list has no TextMeshPro DLL, and those code paths
are already guarded.

### Generated Project Caveat

Unity owns the `.csproj` files. After adding, deleting, or moving `.cs` files, the generated project
may be stale until Unity refreshes it.

- Do not edit generated `.csproj` files as the permanent fix.
- If a new file is missing from the project, compilation success does not prove that file compiles.
- When this happens, report the stale generated project explicitly.

## Running Editor Code In Batchmode

To inspect or modify scenes, prefabs, or assets, drop a temporary static class in
`Assets/_Something/Editor/`. Plain scripts under `Assets/` land in `Assembly-CSharp-Editor`, which
automatically sees `UDND.Runtime` and `UDND.Examples` (both `autoReferenced`).

```bash
'/c/Program Files/Unity/Hub/Editor/6000.0.68f1/Editor/Unity.exe' -batchmode -quit -nographics -projectPath 'C:/Users/serge/Documents/UnityProjects/GuildMaster' -executeMethod MyTool.Run -logFile '<scratchpad>/run.log'
```

`-quit` is correct here (it is only harmful with `-runTests`). `Debug.Log` output lands in the log.
Delete the temporary folder *and* its `.meta` when finished.

Rules for scene or asset mutation:

- back the file up first, and confirm `git status` is clean for it so `git checkout` can restore it;
- prefer duplicating an existing wired object over building one from scratch — `Object.Instantiate`
  remaps references inside the duplicated hierarchy, so the copy gets its own slots and overlay;
- verify by reopening the saved scene and reading the state back, not by trusting the writes.
  Some properties are not serialized at all (`Image.alphaHitTestMinimumThreshold`, for one), so a
  successful assignment can silently vanish on reload.

## Batchmode Side Effects

Importing the project can rewrite files you did not touch. Duplicate asset GUIDs are the common
case: Unity resolves the conflict by assigning fresh GUIDs, which breaks every reference pointing at
the old one.

Always run `git status` after a batchmode session and account for unexpected changes. To find the
cause before it bites:

```bash
find Assets -name '*.meta' -exec grep -H '^guid: ' {} \; | sed 's/:guid: /\t/' | awk -F'\t' '{print $2"\t"$1}' | sort | awk -F'\t' '{if($1==prev){print "DUP "$1"\n  "prevfile"\n  "$2} prev=$1; prevfile=$2}'
```

## Verification Scope

Use the narrowest meaningful scope, then broaden according to risk:

- strategy or placement change: strategy fixture plus shaped-placement fixture;
- transfer pipeline, rollback, policy, events, or conversion: transfer service fixture plus related
  integration fixtures;
- topology or `IPlacementInventory` change: all shaped-placement and hex-placement tests;
- DataBinding change: binding tests plus transfer integration tests;
- serialized policy, example, or scene change: full suite plus a batchmode read-back of the scene;
- shared architecture change: full suite.

## Open Unity Editor

Unity cannot open the same project twice. If batchmode reports:

```text
It looks like another Unity instance is running with this project open.
```

then:

- do not kill or close the user's Editor;
- do not claim that tests passed;
- report that the run was blocked by the open Editor;
- leave the exact command ready to rerun after the Editor is closed.

The lock failure is an environment limitation, not a test failure.

## Final Report

Always distinguish:

1. what compiled;
2. which fixtures or assemblies actually ran, with the counts from the XML;
3. runs blocked by an open Editor or another environment problem;
4. remaining manual checks;
5. files changed as a side effect of a batchmode run.

Never summarize a compile as "tests passed".

Before the final report, also run:

```bash
git diff --check
```

Line-ending conversion warnings are informational. Actual whitespace errors must be fixed.
