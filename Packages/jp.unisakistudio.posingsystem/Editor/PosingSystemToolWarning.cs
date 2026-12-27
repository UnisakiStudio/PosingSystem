using System;
using System.Collections.Generic;
using jp.unisakistudio.posingsystem;
using UnityEditor;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace jp.unisakistudio.posingsystemeditor
{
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
