## Runtime and measured performance

The first preview used VIctory-SandBar. V2 is based on VODKA 0.6.3 with [selected changes from 0.7.0](https://github.com/GenryTheFox0/Project-IV/blob/v0.6.3.12/benchmarks/BACKPORTS.md). The project includes D3D12 scheduling work, compact geometry pages, changes to command recording and resource tracking, and bounded reader buffers. See [runtime source](https://github.com/GenryTheFox0/Project-IV/tree/v0.6.3.12/runtime), [the test route](https://github.com/GenryTheFox0/Project-IV/blob/v0.6.3.12/benchmarks/TESTING.md) and [numeric results](https://github.com/GenryTheFox0/Project-IV/blob/v0.6.3.12/benchmarks/RESULTS.md).

A development build on an i5-11400F, RTX 5060 8 GB and 32 GB RAM with IV Line active recorded **20.84 FPS** across 13,667 qualifying frames over 655.669 seconds. Windows at or above 7,000 draws averaged 19.58 FPS. Render and output were 1920 × 1080, DLAA and hardware RT on, frame generation off. These figures describe a development run. A sustained 30 FPS remains a goal.

**Known issue.** Enter may miss NPC greetings or farewells while the secondary mouse button is held. When reporting, mention which prompt was shown and which input devices were connected.

# Test route for Project IV Runtime

1. Use a copy of one local story save for both runs. Record the runtime revision, graphics settings, input device and enabled mods.
2. Let pipeline warm-up finish. Record the first entry separately. Allow 30 seconds in the world before measuring a warm run.
3. Keep the game focused. Use the same camera at rest for 30 seconds, then follow the same road for 60 seconds. Repeat the same busy in-game encounter for 60 seconds. Keep the optional menu state the same across builds.
4. Repeat in reverse build order. For an isolated worker comparison, use fixed workers in the first run, automatic workers in the second, then fixed workers once more.
5. Keep severe stalls, failed runs, missing textures and crashes in the report. Record pauses and focus switches separately. Do not mix loading screens, generated frames and engine performance.
6. Exit normally after the run. Review the numeric export locally, then use the run report template. Each tester should describe their own observation.

The built-in foreground measure requires two adjacent foreground presents and at least 3,000 draws on the measured present. This is a gameplay proxy. Very light views can fall outside it. A final incomplete reporting interval may be absent from the log. On older builds, clean intervals cover a narrower subset and should be compared only with other clean intervals.
