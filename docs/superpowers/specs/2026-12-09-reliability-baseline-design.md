# Reliability and Baseline Design

## Intent

Improve the reliability and clarity of Speaker Keep Awake 2.3.6 while keeping its existing WinForms, WASAPI, and 200 ms protection loop. The app already works for its owner; changes should address confirmed defects and preserve its simple behavior.

## Goals

- Skip Core Audio work while protection is disabled.
- Report audio-monitor and endpoint-query failures as errors and retry them instead of treating them as silence or an absent device.
- Clear transient errors after a successful poll.
- Show Disabled, Waiting, RealAudio, KeepingAwake, and error states accurately in the tray tooltip.
- Correct the local test fake so it models the production exclusion of the app's own audio session.
- Record a comparable runtime CPU/memory sample if the already-running app can be observed without interrupting the user's protection.

## Non-goals

- Replacing polling with `IMMNotificationClient` or moving Core Audio work to another thread without measurements and a serialization design.
- Increasing the 200 ms interval, changing audio-detection semantics, or changing calibration.
- Adding dependencies, new product features, or unrelated UI restyling.

## Approaches

1. **Targeted corrections (selected):** preserve the current architecture, add explicit fast paths and error propagation, and test each changed contract. This is low risk and directly addresses verified behavior.
2. **Background audio worker:** isolate COM/WASAPI latency from WinForms. This may improve responsiveness, but introduces cross-thread ownership and shutdown races before a stall has been measured.
3. **Core Audio notifications:** use endpoint notifications to refresh default-device state. Microsoft documents [`IMMNotificationClient`](https://learn.microsoft.com/en-us/windows/win32/coreaudio/device-events) for endpoint/default-role changes, but it does not replace session activity polling, and the current default lookup is already cached for 500 ms.

## Opportunity triage

| Proposal | Benefit | Effort | Regression risk | Recommendation |
|---|---|---|---|---|
| Per-device intensity/timeout profiles | Medium for multi-device households | Medium-high | Medium (settings migration and device identity) | Defer until there is a demonstrated need; current UI selects one device at a time. |
| Eligible-device list for automatic protection | Low-medium | Medium | Medium (selection/default semantics) | Defer; manual selection and default-only mode cover the current core cases. |
| Assisted minimum-intensity calibration | Medium | Medium-high | High (hardware-specific judgment and audible test behavior) | Keep the current explicit 8-second test; consider assistance only with repeatable device measurements. |
| Local advanced diagnostics | High for recovery support | Medium | Low-medium | Recommend next; expose recent status/error/retry information without telemetry. |
| Manual GitHub update check | Low-medium | Medium | Medium (network/rate limits and release trust) | Optional; a release-page link is a cheaper first step. |
| Portuguese/English interface | Medium if the audience expands | Medium | Low-medium (layout and copy coverage) | Defer until international users are a target. |
| GitHub Actions tests/builds | High for release confidence | Medium | Low | Recommend if a GitHub remote is established; none is configured in this checkout. |
| Installation/distribution improvements | High if shared outside the owner’s machine | Medium | Low-medium | Keep README publish steps; consider signing and a release ZIP before broad distribution. |

Additional opportunities found: move Core Audio work off the UI thread only if latency measurement shows stalls (high potential benefit/high effort/high risk). Similar lightweight utilities exist; for example, [audio-keep-alive](https://github.com/airscarp/audio-keep-alive) uses a scheduled one-second pulse every two minutes, while Speaker Keep Awake ties its continuous protection window to detected real audio. That difference is a product choice to preserve unless user feedback favors another behavior.

## Constraints and risks

- Keep NAudio 3.1.0 and the .NET 10 Windows target.
- Feed duration-based controller and retry logic from one UTC anchor advanced with [`TimeProvider.GetTimestamp` and `GetElapsedTime`](https://learn.microsoft.com/en-us/dotnet/standard/datetime/timeprovider-overview), whose system provider uses a high-resolution timestamp rather than repeated wall-clock reads.
- Use Windows `E_NOTFOUND` from [`IMMDeviceEnumerator::GetDevice`](https://learn.microsoft.com/en-us/windows/win32/api/mmdeviceapi/nf-mmdeviceapi-immdeviceenumerator-getdevice) as the expected missing-endpoint case; let other COM failures reach the engine.
- The current app instance owns a process-wide `Local\\SpeakerKeepAwake-8E5352C7` mutex. Restarting it for a post-change runtime comparison would briefly stop protection and requires owner action.
- Hardware scenarios such as Bluetooth reconnection, FxSound, and calibration remain manual unless run and observed on the real device.
