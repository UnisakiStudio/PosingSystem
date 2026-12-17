using System.Collections.Generic;
using System.Linq;
using jp.unisakistudio.posingsystem;
using UnityEditor;
using UnityEngine;

namespace jp.unisakistudio.posingsystemeditor
{
    internal sealed class PosingSystemDiagnosticsInspector
    {
        private List<PosingSystemDiagnostics.Issue> issues;
        private double nextCheck;
        private bool showNotes;
        private bool showMissing;
        private int recoverable;
        private bool missingSource;
        private int missing;
        private bool showPreferences;
        private int checkedRevision = -1;
        private int checkedTarget;
        private int checkedDirtyCount;
        private static readonly Dictionary<int, (System.Func<string> Render, bool OfferSupport)> failures = new();
        private readonly PosingSystemAvatarInspection avatarInspection = new();
        private string compilerMessage, compilerLanguage;
        private bool offerCompilerSupport;
        private int compilerRevision;
        internal void Stop() => avatarInspection.Stop();

        private void DrawPreferences(SerializedObject serialized, PosingSystem ps)
        {
            showPreferences = DrawBoxFoldout(showPreferences, PosingSystemLocalization.Text("警告の表示設定"));
            if (!showPreferences) return;
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                PosingSystemTextGUI.LayoutPropertyField(serialized.FindProperty("hideHierarchyWarnings"), new GUIContent(PosingSystemLocalization.Text("Hierarchyの警告マークを非表示")));
                if (PosingSystemEditorChangeUtility.Apply(serialized)) GUIUtility.ExitGUI();
                DrawWarningToggle(serialized, ps, PosingSystem.WarningType.All, "すべての警告・注意を非表示");
                DrawWarningToggle(serialized, ps, PosingSystem.WarningType.PrebuildNotRun, "プレビルド未実行の警告を非表示");
                DrawWarningToggle(serialized, ps, PosingSystem.WarningType.PrebuildOutOfDate, "プレビルド後の設定変更の警告を非表示");
                DrawWarningToggle(serialized, ps, PosingSystem.WarningType.Configuration, "ポーズ・アバター設定の注意を非表示");
                DrawWarningToggle(serialized, ps, PosingSystem.WarningType.AutoFootsteps, "自動足踏みに関する案内を非表示");
                PosingSystemTextGUI.LayoutLabelField(PosingSystemLocalization.Text("このポーズツールごとに保存します。エラー表示と、ビルド時に必要な再生成は有効なままです。"), EditorStyles.wordWrappedMiniLabel);
            }
        }

        private static void DrawWarningToggle(SerializedObject serialized, PosingSystem ps, PosingSystem.WarningType type, string label)
        {
            var before = ps.IsWarningIgnored(type);
            var after = PosingSystemTextGUI.LayoutToggleLeft(PosingSystemLocalization.Text(label), before);
            if (before == after) return;
            PosingSystemEditorChangeUtility.Commit(serialized);
            PosingSystemEditor.SetWarningIgnored(ps, type, after);
            serialized.Update();
        }

        internal List<PosingSystemDiagnostics.Issue> GetIssues(PosingSystem ps)
        {
            if (issues == null || checkedTarget != ps.GetInstanceID() || checkedDirtyCount != EditorUtility.GetDirtyCount(ps) ||
                checkedRevision != PosingSystemHierarchyBadge.Revision || EditorApplication.timeSinceStartup >= nextCheck)
            {
                issues = PosingSystemDiagnostics.Collect(ps);
                missing = issues.Count(IsMissing);
                recoverable = missing == 0 ? 0 : PosingSystemPoseRecovery.Count(ps);
                missingSource = missing > 1 && recoverable == 0 && PosingSystemPoseRecovery.CanEdit(ps) &&
                    !PosingSystemPoseRecovery.Original(ps);
                checkedTarget = ps.GetInstanceID();
                checkedDirtyCount = EditorUtility.GetDirtyCount(ps);
                checkedRevision = PosingSystemHierarchyBadge.Revision;
                // Object, asset and hierarchy edits invalidate immediately. Poll only as a fallback for untracked edits.
                nextCheck = EditorApplication.timeSinceStartup + 15;
            }
            return issues;
        }

