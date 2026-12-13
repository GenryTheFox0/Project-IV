# Local developer observations

Intel Core i5-11400F, GeForce RTX 5060 (8151 MiB, driver 617.42), 32 GB RAM, Windows 11 Pro build 26200. Series X profile, native DLAA preset F, hardware ray tracing and full textures. The game used IV Line. The measurements were made with the development launcher. The public package uses the same runtime source and an independent profile.

## 0.6.3.12

- 13667 measured frames over 655.669 qualifying seconds, 20.84 FPS across those frames.
- 4.49% of frames within 33.33 ms. 4853 longer than 50 ms. Longest measured frame 242.286 ms.
- Render input and display were both 1920 × 1080 with frame generation off at startup.
- Game exit code 0.
- Windows with at least 7,000 draws per frame averaged 19.58 FPS (84 windows).
- Live geometry pages occupied 33.7 MiB less on average than the same pages rounded to 4 MiB. This estimate excludes idle mappings and heap slack.

The development runtime SHA-256 is F075D3448787954A0CE03B2ED75227581C68EB8AE99FF24700448F2CF3C4D60C.

## 0.6.3.11

- 11629 measured frames over 494.502 qualifying seconds, 23.52 FPS across those frames.
- 11.73% of frames within 33.33 ms. 1777 longer than 50 ms. Longest measured frame 167.567 ms.
- Render input and display were both 1920 × 1080 with frame generation off at startup.
- Game exit code 0.
- Windows with at least 7,000 draws per frame averaged 21.88 FPS (60 windows).
- Live geometry pages occupied 46.7 MiB less on average than the same pages rounded to 4 MiB. This estimate excludes idle mappings and heap slack.

Nine scheduling trials ended with dedicated worker translation selected. 0.6.3.12 uses this path without running the periodic experiment by default.

## Limitations

The per-present meter introduced in 0.6.3.11 includes long foreground stalls. It filters startup, fewer than 3,000 draws and focus switches. This proxy can omit light views and include heavy loading transitions. The last incomplete window may be absent. Earlier clean-window data and newer per-present data measure different subsets. Scenes, time of day and player activity differ. These tests do not establish a controlled speedup or stable 30 FPS.

Earlier builds are included for context. 0.6.3.9 had 10,073 frames in valid windows at 21.47 FPS. 0.6.3.10 had 501 frames in five clean windows at 24.69 FPS. A sixth window crossed a focus change and brought the original summary to 23.17 FPS. The JSON files preserve both legacy statistics.

## Hardware checks

A Direct3D 12 test allocated identical deliberately sparse spans on 4 MiB and 1 MiB pages. Occupancy was 64 MiB and 17 MiB, respectively. Mapping, retirement under pressure, reacquisition and queue ordering passed in separate processes. Host list recycling ran 128 round trips per mode. The test for rebinding two shader-visible heaps also passed.

The interval planner was checked against the earlier query sequence and coverage over 4,000 scenarios. The main GPU test selection passed 143 cases, with additional hardware tests run separately. These checks do not measure in-world FPS.

## Comparing the two developer runs

The 0.6.3.12 branch is experimental. The development machine keeps a 0.6.3.11 comparison build. The V2 launcher ships a single 0.6.3.12 runtime. This choice is based on the observed share of slow frames. There is no matched-route comparison of the two branches.

The comparison tool keeps intervals of at least two measured seconds and groups them by mean draw count. Each band needs two intervals per build. Both runs receive equal weight within a band, using the smaller frame count as its weight. Aggregate FPS is the reciprocal of weighted seconds per frame. The busy subset starts at 8,000 draws per frame. These counts do not measure shader complexity, effects, CPU contention, or memory pressure. See benchmarks/matched.json for the 500-draw bands.

~~~powershell
python tools/compare.py benchmarks/0.6.3.11.json benchmarks/0.6.3.12.json
~~~

## Frame-to-frame variation

The table uses the median of per-window medians for the absolute change from one frame interval to the next. The last column uses the median of each window's 95th percentile of this change. A smaller change can feel smoother at a lower FPS. It does not imply a higher throughput.

| Build | Busy windows | Median draws | Typical change | Large change |
| --- | ---: | ---: | ---: | ---: |
| 0.6.3.11 | 18 | 9128 | 6.05 ms | 32.80 ms |
| 0.6.3.12 | 44 | 9194 | 5.55 ms | 29.55 ms |

The pacing script approximates foreground coverage by anchoring each reported duration at the end of its gameplay interval. It uses five-second windows with at least four seconds of estimated coverage and 8,000 or more draws per frame. Windows near the background cap or containing a sub-10 ms present are excluded. This comparison measures frame pacing on a subset. See the full per-present aggregates above for stalls and throughput.

The local runtime and source-only patch were checked separately. All 55 changed source files matched the patch manifest. The test target check passed on a fresh application of the patch.
