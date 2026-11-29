# Posing System development

Use the primary checkout. The user has requested ongoing multilingual work on
`codex/v3.2.0-localization`, merging the released `main` through 3.1.4.
Commit author and committer must both be `UnisakiStudio <unisaki.studio@gmail.com>`;
retain all existing Git guards. Public release still needs explicit user approval.

For **every feature or fix with display text**, read `Tools/Localization/README.md`.
Update all advertised target languages, including Inspector feature descriptions,
tooltips, dialogs, diagnostics, generated menus and standalone setup UI. Check the
existing glossary/context and avoid inconsistent alternate names for the same
feature. Translate pose names as a complete set per language, preserving numbering
and direction conventions. AI-authored translations require contextual review;
external translation services require explicit user permission.

Edit authoritative `Tools/Localization/*.translations.json`, never generated JSON.
Rebuild catalogs and the standalone setup language helper, run the offline coverage
audit and affected tests, and report remaining omissions explicitly. English
fallback is not completed translation. Key changes require corresponding translation
updates. Preserve placeholders, tags, error codes, package/API names, paths, GUIDs,
serialized values, parameters, original/custom names and license storage.

Before release require zero unexplained missing translation keys, fresh generated
files, language switching and Japanese round-trip checks. Font/wrapping/RTL/Indic
visual verification is a separate release check and must not be inferred from JSON
coverage. Do not run unrelated expensive animator compiler suites for text-only work.

README, historical CHANGELOG and offline guides also require every advertised
language. Read `Tools/Documentation/README.md`, keep current UI terms and standard
pose names consistent, update the frozen source and affected translation paragraphs,
then regenerate and run both documentation gates. No prose fallback counts as a
completed document. Keep upcoming releases marked unreleased until actual publication.

## 3.2.1 rollover heading (2026-11-25)

User approved removing independent side-pose heading alignment after the paired Kawaii/Cool renders. The side now uses the center's canonical mirror frame, preserving its authored yaw; head centering/contact correction remain. `rolloverGenerationLogicVersion = 2` invalidates old prebuilds. Eight endpoint regressions fail with the previous generator and pass with this change; 83 rollover tests passed in PerfIT. Evidence: development workspace `Recordings/RolloverHeading_20261125`. All 30 changelogs updated; document generation and all three product gates pass. Terminology audit retains 18 pre-existing height-sync findings, with zero new findings. This commit is for `codex/v3.2.1-height-sync`; release/push remain separate. The Write Defaults fix on `codex/v3.2.0-localization` still needs integration before the complete 3.2.1 release.

2026-11-30: PosingSystem 3.3.0 uses the official manual website. Its translated product documentation consists of the Inspector changelogs. Keep development tests under Assets/PosingSystemTests, outside the released package.
