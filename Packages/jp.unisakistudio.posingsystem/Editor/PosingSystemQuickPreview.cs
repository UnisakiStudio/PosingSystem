using System;
using System.Collections.Generic;
using System.Linq;
using jp.unisakistudio.posingsystem;
using nadena.dev.modular_avatar.core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace jp.unisakistudio.posingsystemeditor
{
    // The source stays active and unmodified. Only its Scene view visibility is borrowed.
    internal sealed class SceneAvatarPreview : IDisposable
    {
        private GameObject root;
        private GameObject[] originallyVisible;
        private AnimationModeDriver driver;
        public Animator Animator { get; private set; }
        public bool IsActive => Animator != null && driver != null && AnimationMode.InAnimationMode(driver);

        public void Start(Animator source, Animator model, string name)
        {
            root = new GameObject(name) { hideFlags = HideFlags.HideAndDontSave, tag = "EditorOnly" };
            root.SetActive(false);
            SceneManager.MoveGameObjectToScene(root, source.gameObject.scene);
            var clone = Object.Instantiate(model.gameObject, root.transform);
            // Edit-mode pose changes can leave the renderer using the previous skinning matrices.
            foreach (var renderer in clone.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                renderer.forceMatrixRecalculationPerRender = true;
            foreach (var child in clone.GetComponentsInChildren<Transform>(true))
                child.gameObject.hideFlags = HideFlags.HideAndDontSave;
            Animator = clone.GetComponent<Animator>();
            foreach (var behaviour in clone.GetComponentsInChildren<Behaviour>(true))
                if (behaviour != null && behaviour != Animator) behaviour.enabled = false;
            Animator.enabled = true;
            Animator.runtimeAnimatorController = null;
            Animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            clone.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
            clone.transform.localScale = source.transform.lossyScale;
            // Both read references by path, so the outfit bones are looked up before anything moves.
            var outfitBones = OutfitBones(clone);
            AttachBoneProxies(clone);
            AttachOutfitBones(outfitBones);
            clone.SetActive(true);
            root.SetActive(true);

            originallyVisible = source.GetComponentsInChildren<Transform>(true)
                .Select(t => t.gameObject).Where(go => !SceneVisibilityManager.instance.IsHidden(go)).ToArray();
            SceneVisibilityManager.instance.Hide(source.gameObject, true);
            driver = ScriptableObject.CreateInstance<AnimationModeDriver>();
            driver.hideFlags = HideFlags.HideAndDontSave;
            AnimationMode.StartAnimationMode(driver);
        }

        private static void AttachBoneProxies(GameObject clone)
        {
            // Bone Proxy is a build-time attachment, not a constraint. Disabling edit-time
            // behaviours alone leaves accessories in their unposed locations. Resolve all
            // clone-local references before changing the hierarchy, then preserve MA's
            // world-pose options in parent-before-child order.
            var attachments = clone.GetComponentsInChildren<ModularAvatarBoneProxy>(true).Select(proxy =>
            {
                proxy.ResolveReferences();
                return (proxy, target: proxy.target, position: proxy.transform.position, rotation: proxy.transform.rotation);
            }).Where(p => p.target != null && p.target.IsChildOf(clone.transform)).ToArray();
            foreach (var item in attachments)
                if (!item.target.IsChildOf(item.proxy.transform)) item.proxy.transform.SetParent(item.target, true);
            foreach (var item in attachments.OrderBy(p => p.proxy.GetComponentsInParent<Transform>(true).Length))
            {
                var transform = item.proxy.transform;
                if (transform.parent != item.target) continue;
                var mode = item.proxy.attachmentMode;
                if (mode == BoneProxyAttachmentMode.AsChildKeepWorldPose || mode == BoneProxyAttachmentMode.AsChildKeepPosition)
                    transform.position = item.position;
                else transform.localPosition = Vector3.zero;
                if (mode == BoneProxyAttachmentMode.AsChildKeepWorldPose || mode == BoneProxyAttachmentMode.AsChildKeepRotation)
                    transform.rotation = item.rotation;
                else transform.localRotation = Quaternion.identity;
                if (MatchesScale(item.proxy)) transform.localScale = Vector3.one;
            }
        }

        // "Match scale" exists since Modular Avatar 1.17.0, and this package also accepts older
        // versions: naming the field directly stopped every script of the project from compiling
        // there (CS1061). Without the field there is no such option to follow.
        private static readonly System.Reflection.FieldInfo BoneProxyMatchScale =
            typeof(ModularAvatarBoneProxy).GetField("matchScale");

        internal static bool MatchesScale(ModularAvatarBoneProxy proxy) =>
            BoneProxyMatchScale != null && BoneProxyMatchScale.FieldType == typeof(bool) && (bool)BoneProxyMatchScale.GetValue(proxy);

        // Merge Armature joins an outfit to the body at build time. Before that, the outfit's bones
        // follow the body only through a lock that runs while the component is enabled, and this
        // copy has its behaviours switched off: clothes and hair stayed in the T-pose while the body
        // took the pose. The pairs are Modular Avatar's own (prefix, suffix and nested outfits).
        private static (Transform body, Transform worn)[] OutfitBones(GameObject clone) =>
            clone.GetComponentsInChildren<ModularAvatarMergeArmature>(true)
                .Where(merge => merge.mergeTarget != null)
                .SelectMany(merge => merge.GetBonesMapping() ?? new List<(Transform, Transform)>())
                .Where(pair => pair.Item1 != null && pair.Item2 != null && pair.Item1.IsChildOf(clone.transform))
                .ToArray();

        // As the build does: each outfit bone becomes a child of its body bone and keeps the place
        // it has on the resting avatar. Bones only the outfit has stay with their outfit parent.
        private static void AttachOutfitBones((Transform body, Transform worn)[] pairs)
        {
            foreach (var (body, worn) in pairs)
                if (!body.IsChildOf(worn)) worn.SetParent(body, true);
        }

        public void Dispose()
        {
            try
            {
                if (driver != null && AnimationMode.InAnimationMode(driver))
                    AnimationMode.StopAnimationMode(driver);
            }
            finally
            {
                if (originallyVisible != null)
                    SceneVisibilityManager.instance.Show(originallyVisible.Where(go => go != null).ToArray(), false);
                originallyVisible = null;
                if (root != null) Object.DestroyImmediate(root);
                if (driver != null) Object.DestroyImmediate(driver);
                Animator = null;
            }
        }
    }

    [InitializeOnLoad]
    public static class PosingSystemQuickPreview
    {
        private static PosingSystem owner;
        private static PosingSystem.BaseAnimationDefine pose;
        private static SceneAvatarPreview preview;
        internal static Animator PreviewAnimator => preview?.Animator;
        private static string label;
        public static bool IsActive => owner != null && preview != null && preview.IsActive;
        public static bool IsPreviewing(PosingSystem ps, PosingSystem.BaseAnimationDefine entry) =>
            IsActive && owner == ps && ReferenceEquals(pose, entry);

        static PosingSystemQuickPreview()
        {
            AssemblyReloadEvents.beforeAssemblyReload += Stop;
            EditorApplication.quitting += Stop;
            EditorApplication.playModeStateChanged += _ => Stop();
            Selection.selectionChanged += Stop;
            Undo.undoRedoPerformed += Stop;
            EditorSceneManager.sceneSaving += (_, _) => Stop();
            EditorSceneManager.sceneClosing += (_, _) => Stop();
            SceneView.duringSceneGui += DrawSceneControls;
            EditorApplication.update += CheckLifetime;
        }

        public static bool Start(PosingSystem ps, PosingSystem.BaseAnimationDefine entry, string key,
            out string message, bool showScene = true)
        {
            Stop();
            message = "HumanoidのアバターとAnimationClipを指定してください。";
            var animator = ps?.GetAvatar()?.GetComponent<Animator>();
            if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode || ps == null ||
                animator == null || animator.avatar == null || !animator.isHuman ||
                entry?.animationClip is not AnimationClip clip || clip.legacy) return false;
            if (AnimationMode.InAnimationMode())
            { message = "アニメーション調整画面など、ほかのプレビューを終了してからお試しください。"; return false; }
            owner = ps; pose = entry; label = key;
            AnimationClip combined = null;
            try
            {
                preview = new SceneAvatarPreview();
                preview.Start(animator, animator, "_USSPS_QuickPreview");
                animator = preview.Animator;
                var position = animator.transform.position;
                var rotation = animator.transform.rotation;
                var scale = animator.transform.localScale;
                var sample = clip;
                if (!ps.UsesAutoPoseFor(entry) && entry.adjustmentClip != null)
                {
                    combined = Object.Instantiate(clip); combined.hideFlags = HideFlags.HideAndDontSave;
                    AdditiveCurveUtility.MultiplyRootQCurves(clip, entry.adjustmentClip, combined);
                    foreach (var binding in AnimationUtility.GetCurveBindings(entry.adjustmentClip).Where(b => !AdditiveCurveUtility.IsRootQBinding(b)))
                        AnimationUtility.SetEditorCurve(combined, binding, AdditiveCurveUtility.AddCurve(
                            AnimationUtility.GetEditorCurve(clip, binding) ?? new AnimationCurve(),
                            AnimationUtility.GetEditorCurve(entry.adjustmentClip, binding)));
                    sample = combined;
                }
                AnimationMode.BeginSampling();
                try { AnimationMode.SampleAnimationClip(animator.gameObject, sample, 0); }
                finally { AnimationMode.EndSampling(); }
                // Keep each scene avatar at its own placement, even when a clip has root curves.
                animator.transform.SetPositionAndRotation(position, rotation);
                animator.transform.localScale = scale;
                if (entry.isRotate) animator.transform.rotation *= Quaternion.Euler(0, entry.rotate, 0);
                if (ps.UsesAutoPoseFor(entry))
                    PosingSystemAutoPoseAdjustmentUtility.TryApplyDefinition(animator,
                        PosingSystemAutoPoseAdjustmentUtility.FindDefinition(ps, key, clip),
                        kneeSafety: PosingSystemAvatarAdjustmentUtility.GetKneeSafety(ps));
                else PosingSystemAvatarAdjustmentUtility.ApplyToAnimator(ps, animator);
                if (showScene)
                {
                    var view = SceneView.lastActiveSceneView ?? EditorWindow.GetWindow<SceneView>();
                    view.Focus();
                    var bounds = new Bounds(animator.transform.position + Vector3.up, Vector3.one * 2);
                    var renderers = animator.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray();
                    if (renderers.Length > 0) { bounds = renderers[0].bounds; foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds); }
                    view.Frame(bounds, false);
                }
                SceneView.RepaintAll();
                message = null;
                return true;
            }
            catch (Exception e) { message = "プレビューできませんでした。\n" + e.Message; Debug.LogException(e, ps); Stop(); return false; }
            finally { if (combined != null) Object.DestroyImmediate(combined); }
        }

        public static void Stop()
        {
            preview?.Dispose();
            preview = null;
            owner = null;
            pose = null;
            SceneView.RepaintAll();
        }

        private static void CheckLifetime()
        {
            if (preview != null && (owner == null || !owner.gameObject.scene.IsValid() || !IsActive || !owner.gameObject.activeInHierarchy)) Stop();
        }

        private static void DrawSceneControls(SceneView view)
        {
            if (!IsActive) return;
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
            { Stop(); Event.current.Use(); return; }
            Handles.BeginGUI();
            GUILayout.BeginArea(new Rect(12, 12, 300, 65), EditorStyles.helpBox);
            PosingSystemTextGUI.LayoutLabel(PosingSystemLocalization.Format("プレビュー中：{0}", label), EditorStyles.miniBoldLabel);
            if (PosingSystemTextGUI.LayoutButton(PosingSystemLocalization.Text("プレビューを終了（元の姿勢に戻す）"))) Stop();
            GUILayout.EndArea();
            Handles.EndGUI();
        }
    }
}
