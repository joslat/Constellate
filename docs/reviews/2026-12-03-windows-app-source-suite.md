# Windows App suite on the current source

3 December 2026. The test assembly was built in Release from clean
`7b6032f71c9739fe74e936e60bc6b77243ff9580`. App, test, fixture, build
configuration and Relate source inputs were identical at integrated
`56e50d2ce5e9161689933403034a9f8556ba7468`. The staged App module SHA-256
was `5795A9707379569A10895620B88390FD082D4441EEE42AB066FA7AD3EE5DCCE3`.
Both runs used native Windows and the pinned local Relate binary.

## Results

The full staged run completed 638 cases in 758.943 seconds. It exited 1
with 636 passed, two failed, zero skipped, zero errors and zero unrun.
Both widths of the allowance chip test stopped at `CodingCreation`,
before showing the window. An isolated retry with its own external temp
directory reproduced both failures under the original setup.

The stage was missing the 103 native Copilot files present in the
relocated 669-file Windows kit. The corrected stage preserved all 157
top-level files, including the same App and test DLLs and launcher. It
added the manifest-verified native runtime from that kit. The exact two
allowance cases then passed, with exit 0 and stable pins. The tests open
the local SDK owner and exercise the chip headlessly. They assert zero
account-probe calls and no change to the ledger or coding state.

```powershell
pwsh -NoProfile -File .relate/app-rc-20261203-exact/Invoke-ExactAppSuite.ps1
pwsh -NoProfile -File .relate/app-rc-20261203-native-runtime/Invoke-ExactAppSuite.ps1 -AllowanceOnly
python .relate/app-rc-20261203-native-runtime/verify_composed_suite.py
```

The comparison matched exact class, method and parameterized test names.
It found passing evidence for 638 distinct App cases across the full
execution and the two-case retry. The full run's XML SHA-256 was
`76063628ADA4229FB8106EFCDF281EB83A44B5039C24DB0F573A6D733A3263DF`.
The retry XML SHA-256 was
`2EDD29A6286274A5395FC171AF3FA8A04F1D44E84A955E800BAC44261A1F709D`.
The two independent reviews checked the exact evidence. The original
failure, isolated reproduction, repaired retry and `composition.json`
remain in their respective ignored run directories.

## Scope

This is App component evidence across two runs. The current Windows
replay kit's relocation and direct query are covered separately. D9's
five-task human repeat, the fresh frozen recording, full Windows
confinement, macOS and release acceptance stay open. The suite required
no external model run or composer action.
[Windows kit evidence](2026-12-03-judge-snapshot-proof.md)
