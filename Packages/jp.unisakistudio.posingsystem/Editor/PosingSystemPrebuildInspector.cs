using System;
using jp.unisakistudio.posingsystem;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace jp.unisakistudio.posingsystemeditor
{
    internal sealed class PosingSystemPrebuildInspector
    {
        internal enum BuildState { AvatarRequired, NotBuilt, Outdated, Ready }
        private readonly PosingSystemToolWarning toolWarning = new();
        private bool showImages;
        private bool showDetails;
        private PosingSystem checkedOwner;
        private Object checkedPack;
        private int checkedRevision;
        private bool deleteEnabled;

        // Only the Inspector may use the cached answer. Recheck after the confirmation
        // dialog, including inactive copies that may still be using the same thumbnails.
        private bool DeleteEnabled(PosingSystem ps)
        {
            if (checkedOwner != ps || checkedPack != ps.thumbnailPackObject ||
                checkedRevision != PosingSystemHierarchyBadge.Revision)
            {
                checkedOwner = ps;
                checkedPack = ps.thumbnailPackObject;
                checkedRevision = PosingSystemHierarchyBadge.Revision;
                deleteEnabled = CanDeleteThumbnailPack(ps);
            }
            return deleteEnabled;
        }

        internal static bool CanDeleteThumbnailPack(PosingSystem ps)
        {
            if (ps == null || EditorApplication.isPlaying || string.IsNullOrEmpty(ps.gameObject.scene.path) ||
                !(ps.thumbnailPackObject is PosingSystemThumbnailPack pack) || pack == null ||
                !AssetDatabase.IsMainAsset(pack) ||
                !AssetDatabase.GetAssetPath(pack).StartsWith("Assets/", System.StringComparison.Ordinal)) return false;
            var id = GlobalObjectId.GetGlobalObjectIdSlow(ps);
            if (id.targetObjectId == 0 || id.ToString() != ps.savedInstanceId) return false;
            return !PosingSystemEditor.OtherThumbnailUsers(ps).Any();
        }

        internal static bool TryDeleteThumbnailPack(PosingSystem ps)
        {
            if (!CanDeleteThumbnailPack(ps)) return false;
            if (!AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(ps.thumbnailPackObject))) return false;
            // Deleting a file is irreversible through Unity Undo. Do not record a dangling reference.
            PosingSystemEditor.DetachThumbnailPack(ps);
            PosingSystemEditorChangeUtility.MarkChanged(ps);
            return true;
        }

        // Called on request. Only schema paths from the current DTO can leave the editor,
        // never avatar, custom pose or asset names from either snapshot.
        internal static string ChangedInputs(PosingSystem ps)
        {
            try
            {
                var saved = JObject.Parse(ps.data);
                var current = JObject.Parse(PosingSystemConverter.GetDefineSerializeJson(ps, true));
                var paths = new List<string>();
                void Compare(JToken a, JToken b, string path)
                {
                    if (paths.Count >= 12 || JToken.DeepEquals(a, b)) return;
                    if (path == "featureSettings" && a?.Type == JTokenType.String && b.Type == JTokenType.String)
                    {
                        var left = a.Value<string>();
                        var right = b.Value<string>();
                        var leftStart = left.IndexOf('{');
                        var rightStart = right.IndexOf('{');
                        if (leftStart >= 0 && rightStart >= 0)
                        {
                            if (left.Substring(0, leftStart) != right.Substring(0, rightStart))
                                paths.Add(path + PosingSystemLocalization.Text("（生成方式）"));
                            Compare(JObject.Parse(left.Substring(leftStart)), JObject.Parse(right.Substring(rightStart)), path);
                            return;
                        }
                    }
                    if (b is JObject obj && a is JObject)
                    {
                        foreach (var p in obj.Properties())
                            Compare(a[p.Name], p.Value, path.Length == 0 ? p.Name : path + "." + p.Name);
                    }
                    else if (b is JArray rows && a is JArray oldRows && rows.Count == oldRows.Count)
                    {
                        for (int i = 0; i < rows.Count && paths.Count < 12; i++)
                            Compare(oldRows[i], rows[i], path + "[" + i + "]");
                    }
                    else paths.Add(path);
                }
                Compare(saved, current, "");
                return paths.Count == 0 ? PosingSystemLocalization.Text("保存された設定の形式・表記") : string.Join("\n", paths);
            }
            catch (JsonException) { return PosingSystemLocalization.Text("旧形式の保存データ（項目を比較できません）"); }
        }

        internal static BuildState GetState(PosingSystem ps)
        {
            var avatar = ps.GetAvatar();
            var animator = avatar == null ? null : avatar.GetComponent<Animator>();
            if (animator == null || animator.avatar == null || !animator.isHuman) return BuildState.AvatarRequired;
            if (string.IsNullOrEmpty(ps.data)) return BuildState.NotBuilt;
            return PosingSystemInspectionCache.IsUpdated(ps) ? BuildState.Outdated : BuildState.Ready;
        }

        internal void Draw(SerializedObject serialized, PosingSystem ps)
        {
            var state = GetState(ps);
            var note = new GUIStyle(EditorStyles.wordWrappedMiniLabel) { font = EditorStyles.standardFont, fontSize = 11 };
            var label = new GUIStyle(EditorStyles.boldLabel) { font = EditorStyles.boldFont, fontSize = 12, alignment = TextAnchor.MiddleLeft, wordWrap = true };
            var statusLabel = new GUIStyle(note) { alignment = TextAnchor.MiddleLeft, margin = new RectOffset(label.margin.left, label.margin.right, label.margin.top, label.margin.bottom) };
            var title = new GUIContent(PosingSystemLocalization.Text("プレビルド"));
            var status = state == BuildState.Ready ? "最新" : state == BuildState.Outdated ? "設定の更新あり" :
                state == BuildState.NotBuilt ? "未実行" : "アバターの設定が必要";
            var statusContent = new GUIContent(PosingSystemLocalization.Text(status));
            var update = new GUIContent(PosingSystemLocalization.Text("プレビルドを更新"));
            var updateStyle = new GUIStyle(GUI.skin.button) { wordWrap = true };
            var detailsLabel = PosingSystemLocalization.Text(showDetails ? "閉じる" : "詳細");
            var detailsStyle = PosingSystemInspectorGUI.Text(11);
            var titleWidth = Mathf.Max(76, PosingSystemTextGUI.MeasureWidth((title).text, label) + 4);
            var statusWidth = PosingSystemTextGUI.MeasureWidth((statusContent).text, statusLabel) + 4;
            var updateWidth = Mathf.Max(120, PosingSystemTextGUI.MeasureWidth((update).text, updateStyle));
            var detailsWidth = Mathf.Max(34, PosingSystemTextGUI.MeasureWidth((new GUIContent(detailsLabel)).text, detailsStyle) + 4);
            // currentViewWidth is stable during Layout/Repaint. Leave room for the
            // Inspector scrollbar, help-box padding and the surrounding margins.
            var availableWidth = Mathf.Max(80, EditorGUIUtility.currentViewWidth - 36 - EditorGUI.indentLevel * 15);
            var separateActions = titleWidth + statusWidth + updateWidth + detailsWidth + 24 > availableWidth;
            var changed = GUI.changed;
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                toolWarning.Draw(ps);
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (separateActions)
                    {
                        var wrappedTitleWidth = Mathf.Min(titleWidth, availableWidth * .45f);
                        var wrappedStatusWidth = Mathf.Max(20, availableWidth - wrappedTitleWidth - 8);
                        var headerHeight = Mathf.Max(24, PosingSystemTextGUI.MeasureHeight((title).text, label, wrappedTitleWidth), PosingSystemTextGUI.MeasureHeight((statusContent).text, statusLabel, wrappedStatusWidth));
                        PosingSystemTextGUI.LayoutLabel(title, label, GUILayout.Width(wrappedTitleWidth), GUILayout.Height(headerHeight));
                        PosingSystemTextGUI.LayoutLabel(statusContent, statusLabel, GUILayout.ExpandWidth(true), GUILayout.Height(headerHeight));
                    }
                    else
                    {
                        PosingSystemTextGUI.LayoutLabel(title, label, GUILayout.Width(titleWidth), GUILayout.Height(24));
                        PosingSystemTextGUI.LayoutLabel(statusContent, statusLabel, GUILayout.MinWidth(statusWidth), GUILayout.ExpandWidth(true), GUILayout.Height(24));
                        DrawUpdate(updateWidth, 24);
                        DrawDetails(24);
                    }
                }
                if (separateActions)
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        var wrappedUpdateWidth = Mathf.Min(updateWidth, Mathf.Max(40, availableWidth - detailsWidth - 8));
                        var actionHeight = Mathf.Max(24, PosingSystemTextGUI.MeasureHeight((update).text, updateStyle, wrappedUpdateWidth));
                        DrawUpdate(wrappedUpdateWidth, actionHeight);
                        GUILayout.FlexibleSpace();
                        DrawDetails(actionHeight);
                    }
                if (state == BuildState.AvatarRequired)
                    PosingSystemTextGUI.LayoutHelpBox(PosingSystemLocalization.Text("プレビルドを実行できません。Inspectorの「設定の確認」で、アバターの配置・Animator・Humanoidの設定を確認してください。"), MessageType.Info);
                if (showDetails)
                {
                if (state == BuildState.Outdated && PosingSystemTextGUI.LayoutButton(PosingSystemLocalization.Text("保存時から変わった項目を確認")))
                {
                    var paths = ChangedInputs(ps);
                    if (PosingSystemLocalization.Dialog("保存時と異なるプレビルドの設定項目", paths,
                        "この警告について相談する", "閉じる")) PosingSystemSupportReport.OpenPrebuild(paths);
                }
                PosingSystemTextGUI.LayoutLabel(PosingSystemLocalization.Text("設定を先に生成して、アバターのビルド時間を短縮します。"), note);
                using (new EditorGUILayout.HorizontalScope())
                {
                    using (new EditorGUI.DisabledScope(state != BuildState.Ready || ps.isIconDisabled || PosingSystemEditor.IsAndroidBuildTarget() || EditorApplication.isPlaying))
                    {
                        if (PosingSystemTextGUI.LayoutButton(new GUIContent(PosingSystemLocalization.Text("アイコンを撮り直す"), PosingSystemLocalization.Text("衣装や見た目を変えたときに使います。設定を変えたときはプレビルドしてください。")), GUILayout.Height(20)))
                        {
                            PosingSystemEditor.TryRenewAvatar(ps);
                            serialized.Update();
                            GUIUtility.ExitGUI();
                        }
                    }
                    if (PosingSystemTextGUI.LayoutButton(PosingSystemLocalization.Text(showImages ? "画像ファイル・補足を閉じる" : "画像ファイル・補足"), GUILayout.Height(20))) showImages = !showImages;
                }
                if (showImages)
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        using (new EditorGUI.DisabledScope(true))
                            PosingSystemTextGUI.LayoutObjectField(PosingSystemLocalization.Text("画像ファイル"), ps.thumbnailPackObject, typeof(PosingSystemThumbnailPack), false);
                        using (new EditorGUI.DisabledScope(!DeleteEnabled(ps)))
                        {
                            if (PosingSystemTextGUI.LayoutButton(PosingSystemLocalization.Text("削除"), GUILayout.Width(44)) && PosingSystemLocalization.Dialog(PosingSystemLocalization.Text("アイコン画像ファイルを削除"),
                                    PosingSystemLocalization.Text("生成済みの画像ファイルを削除します。削除後は「アイコンを撮り直す」で再生成できます。"), "削除する", "キャンセル"))
                            {
                                TryDeleteThumbnailPack(ps);
                                serialized.Update();
                            }
                        }
                    }
                    PosingSystemTextGUI.LayoutLabel(PosingSystemLocalization.Text("Modular Avatarで追加した衣装などは、アバターのビルド時に撮影し直したアイコンへ反映されます。"), note);
                }
            }
            }
            GUI.changed = changed;

            void DrawUpdate(float width, float height)
            {
                DrawUpdateButton(serialized, ps, state, update, updateStyle, GUILayout.Width(width), GUILayout.Height(height));
            }

            void DrawDetails(float height)
            {
                if (PosingSystemInspectorGUI.LinkLocalized(detailsLabel, GUILayout.Width(detailsWidth), GUILayout.Height(height))) showDetails = !showDetails;
            }
        }

        internal static void DrawUpdateButton(SerializedObject serialized, PosingSystem ps, BuildState state,
            GUIContent label, GUIStyle style, params GUILayoutOption[] options)
        {
            using (new EditorGUI.DisabledScope(state == BuildState.AvatarRequired || EditorApplication.isCompiling || EditorApplication.isPlaying || EditorUtility.scriptCompilationFailed))
            {
                if (!PosingSystemTextGUI.LayoutButton(label, style, options)) return;
                PosingSystemEditorChangeUtility.Commit(serialized);
                PosingSystemEditor.TryPrebuildAndRenew(ps);
                serialized.Update();
                GUIUtility.ExitGUI();
            }
        }
    }

    // VRCFury a3d3056 exposed animation references on every affected bone before
    // AAO cloned the controllers. ef7f6f6 moved those references past optimization.
    // This affects the thumbnail SDK callback, not the normal upload path.
    internal sealed class PosingSystemToolWarning
    {
        private const string FuryPackage = "com.vrcfury.vrcfury";
        private PosingSystem owner;
        private int revision;
        private double refreshAt;
        private string warningVersion;

        internal static bool Affected(string version) =>
            version is "1.1559.0" or "1.1560.0" or "1.1561.0";

        internal static string Title => PosingSystemLocalization.Text("ポーズ画像の更新に時間がかかるおそれがあります");
        internal static string Message(string version) => PosingSystemLocalization.Format(
            "VRCFury {0} と Avatar Optimizer を併用すると、大量の一時ファイルが作られ、Unity を長時間操作できなくなることがあります。\n先に ALCOM または VCC で VRCFury を 1.1562.0 以降に更新してください。", version);
        internal static string ContinueLabel => PosingSystemLocalization.Text("このまま続行");

        // Read the resolved package, not the VPM dependency range or a stale lock entry.
        internal static string Detect(PosingSystem ps)
        {
            if (ps == null || ps.isIconDisabled || PosingSystemEditor.IsAndroidBuildTarget()) return null;
            var version = PackageInfo.FindForAssetPath("Packages/" + FuryPackage)?.version;
            if (!Affected(version) || !HasImages(ps)) return null;
            var avatar = ps.GetAvatar();
            return avatar != null && UsesBothTools(avatar.gameObject) ? version : null;
        }

        private static bool HasImages(PosingSystem ps)
        {
            if (ps.overrideDefines?.Count > 0) return true;
            if (ps.defines != null)
                foreach (var group in ps.defines)
                    if (group?.animations?.Count > 0) return true;
            return false;
        }

        // Look up optional packages only on known affected versions. Both tools
        // process inactive children too. Their installation alone isn't sufficient.
        private static bool UsesBothTools(GameObject avatar)
        {
            var vf = Type.GetType("VF.Component.VRCFuryComponent, VRCFury");
            var aao = Type.GetType("Anatawa12.AvatarOptimizer.AvatarTagComponent, com.anatawa12.avatar-optimizer.runtime");
            if (vf == null || aao == null) return false;
            var optimizers = avatar.GetComponentsInChildren(aao, true);
            if (optimizers.Length == 0) return false;
            var features = avatar.GetComponentsInChildren(vf, true);
            if (features.Length == 0) return false;

            var removed = new HashSet<Transform>();
            foreach (var feature in features)
            {
                if (feature == null) continue;
                if (feature.GetType().FullName == "VF.Model.VRCFuryTest" && feature.gameObject == avatar) return false;
                if (feature.GetType().FullName == "VF.Model.VRCFury" && DeletesObject(feature))
                    removed.Add(feature.transform);
            }

            bool Included(Component component)
            {
                for (var t = component.transform; t != null && t != avatar.transform; t = t.parent)
                    if (t.CompareTag("EditorOnly") || removed.Contains(t)) return false;
                return true;
            }

            if (!Array.Exists(features, c => c != null && c.GetType().FullName != "VF.Model.VRCFuryDebugInfo" && Included(c)))
                return false;
            foreach (var component in optimizers)
            {
                if (component == null || !Included(component)) continue;
                // Early Make Children components are consumed before AAO's enable check.
                if (component.GetType().FullName == "Anatawa12.AvatarOptimizer.MakeChildren")
                {
                    using var serialized = new SerializedObject(component);
                    if (serialized.FindProperty("executeEarly")?.boolValue == true) continue;
                }
                return true;
            }
            return false;
        }

        private static bool DeletesObject(Component component)
        {
            static bool IsDelete(SerializedProperty p) => p?.propertyType == SerializedPropertyType.ManagedReference &&
                p.managedReferenceFullTypename == "VRCFury VF.Model.Feature.DeleteDuringUpload";
            using var serialized = new SerializedObject(component);
            if (IsDelete(serialized.FindProperty("content"))) return true;
            var legacy = serialized.FindProperty("config.features");
            if (legacy == null || !legacy.isArray) return false;
            for (var i = 0; i < legacy.arraySize; i++)
                if (IsDelete(legacy.GetArrayElementAtIndex(i))) return true;
            return false;
        }

        // Only the banner is cached. Recheck on every explicit action and resolve
        // the message in the current language even if the version hasn't changed.
        internal void Draw(PosingSystem ps)
        {
            var now = EditorApplication.timeSinceStartup;
            if (ps != owner || revision != PosingSystemHierarchyBadge.Revision || now >= refreshAt)
            {
                owner = ps;
                revision = PosingSystemHierarchyBadge.Revision;
                warningVersion = Detect(ps);
                refreshAt = now + 1;
            }
            if (warningVersion != null)
                PosingSystemTextGUI.LayoutHelpBox(Message(warningVersion), MessageType.Error);
        }

        internal static bool Confirm(string version)
        {
            if (Application.isBatchMode)
            {
                Debug.LogWarning("[PosingSystem] " + Message(version));
                return true;
            }
            var window = ScriptableObject.CreateInstance<Confirmation>();
            window.titleContent = new GUIContent(Title);
            window.minSize = new Vector2(480, 230);
            window.message = Message(version);
            window.ShowModal();
            return window.accepted;
        }

        private sealed class Confirmation : EditorWindow
        {
            internal bool accepted;
            internal string message;
            private Vector2 scroll;

            private void OnGUI()
            {
                var e = Event.current;
                // Only a deliberate Continue action can start a costly job.
                if (e.type == EventType.KeyDown &&
                    (e.keyCode == KeyCode.Escape || e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter))
                {
                    e.Use();
                    Close();
                    return;
                }
                using var text = PosingSystemTextGUI.BeginGUI(GetInstanceID(), position.width - 36, Repaint);
                using var panel = new EditorGUILayout.VerticalScope(EditorStyles.inspectorDefaultMargins);
                EditorGUILayout.Space(8);
                scroll = EditorGUILayout.BeginScrollView(scroll);
                PosingSystemTextGUI.LayoutHelpBox(message, MessageType.Error);
                EditorGUILayout.EndScrollView();
                using var actions = new EditorGUILayout.HorizontalScope();
                if (PosingSystemTextGUI.LayoutButton(PosingSystemLocalization.Text("キャンセル"), GUILayout.Height(28))) Close();
                if (PosingSystemTextGUI.LayoutButton(ContinueLabel, GUILayout.Height(28)))
                {
                    accepted = true;
                    Close();
                }
            }
        }
    }
}
