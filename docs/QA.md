# V13 regression / 回归测试（2026-12-26）

- Fresh build from local original, 34 hook recipes. Compared 2,723 managed method instruction streams against the installed V13: no differences, including branch targets and local variable types.
- Clean-copy installer and uninstall test: successful install, exact original hash restored, helper removed.
- Seven logic suites: 7/7 pass, covering demography, economic integration, economy model, geography, rank, rank view, tier balance. The isolated console harness stops Constants initialization after the two calendar rates, before engine-only initialization. Never ships its test DLL.
- Actual Unity game QA clone: 167 nations, correct total-GDP and GDP-per-capita first rows, ranking switch / filter / detail / close, bounded row pool, modern population ratio, GDP damage, correctly applied native fiscal tax and no duplication, game clock advanced 11.008 seconds at normal speed with GDP changes. Screenshot comparison manually inspected.
- Previous V13 runtime probes: modern / generic geography both passed; modern map aggregate 74,371,949 -> 74,371,946 simulated people, city cell 180,000 vs remote 1; generic total 74,371,949 -> 74,371,948, city 174,560 vs remote 12; both geo-state and population round trip retained the exact sample values.
- Native menu tween warnings appeared during automated direct scene transition to the test map. The callback referenced MainMenu.TransitionButtonRowAnchors; simulation and rank assertions subsequently passed. This is not a clean zero-warning runtime claim.
- Limitations: only the supported game build and selected actual scenario were exercised. Long multi-hour play, every premade/custom map, future game updates, platform combinations and every older save have not been exhaustively verified. Real-map population ratios are estimates; generic geography uses existing terrain and settlement distances, not a real-world raster.

- Installer compatibility bug found: Windows PowerShell 5.1 cannot load the Mono-bundled Cecil 0.11.1 generic import method. Install/Test/Patch now require PowerShell 7 explicitly; no game modifications were made by the failed 5.1 attempt.

## Standalone Windows setup
- Detected the actual Steam library automatically. Recognized the earlier manually installed V13 without overwriting it.
- Clean clone: install, repeat installation, 7/7 logic suites, uninstall with exact original-file hash. Unsupported original and foreign MOD helper both correctly refused without mutation.
- EXE-generated native assembly compared with the tested V13: all 2,723 instruction streams, local types, branch targets and exception handler ranges match. Installer UI preview checked visually. No game binary embedded in setup. Mono.Cecil 0.11.6 net40 and own helper are embedded; third-party MIT license accessible in the UI. UAC fallback implemented, not exercised on a protected directory.
- Setup SHA-256: FF350D8819146780D6E248140EF658FBAB5F4BEDE48B6CE909ABE10340736766


## V13.1 localization
- Verified native enum: 15 selectable languages, 97 game text keys (including base Chinese), 36 installer strings (540 non-empty locale entries). Spanish/Latin Spanish share vocabulary but use separate number cultures.
- Actual Unity QA: 61 checks PASS across 15 languages, including dropdown live refresh, prestige and GDP title/opening. 45 real screenshots across rank, GDP and hover. Revised overlapping text in tier totals and population card, split economic status labels/values; re-rendered after fixes. Country names and map strings remain owned by the base game and can remain in the scenario's original language on mid-game switches. The test did not persist the user's language setting.
- WinForms setup: system language detection, explicit language menu using native language names, current selection and translated action/status/error messages. Previewed in all 15 languages and rechecked the final visible selector; English, Russian and Japanese glyph rendering verified. Technical fallback details may remain English.
- Main game native assembly differs from V13 only in StatsManager.SetupDropdown (localized menu call). 2723 instruction streams, branch targets, variable types and exception ranges match the V13.1 release-built native patch.
- 8/8 console test suites pass. Clean setup, V13 managed upgrade, repeated installation, and byte-exact uninstall verified. Earlier hand-installed V13 on owner's computer was migrated with verified original backup, then upgraded successfully. No public release.
- V13.1 EXE SHA-256: 892564395E659549FF3F934A0FE323D512F66F1C794114B82A883578CD77509C
