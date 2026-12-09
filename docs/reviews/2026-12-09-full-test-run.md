# The full test run of 9 December 2026

Every test project of the solution, run one after another on the owner's Windows 11 PC with nothing else running,
on `integration/8dec-f` at `5173e13`, which became `main` that day. Started 8 December 22:56, finished
9 December 00:11 (Central European Time). The build: 0 warnings, 0 errors.

**4,382 passed, 0 failed, 28 skipped.** The 19 skipped hooks tests create symbolic links, which this Windows account
may not do; the app's 9 skipped tests are marked skipped in the code.

The summary line of each `dotnet test` run, as printed:

```text
Constellate.Budget.Tests: Passed!  - Failed:     0, Passed:   248, Skipped:     0, Total:   248, Duration: 23 s
Constellate.Checks.Tests: Passed!  - Failed:     0, Passed:    31, Skipped:     0, Total:    31, Duration: 182 ms
Constellate.Contracts.Tests: Passed!  - Failed:     0, Passed:   486, Skipped:     0, Total:   486, Duration: 589 ms
Constellate.Memory.Tests: Passed!  - Failed:     0, Passed:    59, Skipped:     0, Total:    59, Duration: 23 s
Constellate.Mind.Host.Tests: Passed!  - Failed:     0, Passed:   491, Skipped:     0, Total:   491, Duration: 5 m 37 s
Constellate.Mind.Tests: Passed!  - Failed:     0, Passed:     6, Skipped:     0, Total:     6, Duration: 30 ms
Constellate.Recorder.Ahp.Tests: Passed!  - Failed:     0, Passed:   591, Skipped:     0, Total:   591, Duration: 1 m 15 s
Constellate.Recorder.Hooks.Tests: Passed!  - Failed:     0, Passed:  1048, Skipped:    19, Total:  1067, Duration: 7 m 55 s
Constellate.Store.Relate.Tests: Passed!  - Failed:     0, Passed:   374, Skipped:     0, Total:   374, Duration: 11 m 18 s
Constellate.App.Tests: Passed!  - Failed:     0, Passed:  1048, Skipped:     9, Total:  1057, Duration: 46 m 51 s
```

The script that ran them builds the solution once, then runs `dotnet test --no-build` on each project in
`tests/`, the app's last, and keeps each project's summary line.
## The later run of 9 December

After the stale-rule fix (a session is listed for the newest replaced revision it received, and two new tests), the
same script ran every project again on `integration/9dec-a` at `707145e`, which became `main`. Started 04:50,
finished 06:07. The build: 0 warnings, 0 errors.

**4,384 passed, 0 failed, 28 skipped.** The explorer's checks on the same commit: `check-model.mjs` 230 passed,
`check-browser.mjs` (headless Chrome) 279 passed, 0 failed;
`check-other-browsers.mjs` on `main` at `2af7523`, the same explorer: WebKit 27.2 9 of 9, Firefox 159.0 9 of 9.

```text
Constellate.Budget.Tests: Passed!  - Failed:     0, Passed:   248, Skipped:     0, Total:   248, Duration: 23 s
Constellate.Checks.Tests: Passed!  - Failed:     0, Passed:    31, Skipped:     0, Total:    31, Duration: 169 ms
Constellate.Contracts.Tests: Passed!  - Failed:     0, Passed:   486, Skipped:     0, Total:   486, Duration: 119 ms
Constellate.Memory.Tests: Passed!  - Failed:     0, Passed:    59, Skipped:     0, Total:    59, Duration: 23 s
Constellate.Mind.Host.Tests: Passed!  - Failed:     0, Passed:   491, Skipped:     0, Total:   491, Duration: 4 m 6 s
Constellate.Mind.Tests: Passed!  - Failed:     0, Passed:     6, Skipped:     0, Total:     6, Duration: 17 ms
Constellate.Recorder.Ahp.Tests: Passed!  - Failed:     0, Passed:   591, Skipped:     0, Total:   591, Duration: 1 m
Constellate.Recorder.Hooks.Tests: Passed!  - Failed:     0, Passed:  1048, Skipped:    19, Total:  1067, Duration: 6 m 54 s
Constellate.Store.Relate.Tests: Passed!  - Failed:     0, Passed:   375, Skipped:     0, Total:   375, Duration: 9 m 42 s
Constellate.App.Tests: Passed!  - Failed:     0, Passed:  1049, Skipped:     9, Total:  1058, Duration: 53 m 2 s
```