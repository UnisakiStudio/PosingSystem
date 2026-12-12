#if NDMF && MODULAR_AVATAR
using System;
using System.Collections.Generic;
using System.Linq;
using jp.unisakistudio.posingsystem;
using nadena.dev.modular_avatar.core;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace jp.unisakistudio.posingsystemeditor
{
    // One successful Inspector prebuild, in this domain only. No persisted cache and
    // no changes to converter/NDMF paths. A failed or ambiguous check always rebuilds.
    internal static class PosingSystemPrebuildReuse
    {
        static WeakReference<PosingSystem> target;
        static Hash128 inputs, images;

        static PosingSystemPrebuildReuse() => Undo.undoRedoPerformed += Forget;
        internal static void Forget() => target = null;
        static bool Matches(PosingSystem ps) => ps && target != null &&
            target.TryGetTarget(out var owner) && ReferenceEquals(owner, ps);

        internal static bool CanReuse(PosingSystem ps)
        {
            if (!Matches(ps)) return false;
            using var sample = PosingSystemProfiling.Sample("Posing: Check prebuild");
            try
            {
                return Images(ps) == images && !PosingSystemConverter.IsPosingSystemDataUpdated(ps) &&
                    Snapshot(ps, out var current, out var path) && current == inputs &&
                    !PosingSystemGeneratedControllers.HasLoadedUsers(path, ps.GetAvatar().gameObject);
            }
            catch (Exception e) when (!(e is ExitGUIException)) { return false; }
        }

        internal static void Remember(PosingSystem ps)
        {
            Forget();
            using var sample = PosingSystemProfiling.Sample("Posing: Record prebuild");
            try
            {
                if (!Snapshot(ps, out inputs, out _)) return;
                images = Images(ps);
                target = new WeakReference<PosingSystem>(ps);
            }
            catch (Exception e) when (!(e is ExitGUIException)) { Forget(); }
        }

        // RenewAvatar replaces just the image references. Never bless other changes
        // made by an external build callback while it was taking screenshots.
        internal static void RememberImages(PosingSystem ps)
        {
            if (!Matches(ps)) return;
            try { images = Images(ps); }
            catch (Exception e) when (!(e is ExitGUIException)) { Forget(); }
        }

        static int Id(Object obj) => obj ? obj.GetInstanceID() : 0;

        static Hash128 Images(PosingSystem ps)
        {
            var value = new Hash128();
            value.Append(Id(ps.thumbnailPackObject));
            value.Append(ps.savedInstanceId ?? "");
            foreach (var layer in ps.defines)
                foreach (var pose in layer.animations) value.Append(Id(pose.previewImage));
            if (ps.overrideDefines != null)
                foreach (var pose in ps.overrideDefines) value.Append(Id(pose.previewImage));
            foreach (var item in ps.GetAvatar().GetComponentsInChildren<ModularAvatarMenuItem>(true))
                value.Append(Id(item.Control?.icon));
            return value;
        }

        static bool Snapshot(PosingSystem ps, out Hash128 value, out string path)
        {
            value = default;
            path = null;
            if (EditorApplication.isPlayingOrWillChangePlaymode || PosingSystemGeneratedControllers.IsGenerating ||
                EditorUtility.IsPersistent(ps) || !ps.gameObject.scene.IsValid() ||
                EditorSceneManager.IsPreviewScene(ps.gameObject.scene) || PrefabStageUtility.GetPrefabStage(ps.gameObject) != null)
                return false;
            var descriptor = ps.GetAvatar();
            var avatar = descriptor.gameObject;
            if (PosingSystemControllerGeneration.HasScope(avatar)) return false;
            var merge = PosingSystemConverter.GetCommonMergeAnimator(ps);
            if (!merge || !(merge.animator is AnimatorController main) ||
                PrefabUtility.GetCorrespondingObjectFromSource(merge)?.animator == main) return false;
            var data = PosingSystemGeneratedControllers.Metadata(main);
            var owner = new PosingSystemGeneratedControllers.Owner(avatar);
            if (!owner.Matches(data) || data.preserveCustomController ||
                data.editorSession != PosingSystemGeneratedControllers.SessionId ||
                data.ownerInstanceId != avatar.GetInstanceID() || data.ownerGlobalId != owner.GlobalId ||
                data.ownerName != avatar.name || data.ownerPath != owner.Path ||
                !PosingSystemGraphReuse.OwnsControllers(data, main)) return false;
            path = AssetDatabase.GetAssetPath(main);
            value.Append(path);
            value.Append(Id(data));
            value.Append(data.committedUtc ?? "");
            value.Append((int)EditorUserBuildSettings.activeBuildTarget);
            value.Append(PosingSystemLocalization.Language);
            value.Append(PosingSystemGeneratedControllers.OutputRootOverride ?? "");

            // GetDefineSerializeJson is the source of truth for the saved settings.
            // Also cover unsaved edits, parent/child order, generated menu components
            // and merge assignments. Do not load the contents of other MA controllers.
            var roots = new HashSet<Object>(data.controllers);
            if (PosingSystemAvatarAdjustmentUtility.TryGetReferenceProfile(ps, out var profile)) roots.Add(profile);
            bool usesSurface = ps.defines.Any(layer => layer.animations.Any(p => p.enabled && p.isRollover));
            for (var parent = avatar.transform.parent; parent != null; parent = parent.parent)
                TransformState(ref value, parent);
            foreach (var component in avatar.GetComponentsInChildren<Component>(true))
            {
                if (!component) return false;
                value.Append(Id(component));
                if (component is Transform tr) TransformState(ref value, tr);
                else if (component is PosingSystem settings)
                {
                    if (settings != ps) return false;
                    AppendSettings(ref value, ps);
                    foreach (var obj in PosingSystemControllerGraph.References(ps))
                        if (obj is Motion || obj is AvatarMask || obj is PosingSystemAutoPoseCatalog)
                            roots.Add(obj);
                }
                else if (component is ModularAvatarMenuItem menu)
                {
                    using var serialized = new SerializedObject(menu);
                    var icon = serialized.FindProperty("Control.icon");
                    if (icon != null) icon.objectReferenceValue = null;
                    AppendProperties(ref value, serialized);
                }
                else if (component is Animator animator)
                {
                    value.Append(EditorJsonUtility.ToJson(animator));
                    if (animator.avatar) roots.Add(animator.avatar);
                }
                else if (usesSurface && component is SkinnedMeshRenderer skin)
                {
                    // Rollover support height uses BakeMesh, including blend shape weights.
                    value.Append(EditorJsonUtility.ToJson(skin));
                    if (skin.enabled && skin.gameObject.activeInHierarchy && skin.sharedMesh) roots.Add(skin.sharedMesh);
                }
                else if (component == descriptor || component is DuplicateEraser ||
                    component.GetType().Namespace == typeof(ModularAvatarMergeAnimator).Namespace ||
                    component.GetType().Namespace == typeof(PosingSystem).Namespace)
                    value.Append(EditorJsonUtility.ToJson(component));
            }

            // CollectDependencies can omit AnimatorStates (including their unsaved
            // edits). Use the same live graph as conversion, excluding Undo history.
            var graph = PosingSystemControllerGraph.Collect(roots,
                o => PosingSystemControllerGraph.IsGraphObject(o) || o is PosingSystemAutoPoseCatalog);
            graph.UnionWith(roots);
            var paths = new HashSet<string>(StringComparer.Ordinal);
            foreach (var obj in graph.OrderBy(Id))
            {
                value.Append(Id(obj));
                value.Append(EditorUtility.GetDirtyCount(obj));
                var asset = AssetDatabase.GetAssetPath(obj);
                if (!string.IsNullOrEmpty(asset) && paths.Add(asset))
                {
                    var hash = AssetDatabase.GetAssetDependencyHash(asset);
                    if (!hash.isValid) return false;
                    value.Append(ref hash);
                }
                // Include unsaved script edits to individual states and clips, even
                // when the asset's dependency hash has not yet been updated.
                using var serialized = new SerializedObject(obj);
                AppendProperties(ref value, serialized);
            }
            return true;
        }

        static void TransformState(ref Hash128 value, Transform tr)
        {
            value.Append(Id(tr));
            value.Append(Id(tr.parent));
            value.Append(tr.GetSiblingIndex());
            value.Append(tr.name);
            value.Append(tr.tag);
            value.Append(tr.gameObject.activeSelf ? 1 : 0);
            var p = tr.localPosition;
            var q = tr.localRotation;
            var s = tr.localScale;
            value.Append(ref p);
            value.Append(ref q);
            value.Append(ref s);
        }

        // Normalize only a private serialized copy. Never apply these edits to the
        // component. Image identity is tracked separately without reading pixels.
        static void AppendSettings(ref Hash128 value, PosingSystem ps)
        {
            using var serialized = new SerializedObject(ps);
            serialized.FindProperty("thumbnailPackObject").objectReferenceValue = null;
            serialized.FindProperty("savedInstanceId").stringValue = "";
            var layers = serialized.FindProperty("defines");
            for (int i = 0; i < layers.arraySize; i++)
                ClearImages(layers.GetArrayElementAtIndex(i).FindPropertyRelative("animations"));
            ClearImages(serialized.FindProperty("overrideDefines"));
            AppendProperties(ref value, serialized);

            static void ClearImages(SerializedProperty poses)
            {
                for (int i = 0; i < poses.arraySize; i++)
                    poses.GetArrayElementAtIndex(i).FindPropertyRelative("previewImage").objectReferenceValue = null;
            }
        }

        static void AppendProperties(ref Hash128 value, SerializedObject serialized)
        {
            bool clip = serialized.targetObject is AnimationClip;
            using var it = serialized.GetIterator();
            for (bool enter = true; it.Next(enter); enter = false)
            {
                // The SDK fall clips acquire these editor-only curve copies when
                // preview first reads them. The authored playback curves are still checked.
                if (clip && (it.name == "m_EditorCurves" || it.name == "m_EulerEditorCurves")) continue;
                var hash = it.contentHash;
                value.Append(ref hash);
            }
        }
    }
}
#endif