        internal static void SetFailure(PosingSystem ps, string message)
        {
            if (ps == null) return;
            if (string.IsNullOrEmpty(message)) failures.Remove(ps.GetInstanceID());
            else failures[ps.GetInstanceID()] = (() => PosingSystemLocalization.TextMessage(message), true);
        }

        // Preferred: the caller renders from source keys in the language current at draw time.
        internal static void SetFailureRenderer(PosingSystem ps, System.Func<string> render, bool offerSupport = true)
        {
            if (ps == null) return;
            if (render == null) failures.Remove(ps.GetInstanceID());
            else failures[ps.GetInstanceID()] = (render, offerSupport);
        }

        internal void Draw(SerializedObject serialized, PosingSystem ps, System.Action repaint = null)
        {
            var failedCompilation = EditorUtility.scriptCompilationFailed && !EditorApplication.isCompiling;
            if (!failedCompilation) compilerMessage = null;
            else if (compilerMessage == null || compilerLanguage != PosingSystemLocalization.Language ||
                compilerRevision != PosingSystemSupportReport.CompilationRevision)
            {
                compilerRevision = PosingSystemSupportReport.CompilationRevision;
                compilerLanguage = PosingSystemLocalization.Language;
                var details = PosingSystemSupportReport.CompilerDetails(out var own, out var other, inspector: true);
                var failure = PosingSystemDiagnostics.CompilationFailure(ps, details, own, other);
                compilerMessage = failure.Message;
                offerCompilerSupport = failure.OfferStudioSupport;
            }
            avatarInspection.Request(ps.GetAvatar(), repaint);
            var showAvatarWarnings = !ps.IsWarningIgnored(PosingSystem.WarningType.Configuration);
            var allIssues = GetIssues(ps);
            var visibleWarnings = PosingSystemConverter.GetVisibleWarningsForInspector(ps, allIssues);
            var footstepsAvatar = PosingSystemConverter.GetAutoFootstepsWarningTarget(ps);
            var visibleIssues = PosingSystemDiagnostics.ForDisplay(allIssues).Where(i => i.Severity != MessageType.Warning ||
                (visibleWarnings & PosingSystem.WarningType.Configuration) != 0).ToList();
            var changed = GUI.changed;
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                var errors = visibleIssues.Count(i => i.Severity == MessageType.Error);
                if (failedCompilation) errors++;
                var warnings = visibleIssues.Count(i => i.Severity == MessageType.Warning);
                if ((visibleWarnings & (PosingSystem.WarningType.PrebuildNotRun | PosingSystem.WarningType.PrebuildOutOfDate)) != 0) warnings++;
                if (footstepsAvatar != null) warnings++;
                if (showAvatarWarnings) warnings += avatarInspection.Results.Count;
                PosingSystemTextGUI.LayoutLabelField(PosingSystemLocalization.Text("設定の確認"), Summary(errors, warnings));
                if (failedCompilation)
                {
                    PosingSystemTextGUI.LayoutHelpBox(compilerMessage, MessageType.Error);
                    if (offerCompilerSupport && PosingSystemTextGUI.LayoutButton(PosingSystemLocalization.Text("このエラーについて相談する")))
                        PosingSystemSupportReport.Open(compilerMessage, ps);
                }
                if (showAvatarWarnings)
                    foreach (var finding in avatarInspection.Results)
                    {
                        var action = finding.Code switch
                        {
                            "PS082" => PosingSystemLocalization.Text("対象のオブジェクトで Missing Script を確認し、元のスクリプトやパッケージを復元してください。"),
                            "PS083" or "PS085" => PosingSystemLocalization.Text("対象のメニュー項目を確認し、開く先のサブメニューを指定してください。"),
                            "PS074" => PosingSystemLocalization.Text(PosingSystemDiagnostics.RolloverClipAction),
                            _ => ""
                        };
                        PosingSystemTextGUI.LayoutHelpBox("[" + finding.Code + "] " + finding.Label + " × " + finding.Count + "\n" + finding.Detail + (action.Length == 0 ? "" : "\n" + action), MessageType.Warning);
                        if (finding.Count > 1)
                        {
                            using (new EditorGUILayout.HorizontalScope())
                            {
                                if (GUILayout.Button("◀", GUILayout.Width(36))) finding.Index = (finding.Index + finding.Count - 1) % finding.Count;
                                GUILayout.Label((finding.Index + 1) + " / " + finding.Count);
                                if (GUILayout.Button("▶", GUILayout.Width(36))) finding.Index = (finding.Index + 1) % finding.Count;
                            }
                        }
                        if (finding.Target != null && PosingSystemTextGUI.LayoutButton(PosingSystemLocalization.Format("対象を選択（{0}）", finding.Code)))
                        {
                            Selection.activeObject = finding.Target;
                            EditorGUIUtility.PingObject(finding.Target);
                            GUIUtility.ExitGUI();
                        }
                    }
                if (missing > 0 && (visibleIssues.Any(IsMissing) || visibleIssues.Any(i => i.Code == "PS070" || i.Code == "PS092")))
                    DrawPoseRecovery(serialized, ps);
                foreach (var issue in visibleIssues)
                    if (issue.Severity != MessageType.Info && (missing <= 1 || showMissing || !IsMissing(issue)))
                        DrawIssue(ps, issue);
                if (footstepsAvatar != null)
                {
                    PosingSystemTextGUI.LayoutHelpBox(PosingSystemLocalization.Text("Auto-Footstepsがオンです。ポーズ中に足が勝手に足踏みして、姿勢が崩れることがあります。"), MessageType.Warning);
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        var style = new GUIStyle(GUI.skin.button) { wordWrap = true };
                        if (PosingSystemTextGUI.LayoutButton(PosingSystemLocalization.Text("Auto-Footstepsをオフにする"), style))
                        {
                            Undo.RecordObject(footstepsAvatar, "Disable auto footsteps");
                            footstepsAvatar.autoFootsteps = false;
                            PosingSystemEditorChangeUtility.MarkChanged(footstepsAvatar);
                            GUIUtility.ExitGUI();
                        }
                        DrawHideWarningButton(ps, PosingSystem.WarningType.AutoFootsteps, style);
                    }
                }
                if ((visibleWarnings & PosingSystem.WarningType.PrebuildNotRun) != 0)
                {
                    PosingSystemTextGUI.LayoutHelpBox(PosingSystemLocalization.Text("まだプレビルドしていません。"), MessageType.Warning);
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        var style = new GUIStyle(GUI.skin.button) { wordWrap = true };
                        PosingSystemPrebuildInspector.DrawUpdateButton(serialized, ps, PosingSystemPrebuildInspector.GetState(ps),
                            new GUIContent(PosingSystemLocalization.Text("プレビルドする")), style);
                        DrawHideWarningButton(ps, PosingSystem.WarningType.PrebuildNotRun, style);
                    }
                }
                if ((visibleWarnings & PosingSystem.WarningType.PrebuildOutOfDate) != 0)
                    DrawPrebuildWarning(ps, PosingSystem.WarningType.PrebuildOutOfDate, "プレビルド後に設定が変更されています。「プレビルドを更新」で現在の設定を反映してください。");
                if (visibleIssues.Any(i => i.Severity == MessageType.Info))
                {
                    showNotes = DrawBoxFoldout(showNotes, PosingSystemLocalization.Format("注意・補足を確認（{0}件）", visibleIssues.Count(i => i.Severity == MessageType.Info)));
                    if (showNotes) foreach (var issue in visibleIssues.Where(i => i.Severity == MessageType.Info)) DrawIssue(ps, issue);
                }
                if (failures.TryGetValue(ps.GetInstanceID(), out var renderFailure))
                {
                    var failure = renderFailure.Render();
                    PosingSystemTextGUI.LayoutHelpBox(PosingSystemLocalization.Text("前回の処理は完了していません。") + "\n" + failure, MessageType.Error);
                    if (renderFailure.OfferSupport && (!failedCompilation || offerCompilerSupport) && PosingSystemTextGUI.LayoutButton(PosingSystemLocalization.Text("このエラーについて相談する"))) PosingSystemSupportReport.Open(failure, ps);
                    if (PosingSystemTextGUI.LayoutButton(PosingSystemLocalization.Text("前回の失敗内容をコピー"))) EditorGUIUtility.systemCopyBuffer = failure;
                    if (PosingSystemTextGUI.LayoutButton(PosingSystemLocalization.Text("前回の失敗表示を閉じる"))) SetFailure(ps, null);
                }
                if (PosingSystemTextGUI.LayoutButton(PosingSystemLocalization.Text("設定を再確認"))) { avatarInspection.Stop(); compilerMessage = null; issues = null; nextCheck = 0; PosingSystemHierarchyBadge.Invalidate(ps); }
                DrawPreferences(serialized, ps);
            }
            GUI.changed = changed;
        }

        private static bool IsMissing(PosingSystemDiagnostics.Issue issue) =>
            issue.Code == "PS025" || issue.Code == "PS073";

        private void DrawPoseRecovery(SerializedObject serialized, PosingSystem ps)
        {
            if (missing > 1)
                showMissing = DrawBoxFoldout(showMissing, PosingSystemLocalization.Format(
                    "アニメーションが見つからないポーズが{0}件あります。", missing));
            if (recoverable == 0)
            {
                if (missingSource)
                    PosingSystemTextGUI.LayoutHelpBox(PosingSystemLocalization.Text(
                        "復元元が見つかりません。商品が正しくインストールされているか確認してください。"), MessageType.Warning);
                return;
            }
            PosingSystemTextGUI.LayoutHelpBox(PosingSystemLocalization.Text(
                "商品の初期設定から空の参照だけを復元します。変更は元に戻せます。"), MessageType.Warning);
            if (!PosingSystemTextGUI.LayoutButton(PosingSystemLocalization.Format(
                "標準ポーズのアニメーションを復元（{0}件）", recoverable), new GUIStyle(GUI.skin.button) { wordWrap = true })) return;
            PosingSystemEditorChangeUtility.Commit(serialized);
            PosingSystemPoseRecovery.Restore(ps);
            serialized.Update();
            issues = null;
            GUIUtility.ExitGUI();
        }

        internal static string Summary(int errors, int warnings)
        {
            if (errors > 0) return errors == 1 ? PosingSystemLocalization.Text("1件のエラー") : PosingSystemLocalization.Format("{0}件のエラー", errors);
            if (warnings > 0) return warnings == 1 ? PosingSystemLocalization.Text("1件の注意") : PosingSystemLocalization.Format("{0}件の注意", warnings);
            return PosingSystemLocalization.Text("検出できる設定エラーはありません");
        }

        private static bool DrawBoxFoldout(bool expanded, string label)
        {
            // Reserve space for the foldout arrow inside the surrounding help box.
            using (new EditorGUI.IndentLevelScope())
                return PosingSystemTextGUI.LayoutFoldout(expanded, label, true);
        }

        private static void DrawHideWarningButton(PosingSystem ps, PosingSystem.WarningType type, GUIStyle style)
        {
            if (!PosingSystemTextGUI.LayoutButton(PosingSystemLocalization.Text("この警告を今後表示しない"), style)) return;
            PosingSystemEditor.SetWarningIgnored(ps, type, true);
            GUIUtility.ExitGUI();
        }

        private static void DrawPrebuildWarning(PosingSystem ps, PosingSystem.WarningType type, string message)
        {
            PosingSystemTextGUI.LayoutHelpBox(PosingSystemLocalization.Text(message), MessageType.Warning);
            if (PosingSystemInspectorGUI.Link("この警告を今後表示しない"))
            {
                PosingSystemEditor.SetWarningIgnored(ps, type, true);
                GUIUtility.ExitGUI();
            }
        }

        private static void DrawIssue(PosingSystem ps, PosingSystemDiagnostics.Issue issue)
        {
            PosingSystemTextGUI.LayoutHelpBox(issue.Message, issue.Severity);
            if (issue.CanRepairParameter && PosingSystemTextGUI.LayoutButton(PosingSystemLocalization.Text(
                issue.Context is VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionParameters
                    ? PosingSystemParameterConflicts.Copy : PosingSystemParameterConflicts.Fix)))
            {
                PosingSystemParameterConflicts.Repair(ps, issue);
                GUIUtility.ExitGUI();
            }
            if (issue.Context != null && PosingSystemTextGUI.LayoutButton(PosingSystemLocalization.Format("対象を選択（{0}）", issue.Code)))
            {
                Selection.activeObject = issue.Context;
                EditorGUIUtility.PingObject(issue.Context);
                GUIUtility.ExitGUI();
            }
        }
    }
}
