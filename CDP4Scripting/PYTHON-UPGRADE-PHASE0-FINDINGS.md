# CDP4Scripting: Python upgrade, phase 0 findings

Status: spike results, 2026-12-28, for [#1540](https://github.com/STARIONGROUP/COMET-IME-Community-Edition/issues/1540) phase 0.
Plan: [`PYTHON-UPGRADE-PLAN.md`](PYTHON-UPGRADE-PLAN.md).

**Verdict: go.** No finding blocks the out-of-process design. Two findings change details of phase 2 and phase 3 (see "Consequences").

## Setup

- CPython 3.14 (python.org build, x64), fresh venv, `pip install` of COMET-SDKP `development` (0.1.0) plus numpy. This pulled pythonnet 3.2.1, clr_loader 0.3.1 and numpy 2.5.5. Only Python 3.11 and 3.14 were installed, so 3.12 and 3.13 were not tried.
- Local COMET WebServices docker stack (`http://localhost:5000`, admin/pass).
- Host side: a .NET Framework 4.8 `System.Diagnostics.Process` (PowerShell 5.1, the same runtime as the IME) driving a 30-line spike kernel over redirected stdio. The kernel is reproduced at the end.

## Results per phase 0 item

| # | Item | Result |
|---|---|---|
| 1 | Child `python.exe` with SDKP: walk an `Iteration`, import numpy, print non-ASCII | **Pass.** SDKP opens a session and reads iterations, `QueryContainedThingsDeep` walks them, numpy imports, `héllo € Ω 日本` arrives intact in the .NET host. |
| 2 | SDK assemblies in SDKP compatible with the IME's data sources; version policy | **Pass today.** SDKP vendors its SDK DLLs in `src/comet_sdkp/libs`; they are **29.0.3**, the IME's version. pythonnet loads them on **.NET Framework 4.8** (no `clr_loader` configured, so netfx is the Windows default), the IME's runtime. Only `CDP4ServicesDal` is bundled: no JSON file DAL. Policy proposal below. |
| 3 | Start-up time; lazy iteration reading | **Measured on small models only.** Process start to kernel ready: 0.7 s. `import comet_sdkp`: 1.2 to 1.4 s. `Session.Open`: 2.8 s. Iteration read: 2.0 to 2.7 s **regardless of size** (2 things: 2.5 s, about 2,000 things: 2.0 s, 97 element definitions: 2.7 s). A first run on one iteration costs about 7 s; later runs reuse the kernel. The largest local model has 97 element definitions, so a realistically large model is **still to be measured**. Because the read cost is flat on small models, lazy reading saves time per iteration not used, so read only the iterations the script asks for. |
| 4 | External token (OpenID) logins with a shared refresh token | **Low risk, by code reading; not tested against an identity provider.** The IME never refreshes an external token: `CDP4ShellDialogs/ViewModels/DataSourceSelectionViewModel.cs:1003` stores the OpenID tokens with `ProvideUserToken`, and nothing in the IME uses `RefreshToken`. The SDK's `ISession.RequestAuthenticationTokenBasedOnRefreshToken` only supports `LocalJwtBearer`. Handing the child the **access token only**, and never the refresh token, avoids rotation conflicts. The child then expires with the IME session, as now. |
| 5 | IME locks the exchange file, blocking a second reader | **No lock.** The JSON file DAL opens the archive with `File.OpenRead` (`FileShare.Read`) inside `using` blocks and releases it after reading (SDK `CDP4JsonFileDal/JsonFileDal.cs`, lines 520, 572 and 918 in 29.0.2). Writes hold the file only while `FileMode.Create` runs (line 315). The blocker for file-based sessions is the missing file DAL in SDKP, not locking. |
| 6 | Interrupt a script in a silent loop on Windows without killing the process | **Pass, with a kill fallback still needed.** See below. |

### Interrupt results

A reader thread in the kernel receives `{"cmd":"interrupt"}` and calls `signal.raise_signal(signal.SIGINT)`. Each case ran in a fresh kernel; "alive" means a follow-up `print` ran in the same process.

| Script | Result |
|---|---|
| `while True: pass` | interrupted in 26 ms, alive |
| `time.sleep(60)` | interrupted in 1 ms, alive |
| numpy hot loop | interrupted in 3 ms, alive |
| single long numpy call | interrupted when the C call returns, alive |
| `System.Threading.Thread.Sleep(30000)` (blocking .NET call) | **not interrupted**, kill took 3 ms |
| `input()` while stdin is the control channel | **not interrupted**, killed |

- `_thread.interrupt_main()` is **not enough on Windows**: it stops a pure-Python loop but does not wake `time.sleep`, which waits on the event set by the C SIGINT handler. `signal.raise_signal(SIGINT)` runs that handler and covers both.
- Blocking .NET calls cannot be interrupted. This includes every SDKP call written as `.GetAwaiter().GetResult()` (`open`, `openActiveIteration`, `write`). A long read or write can only be stopped by the kill fallback the plan already foresees.

## Other findings

- **BOM on stdin from .NET Framework.** `Process.StandardInput` writes a UTF-8 BOM before the first line when the host's `Console.InputEncoding` is UTF-8. In a WinExe with no console, the default is the OEM code page, so non-ASCII script text gets mangled instead. The host must wrap `StandardInput.BaseStream` in `new UTF8Encoding(false)` and set `StandardOutputEncoding` and `StandardErrorEncoding` to UTF-8. The child should run with `-u -X utf8` and strip a leading `﻿` from control messages.
- **pythonnet on 3.14.** pythonnet 3.2.1 works on CPython 3.14. Python 3.11 is still common on developer machines but is below SDKP's `>=3.12`, so environment discovery (phase 4) must filter by version.

## Consequences for later phases

- **Phase 2 (SDKP):** add cancellation to the blocking calls, either by passing a `CancellationToken` or by waiting on the task in short slices, so an interrupt can cancel a long read or write. Add a token login (`ProvideUserToken`) for `ExternalJwtBearer` and `LocalJwtBearer`, taking an access token without a refresh token.
- **Phase 2 (SDKP), version policy proposal:** SDKP keeps vendoring SDK DLLs, and every SDK bump in the IME raises a matching SDKP release whose minor version names the SDK version it bundles. The kernel reports both versions at start-up (phase 3, last item) and the IME refuses a different SDK major version.
- **Phase 3 (IME):** use a separate control pipe, as planned, because a shared stdin breaks `input()` and cannot interrupt it. Interrupt with `signal.raise_signal(SIGINT)` from a kernel thread, then kill after a timeout. Apply the stdio encoding rules above. Read iterations lazily.
- **Still open:** start-up time on a realistically large model, and a live OpenID check against a real identity provider. Neither changes the design.

## Spike kernel

The spike kernel is not product code; phase 3 replaces it.

```python
# Spike kernel: newline-delimited JSON on stdin; script output on stdout/stderr; control replies on stderr prefixed with \x1e.
import signal, sys, json, threading, queue, traceback
runs = queue.Queue()
def control(msg):
    sys.__stderr__.write("\x1e" + json.dumps(msg) + "\n"); sys.__stderr__.flush()
def reader():
    for line in sys.stdin:
        msg = json.loads(line.lstrip("﻿"))
        if msg["cmd"] == "interrupt":
            signal.raise_signal(signal.SIGINT)  # C handler: also wakes time.sleep, unlike _thread.interrupt_main
        else:
            runs.put(msg)
    runs.put(None)
threading.Thread(target=reader, daemon=True).start()
scope = {"__name__": "__main__"}
control({"event": "ready"})
while (msg := runs.get()) is not None:
    try:
        exec(compile(msg["code"], "<script>", "exec"), scope)
        control({"event": "finished"})
    except KeyboardInterrupt:
        control({"event": "interrupted"})
    except BaseException:
        traceback.print_exc()
        control({"event": "failed"})
```

Start it with `python.exe -u -X utf8 kernel.py`, send `{"cmd":"run","code":"..."}` or `{"cmd":"interrupt"}` one per line, and read the `\x1e`-prefixed lines on stderr for `ready`, `finished`, `interrupted` and `failed`.
