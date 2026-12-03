# Milestone 5 — Performance Optimization

## Test device and method

- Game: Paw Path
- Device: Samsung Galaxy S23 Ultra (SM-S918B)
- Platform: Android, Development Build
- Tools: Unity Profiler and Memory Profiler
- Before frame: 32083; after frame: 33256.
- Target frame rate: 60 FPS (16.67 ms per frame).

## Problem and cause

The Android memory capture reported 44.7 MB of texture memory. The Memory Profiler identified the cat texture (2.7 MB) as the largest individual Texture2D in the snapshot. Camera color and depth attachments also consumed 7.2 MB each. These are opportunities to reduce graphics memory pressure on mobile devices. The captures do not establish that memory pressure caused visible stuttering.

## Optimization

The cat texture was configured with an Android-specific override, a maximum size of 1024, and ASTC 6x6 compression. The URP asset was also inspected with a render scale of 0.85. The combined before/after measurements show reduced texture and estimated graphics memory; they do not isolate the contribution of each setting.

## Before / After

| Metric | Before | After | Change |
|---|---:|---:|---:|
| CPU frame time | 16.57 ms | 16.62 ms | +0.3% |
| Texture memory | 44.7 MB | 39.3 MB | -12.1% |
| Total used memory | 202.3 MB | 196.1 MB | -3.1% |
| Estimated graphics memory | 77.5 MB | 72.2 MB | -6.8% |
| GC allocation (selected memory frame) | 0 B | Not verified | — |
| Approximate frame rate from selected CPU frame | 60 FPS | 60 FPS | No meaningful change |

The optimization saved 5.4 MB of texture memory while the selected CPU frame remained within the 60 FPS budget. GPU timing was unavailable, so no GPU speedup is claimed. These are individual frame measurements, not averages. Confirm that both captures represent the same gameplay state before submission.

## Frame rate decision

The Bootstrap component sets the target frame rate during Awake:

```csharp
QualitySettings.vSyncCount = 0;
Application.targetFrameRate = 60;
```

60 FPS was selected to balance responsive gameplay with mobile power and thermal costs. Android does not use the standard vSyncCount setting to control frame rate.

## Profiler evidence

### Before — CPU
![Before CPU](docs/performance/before_cpu.png)

### Before — Memory
![Before memory](docs/performance/before_memory.png)

### After — CPU
![After CPU](docs/performance/after_cpu.png)

### After — Memory
![After memory](docs/performance/after_memory.png)
