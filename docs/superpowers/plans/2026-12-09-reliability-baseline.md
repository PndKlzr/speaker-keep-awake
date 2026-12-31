# Reliability Baseline Implementation Plan

> **For agentic workers:** Follow the project’s established test project and keep existing local changes intact.

**Goal:** Correct verified audio-loop and status defects without changing the protection architecture.

**Architecture:** Keep the WinForms timer and Core Audio implementations. Add an early disabled path, preserve actionable exceptions for the engine retry/error state, and derive concise tray text from the existing status presentation.

**Tech Stack:** .NET 10 Windows Forms, NAudio 3.1.0, xUnit.

**Spec:** `docs/superpowers/specs/2026-12-09-reliability-baseline-design.md`

## Global Constraints

- Preserve existing user changes in `KeepAliveEngineTests.cs` while correcting its fake.
- Keep the existing 200 ms polling interval and audio-detection policy.
- Do not add dependencies.
- Do not claim hardware validation or before/after performance results without measurements.

## Review Focus

- Protection disabled while the endpoint catalog is slow or unavailable: no device/audio queries occur.
- Monitor failure followed by recovery: the failure is visible and then clears.
- Disconnected selected endpoint: remains a waiting state; unrelated COM failures remain visible and retryable.
- Own signal routed through FxSound: remains excluded from real-audio detection.
- Tray states disabled, waiting, audio, keeping awake, and error: each gets truthful concise text.

---

### Task 1: Correct the test model

**Files:** `tests/SpeakerKeepAwake.Tests/Core/KeepAliveEngineTests.cs`, `tests/SpeakerKeepAwake.Tests/Audio/AudioActivityPolicyTests.cs`

- [x] Make the engine fake model the production activity policy instead of treating `renderer.IsPlaying` as user media.
- [x] Add a policy assertion that an FxSound-processed copy is excluded.
- [x] Run focused tests; the corrected engine fake and FxSound policy pass.

### Task 2: Skip disabled polling and recover errors

**Files:** `src/SpeakerKeepAwake/Core/KeepAliveEngine.cs`, `tests/SpeakerKeepAwake.Tests/Core/KeepAliveEngineTests.cs`

- [x] Add and observe failing tests for disabled polling, retry query suppression, and clearing recovered monitor errors.
- [x] Short-circuit disabled `Tick` before any catalog or monitor operation.
- [x] Gate default/device/monitor queries with the monitor retry backoff.
- [x] Keep monitor and renderer errors separate; clear each after recovery or when no longer relevant.
- [x] Verify default-output changes switch the protected endpoint and manual mode keeps its selected endpoint.

### Task 3: Preserve Core Audio failures

**Files:** `src/SpeakerKeepAwake/Audio/AudioActivityMonitor.cs`, `src/SpeakerKeepAwake/Audio/AudioDeviceCatalog.cs`

- [x] Let unexpected monitor exceptions reach the engine's retry and error handling.
- [x] Treat only `E_NOTFOUND` from endpoint lookup as an absent endpoint; propagate other failures.
- [x] Run the full test suite: 45/45 pass.

### Task 4: Make tray status truthful

**Files:** `src/SpeakerKeepAwake/TrayApplicationContext.cs`, existing UI status tests

- [x] Use the existing status presentation's concise title for the tray tooltip, including error and disabled states.
- [x] Run the full test suite, Release build, and `git diff --check`.

### Task 5: Keep startup registration state truthful

**Files:** `src/SpeakerKeepAwake/Services/StartupRegistration.cs`, `src/SpeakerKeepAwake/TrayApplicationContext.cs`, `src/SpeakerKeepAwake/UI/StatusPresentation.cs`, corresponding tests

- [x] Avoid writing/deleting the Run key when it already matches the requested state; still repair moved executable paths.
- [x] Keep a failed startup registration visible across later UI ticks and label it as a startup error.
- [x] Verify service/status tests; run the final full suite below.

### Task 6: Runtime evidence and deferred product choices

- [x] Record app version/path and an observational CPU/memory sample without stopping the current app.
- [x] Benchmark the changed engine path against the executable's source commit in isolated processes under the same disabled-protection workload, without interrupting the active app.
- [x] Distinguish the engine benchmark from full-process or hardware validation.
- [x] Classify the requested product opportunities by benefit, effort, and regression risk in the final report.

### Task 7: Keep duration timers monotonic

**Files:** `src/SpeakerKeepAwake/Core/MonotonicClock.cs`, `src/SpeakerKeepAwake/TrayApplicationContext.cs`, `tests/SpeakerKeepAwake.Tests/Core/MonotonicClockTests.cs`

- [x] Add and observe a failing fake-time-provider test proving wall-clock changes do not jump elapsed application time.
- [x] Use one monotonic-derived time source for engine retries, keep-alive timeout, and calibration timeline.
- [x] Run the full test suite, Release build, and self-contained single-file publish.

## Verified status

- Baseline test run: 40/41 passed. The failing test was a pre-existing local edit whose fake treated the renderer's own playback as real media; the fake was corrected to use the production activity policy.
- Final automated suite: 55/55 passed. Release build and self-contained single-file publish both succeeded. `git diff --check`: clean (Git reports only its existing LF-to-CRLF normalization warnings).
- Active process remains `2.3.6+f550f985cfc2a438136d75e0cc7c99b062760c4e` at `outputs/SpeakerKeepAwake.exe`; this is not the updated build.
- Observed for 15 seconds: CPU delta 0 seconds, working set 141.9 MiB, private memory 89.9 MiB. This was an uncontrolled sample of the user's running process, not a before/after benchmark.
- Engine-only disabled polling benchmark, three runs/version, real Core Audio catalog, 50 warm-up ticks then 10,000 measured virtual 200 ms ticks: median CPU 5.05 s → 31 ms; elapsed 16.01 s → 25 ms; catalog queries 3,333 default + 10,000 presence checks → zero. Median memory deltas were working set 23.62 MiB → 4.73 MiB, private bytes 20.25 MiB → 3.30 MiB; allocated bytes 16.15 MB → 192 B. This isolates the disabled engine path and does not include WinForms or enabled audio monitoring.
- Physical-device scenarios were not run. The independent review's minor note about direct COM-path tests remains deferred; the engine fake now exercises the FxSound policy rather than supplying `realAudio=false` directly.
