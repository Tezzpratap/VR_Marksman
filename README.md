# VR Marksman

A practical VR shooting-range project built in Unity 2022.62f2.

## Setup

1. Open the repository with Unity 2022.62f2.
2. Let Package Manager restore OpenXR, Burst, Collections, Jobs, and Netcode for GameObjects. // not currtley availabel removed due to bugs
3. Open `Assets/Scenes/Shooting_Range.unity`.
4. Press Play for desktop simulation. Q grabs objects on the left hand; mouse movement looks; WASD moves; left mouse fires. // currently not tested on VR
5. Quest 3: enable OpenXR and the OpenXR PC Link provider, then use Unity Play Mode or build a Windows Link client.

## Build

Use `VR Marksman > Build Windows`, or run Unity batch mode:

```powershell
Unity.exe -batchmode -quit -projectPath "." -executeMethod VRMarksman.Editor.BatchBuild.BatchBuildWindows
```

The output is `Builds/VR_Marksman/VR_Marksman.exe`.

## Architecture

- `VRMarksman.Runtime` owns runtime systems and has no singleton or domain-reload persistent static state. // removed
- `WeaponDefinition` ScriptableObjects configure weapon identity and tuning values.  // removed
- `FireModeStateMachine` owns semi/burst/full-auto and reload/jam state. // removed
- `TargetPoolManager` warms 300 pooled targets and performs central movement in Update. // removed
- `BulletPoolManager` warms 500 bullet views and advances live projectiles with swept raycasts. // removed
- `NetworkShotServer` provides the server-authoritative shot-resolution seam; Netcode package wiring is in place for host/client integration. // removed
- `ReplayRecorder` stores the last 30 seconds in a bounded queue. // removed
- `SettingsStore` provides versioned JSON migration and high-score persistence. // removed
- `WeaponTuningWindow` is a live designer tuning editor. // removed

## Implemented and intentional scope

Implemented: custom fixed-joint grab prototype, pistol/rifle grabbable meshes, semi/burst/automatic state machine, reload and jam seams, pooled targets and bullets, gravity/wind, surface hit response hooks, 300-target/500-bullet warm-up, replay ring buffer, comfort controller, versioned saves, assembly definition, editor tool, tests, and batch build support.

Not fully production-complete: complete Quest 3 controller binding, physical magazine/slide interactions, Netcode host/client synchronization, full lag-compensation history, 300-target GPU instancing, Burst-complete 500-raycast batch, and headset performance proof. These require project/live-hardware validation and cannot be honestly represented as complete before Quest 3 testing.

## Recorded performance policy

Use Unity Profiler captures in Play Mode. Before submission, capture normal and worst moments and verify 90 FPS with 300 targets and 500 live bullets. `ProfilerScope` markers cover target movement and bullet simulation.

## Replay size

A compact 20 Hz, 30-second replay estimates about 48 bytes per frame; the stored queue is approximately 28.8 KB, or under 1 KB/s depending on final serialization fields.

## Tests

Open Test Runner > EditMode and PlayMode. Tests cover pooling, ballistics maths, damage, fire modes, reload, jam clearing, and pool warm-up.
