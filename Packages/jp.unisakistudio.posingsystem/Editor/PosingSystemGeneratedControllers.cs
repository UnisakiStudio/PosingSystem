#if NDMF && MODULAR_AVATAR
using System;
using System.Collections.Generic;
using System.Linq;
using jp.unisakistudio.posingsystem;
using nadena.dev.modular_avatar.core;
using nadena.dev.ndmf;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace jp.unisakistudio.posingsystemeditor
{
    internal static class PosingSystemGeneratedControllers
    {
        const string MissingSelection = "USSPS_VR_MissingSelection_";
        internal static bool IsMissingSelection(AnimatorTransition transition) =>
            transition && transition.name.StartsWith(MissingSelection, StringComparison.Ordinal);

        // Do this on the temporary copy, before rebuilding the ordinary menu/desktop lookups.
        // The marker identifies our entry even if a state was renamed in the saved controller.
        static void RemoveMissingSelections(AnimatorController controller)
        {
            var machine = controller.layers.FirstOrDefault(l => l.name == "USSPS_LocomotionType")?.stateMachine;
            if (!machine) return;
            var entries = machine.entryTransitions;
            var old = entries.Where(IsMissingSelection).Select(t => t.destinationState).ToHashSet();
            if (old.Count == 0) return;
            machine.entryTransitions = entries.Where(t => !IsMissingSelection(t)).ToArray();
            machine.states = machine.states.Where(s => !old.Contains(s.state)).ToArray();
        }

        // A saved local menu number can outlive the pose that supplied it. Keep the
        // original number, but encode the same motion as OFF instead of defaulting
        // to Standing. Do not take over remote playback or desktop selection.
        static void AddMissingSelections(AnimatorController controller, GameObject avatar)
        {
            var machine = controller.layers.FirstOrDefault(l => l.name == "USSPS_LocomotionType")?.stateMachine;
            if (!machine) return;
            var entries = machine.entryTransitions;
            var valid = avatar.GetComponentsInChildren<PosingSystem>(true)
                .Where(p => p.defines != null && BelongsTo(p, avatar) && PosingSystemHierarchy.BlockingParent(p.transform, avatar.transform) == null)
                .SelectMany(p => p.defines).Where(d => d?.animations != null)
                .SelectMany(d => d.animations.Where(a => a != null && a.enabled && a.typeParameterValue > 0)
                    .Select(a => (d.paramName, d.locomotionTypeValue, a.typeParameterValue)))
                .ToLookup(x => (x.paramName, x.locomotionTypeValue), x => x.typeParameterValue);
            var guards = new List<AnimatorTransition>();
            foreach (var (menu, type, off) in new[] { ("SitShallow", 12, 11), ("SitDeep", 22, 21),
                         ("SitSleepUp", 32, 21), ("SitSleepDown", 33, 21) })
            {
                var original = entries.FirstOrDefault(t => t.conditions.Any(c => c.parameter == "LocomotionType" &&
                    c.mode == AnimatorConditionMode.Equals && c.threshold == off))?.destinationState;
                if (!original) continue;
                var encoded = entries.Where(t => t && t.destinationState).Select(t => t.conditions)
                    .Where(cs => cs.Any(c => c.parameter == "LocomotionType" && c.mode == AnimatorConditionMode.Equals && c.threshold == type))
                    .SelectMany(cs => cs.Where(c => c.parameter == menu && c.mode == AnimatorConditionMode.Equals))
                    .Select(c => (int)c.threshold);
                var values = valid[(menu, type)].Intersect(encoded).OrderBy(v => v).ToArray();
                var state = machine.AddState(MissingSelection + menu);
                state.writeDefaultValues = original.writeDefaultValues;
                state.motion = original.motion;
                // Reuse every sync byte and the local standing flag, including 8-bit variants.
                state.behaviours = original.behaviours;
                var entry = new AnimatorTransition { name = MissingSelection + menu, destinationState = state };
                entry.AddCondition(AnimatorConditionMode.If, 0, "IsLocal");
                entry.AddCondition(AnimatorConditionMode.Equals, 1, "VRMode");
                entry.AddCondition(AnimatorConditionMode.Equals, type, "LocomotionType");
                entry.AddCondition(AnimatorConditionMode.NotEqual, 0, menu);
                entry.conditions = entry.conditions.Concat(values.Select(value => new AnimatorCondition {
                    mode = AnimatorConditionMode.NotEqual, threshold = value, parameter = menu
                })).ToArray();
                guards.Add(entry);

                void Leave(string key, int value)
                {
                    var exit = state.AddExitTransition(false);
                    exit.hasExitTime = false;
                    exit.duration = 0;
                    exit.AddCondition(AnimatorConditionMode.NotEqual, value, key);
                }
                Leave("LocomotionType", type);
                Leave("VRMode", 1);
                // Clearing the menu is handled by the type change. A real selection
                // must work immediately, even if multiple products leave gaps.
                for (int i = 0; i < values.Length; ++i)
                {
                    int first = values[i];
                    while (i + 1 < values.Length && values[i + 1] == values[i] + 1) ++i;
                    var exit = state.AddExitTransition(false);
                    exit.hasExitTime = false;
                    exit.duration = 0;
                    exit.AddCondition(AnimatorConditionMode.Greater, first - 1, menu);
                    exit.AddCondition(AnimatorConditionMode.Less, values[i] + 1, menu);
                }
            }
            // An old prebuild may still have an entry for the removed pose.
            machine.entryTransitions = guards.Concat(entries).ToArray();
        }

        // The three thresholds are independently editable (and may already be saved
        // in VRChat). A deeper group can be active even when the next one is not.
        // Re-enter the existing dispatcher so lock, VirtualLove, fix and sleep keep
        // their usual priority. Existing exits retain precedence on ordinary inputs.
        internal static void AddMissingHeightExits(AnimatorController controller)
        {
            var machine = controller.layers.FirstOrDefault(l => l.name == "USSPS_GroupSwitch")?.stateMachine;
            if (!machine) return;
            var states = machine.states.Select(s => s.state).Where(s => s).ToArray();
            var entry = states.FirstOrDefault(s => s.name == "Entry");
            if (!entry) return;

            void EnsureExit(string from, string classifier)
            {
                var state = states.FirstOrDefault(s => s.name == from);
                if (!state) return;
                bool HasExit(AnimatorStateTransition edge)
                {
                    if (edge.destinationState != entry) return false;
                    var conditions = edge.conditions;
                    return conditions.Length == 1 && conditions[0].parameter == classifier &&
                        conditions[0].mode == AnimatorConditionMode.Greater && conditions[0].threshold == 0f;
                }
                if (state.transitions.Any(HasExit)) return;
                var exit = state.AddTransition(entry);
                exit.hasExitTime = false;
                exit.exitTime = 0;
                exit.duration = 0;
                exit.hasFixedDuration = true;
                exit.AddCondition(AnimatorConditionMode.Greater, 0, classifier);
            }

            EnsureExit("Standing", "USSPS_IsDeep");
            EnsureExit("Standing", "USSPS_IsSleep");
            EnsureExit("SitShallow", "USSPS_IsSleep");
        }

        // Cloning an owned prebuild preserves both user poses and old built-in transitions.
        // Only match the old built-in edges. Running this on a current graph is a no-op.
        internal static void UpgradePoseTransitions(AnimatorController controller)
        {
            static bool Matches(AnimatorCondition c, string parameter, AnimatorConditionMode mode, float value)
                => c.parameter == parameter && c.mode == mode && c.threshold == value;
            static bool OldMenuEdge(AnimatorStateTransition edge, string from, bool deep)
            {
                var terms = edge.conditions;
                if (from != "DefaultProne")
                    return edge.destinationState?.name == "DefaultProne" && terms.Length == 1 &&
                        Matches(terms[0], from, AnimatorConditionMode.Equals, 0);
                string target = deep ? "SitDeep" : "SitSleepDown";
                return edge.destinationState?.name == target && terms.Length == (deep ? 1 : 2) &&
                    terms.Any(c => Matches(c, target, AnimatorConditionMode.NotEqual, 0)) &&
                    (deep || terms.Any(c => Matches(c, "SitSleepUp", AnimatorConditionMode.Equals, 0)));
            }

            foreach (var layer in controller.layers)
            {
                bool deep = layer.name == "USSPS_SitDeepSwitch";
                bool sleep = layer.name == "USSPS_SitSleepSwitch";
                bool fixedPose = layer.name == "USSPS_TypeFix";
                if (!deep && !sleep && !fixedPose) continue;
                foreach (var child in layer.stateMachine.states)
                {
                    var state = child.state;
                    if (!state) continue;
                    var edges = state.transitions;
                    if (fixedPose && state.name == "Disable")
                    {
                        foreach (var edge in edges)
                        {
                            var name = edge.destinationState?.name;
                            if (name != "DownProneFix" && name != "SitSleepDownFix") continue;
                            var terms = edge.conditions;
                            if (terms.Length == 2 &&
                                terms.Any(c => Matches(c, "LocomotionTypeGroup", AnimatorConditionMode.Equals, 5)) &&
                                terms.Any(c => Matches(c, "USSPS_LastMenu", AnimatorConditionMode.Equals, 33)))
                                edge.AddCondition(name == "DownProneFix" ? AnimatorConditionMode.Equals :
                                    AnimatorConditionMode.NotEqual, 0, "SitSleepDown");
                        }
                    }
                    if (sleep && state.name == "SitSleepUp")
                    {
                        foreach (var edge in edges.Where(t => t.destinationState?.name == "SitSleepDown_Judge"))
                        {
                            var terms = edge.conditions;
                            if (terms.Length == 6 &&
                                terms.Any(c => c.parameter == "Grounded" && c.mode == AnimatorConditionMode.IfNot) &&
                                terms.Any(c => Matches(c, "SitSleepDown", AnimatorConditionMode.NotEqual, 0) ||
                                    Matches(c, "SitSleepUp", AnimatorConditionMode.NotEqual, 0)) &&
                                terms.Any(c => Matches(c, "VelocityY", AnimatorConditionMode.Greater, 1.99f)) &&
                                terms.Any(c => Matches(c, "VelocityZ", AnimatorConditionMode.Less, .01f)) &&
                                terms.Any(c => Matches(c, "VelocityZ", AnimatorConditionMode.Greater, -.01f)) &&
                                terms.Any(c => Matches(c, "VelocityX", AnimatorConditionMode.Less, .01f)))
                                edge.AddCondition(AnimatorConditionMode.Greater, -.01f, "VelocityX");
                        }
                    }
                    if (!(deep && (state.name == "DefaultProne" || state.name == "SitDeep")) &&
                        !(sleep && (state.name == "DefaultProne" || state.name == "SitSleepUp" || state.name == "SitSleepDown"))) continue;
                    // Never let a menu change in the previous group overwrite the new pose.
                    if (edges.Length < 2 || edges[1].destinationState?.name != "Disable" ||
                        !OldMenuEdge(edges[0], state.name, deep)) continue;
                    var exit = edges[1].conditions;
                    if (exit.Length != 1 || !Matches(exit[0], "LocomotionTypeGroup",
                        AnimatorConditionMode.NotEqual, deep ? 2 : 3)) continue;
                    (edges[0], edges[1]) = (edges[1], edges[0]);
                    state.transitions = edges;
                }
            }
        }

        internal static string SessionId
        {
            get
            {
                const string key = "USSPS.GeneratedControllers.Session";
                var id = SessionState.GetString(key, "");
                if (id.Length == 0) { id = Guid.NewGuid().ToString("N"); SessionState.SetString(key, id); }
                return id;
            }
        }
        internal static Session Current;
        internal static string OutputRootOverride;
        internal static bool IsGenerating => Current != null;
        internal static bool BelongsTo(Component component, GameObject avatar) =>
            component != null && component.GetComponentInParent<VRC.SDK3.Avatars.Components.VRCAvatarDescriptor>(true)?.gameObject == avatar;

        internal readonly struct Owner
        {
            internal readonly string Kind, Guid, GlobalId, Path;
            internal readonly GameObject Avatar;
            internal Owner(GameObject avatar)
            {
                Avatar = avatar;
                var stage = PrefabStageUtility.GetPrefabStage(avatar);
                Path = stage != null ? stage.assetPath : avatar.scene.path;
                Kind = stage != null ? "Prefabs" : string.IsNullOrEmpty(Path) ? "Unsaved" : "Scenes";
                Guid = Kind == "Unsaved" ? SessionId + "-" + avatar.scene.handle : AssetDatabase.AssetPathToGUID(Path);
                if (string.IsNullOrEmpty(Guid)) throw new InvalidOperationException(PosingSystemLocalization.Text("生成先のシーンまたはPrefabを識別できません。"));
                GlobalId = GlobalObjectId.GetGlobalObjectIdSlow(avatar).ToString();
            }
            internal bool Matches(PosingSystemGeneratedAsset data)
            {
                if (data == null || data.formatVersion != 1 || data.ownerKind != Kind || data.ownerGuid != Guid) return false;
                if (data.editorSession == SessionId && data.ownerInstanceId == Avatar.GetInstanceID()) return true;
                return Kind != "Unsaved" && data.ownerGlobalId == GlobalId;
            }
            internal void Write(PosingSystemGeneratedAsset data)
            {
                data.ownerKind = Kind; data.ownerGuid = Guid; data.ownerGlobalId = GlobalId;
                data.editorSession = SessionId; data.ownerInstanceId = Avatar.GetInstanceID();
                data.ownerName = Avatar.name; data.ownerPath = Path;
                EditorUtility.SetDirty(data);
            }
        }

        internal static PosingSystemGeneratedAsset Metadata(Object asset)
        {
            var path = AssetDatabase.GetAssetPath(asset);
            return string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<PosingSystemGeneratedAsset>().SingleOrDefault();
        }

        internal static void Convert(PosingSystem ps, IAssetSaver destination, Action<IAssetSaver> convert)
        {
            using var languageScope = PosingSystemLocalization.ForInspector(ps);
            if (Current != null) throw new InvalidOperationException(PosingSystemLocalization.Text("ポーズ生成の再入を検出しました。"));
            using var defaults = PosingSystemControllerGeneration.BeginDefaultScope(ps.GetAvatar()?.gameObject);
            using var session = new Session(ps, destination);
            Current = session;
            try { session.Prepare(); convert(session); session.Commit(); }
            finally { Current = null; }
        }

        internal static void EnsureBase(PosingSystem ps)
        {
            if (Current == null) { Convert(ps, null, _ => EnsureBase(ps)); return; }
            var merge = PosingSystemConverter.GetCommonMergeAnimator(ps, true);
            if (merge == null || !(merge.animator is AnimatorController controller))
                throw new InvalidOperationException(PosingSystemLocalization.Text("共通ポージングAnimatorがありません。"));
            // Prepare has already cloned the complete mutable graph and shared it within this avatar.
            controller.layers = controller.layers.Where(l => l.name != "USSPS_IsDefault").ToArray();
        }

        internal static void EnsureBreathing(PosingSystem ps)
        {
            if (!PosingSystemFeatureUtility.UsesBreathing(ps)) return;
            if (Current == null) { Convert(ps, null, _ => EnsureBreathing(ps)); return; }
            var merge = PosingSystemConverter.GetAdditiveBreathingMergeAnimator(ps, true);
            if (merge == null || !(merge.animator is AnimatorController controller))
                throw new InvalidOperationException(PosingSystemLocalization.Text("呼吸用ポージングAnimatorが見つかりません。"));
            if (!Current.IsTemporaryAsset(controller))
                throw new InvalidOperationException(PosingSystemLocalization.Text("呼吸用Controllerを生成用コピーへ分離できませんでした。"));
        }

        // The converter receives an in-memory saver even for prebuilds. Only after successful
        // conversion are reachable objects persisted. No file is allocated during an NDMF build.
        internal sealed class Session : IAssetSaver
        {
            readonly PosingSystem ps;
            readonly GameObject avatar;
            readonly IAssetSaver destination;
            readonly Dictionary<ModularAvatarMergeAnimator, RuntimeAnimatorController> original = new();
            readonly Dictionary<Object, Object> copies = new();
            readonly HashSet<Object> temporary = new();
            readonly HashSet<Object> retained = new();
            readonly HashSet<AnimatorController> roots = new();
            readonly List<Object> repairs = new();
            internal void TrackRepair(Object obj) => repairs.Add(obj);
            AnimatorController mainSource, main;
            PosingSystemGeneratedAsset existing;
            bool committed;
            bool optimizeDesktopSelection;
            bool oneFrameSelection;
            bool preserveCustomController;
            internal Session(PosingSystem system, IAssetSaver saver)
            {
                ps = system; destination = saver;
                avatar = ps.GetAvatar() != null ? ps.GetAvatar().gameObject : null;
                if (avatar == null) throw new InvalidOperationException(PosingSystemLocalization.Text("導入先アバターが見つかりません。"));
                if (EditorUtility.IsPersistent(avatar))
                    throw new InvalidOperationException(PosingSystemLocalization.Text("Project内のPrefabを直接変更できません。シーン内のアバター、またはPrefab編集モードでプレビルドしてください。"));
            }

            internal void Prepare()
            {
                using var sample = PosingSystemProfiling.Sample("Posing: Session.Prepare");
                foreach (var merge in avatar.GetComponentsInChildren<ModularAvatarMergeAnimator>(true).Where(m => BelongsTo(m, avatar)))
                    original[merge] = merge.animator;
                var systems = avatar.GetComponentsInChildren<PosingSystem>(true)
                    .Where(p => BelongsTo(p, avatar) && !p.GetComponentsInParent<Transform>(true).Any(t => t.CompareTag("EditorOnly"))).ToArray();
                var mainMerges = systems.Select(p => PosingSystemConverter.GetCommonMergeAnimator(p, true))
                    .Where(m => BelongsTo(m, avatar)).Distinct().ToArray();
                mainSource = mainMerges.Select(m => m.animator as AnimatorController)
                    .FirstOrDefault(c => c != null && !c.layers.Any(l => l.name == "USSPS_IsDefault") && !PosingSystemControllerGeneration.IsStandardTemplate(c)) ??
                    mainMerges.Select(m => m.animator as AnimatorController).FirstOrDefault(c => c != null);
                if (mainSource == null)
                    throw PosingSystemDiagnostics.Failure(mainMerges.Length == 0 ? "PS010" : "PS013",
                        mainMerges.Length == 0 ? "有効な共通ポージングAnimatorが見つかりません。" :
                        "共通ポージングAnimatorの参照からAnimator Controllerを読み込めません。",
                        "共通ポージングAnimatorの有効状態・EditorOnlyタグ・MA Merge Animatorの参照を確認してください。調整済みの生成ファイルは保持してください。",
                        ps);
                existing = Metadata(mainSource);
                PosingSystemControllerGeneration.MarkOwnedPrebuild(avatar, existing, mainMerges);

                var breathing = systems.Where(PosingSystemFeatureUtility.UsesBreathing)
                    .Select(p => PosingSystemConverter.GetAdditiveBreathingMergeAnimator(p, true))
                    .Where(m => BelongsTo(m, avatar)).Distinct().ToArray();
                foreach (var merge in mainMerges.Concat(breathing))
                    if (!original.ContainsKey(merge)) original[merge] = merge.animator;
                var breathSource = breathing.Select(m => m.animator as AnimatorController)
                    .FirstOrDefault(c => c != null && AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(c)) !=
                        PosingSystemConverter.DefaultAdditiveBreathingControllerGuid) ??
                    breathing.Select(m => m.animator as AnimatorController).FirstOrDefault(c => c != null);
                var sources = new List<AnimatorController> { mainSource };
                if (breathSource != null) sources.Add(breathSource);
                // Include previously generated feature controllers, but never another tool's controllers.
                if (existing != null && existing.controllers != null) sources.AddRange(existing.controllers.Where(c => c != null));
                using var compiled = PosingSystemControllerGeneration.TryCreate(avatar, mainSource);
                preserveCustomController = existing != null ? existing.preserveCustomController :
                    compiled == null && !PosingSystemControllerGeneration.IsStandardTemplate(mainSource);
                var cloneSources = compiled == null ? sources : sources.Where(c => c != mainSource).ToList();
                var previousPath = destination == null && existing != null ? AssetDatabase.GetAssetPath(existing) : null;
                foreach (var pair in PosingSystemControllerGraph.Clone(cloneSources))
                {
                    // Clone clears temporary flags. Preserve the saved subasset's visibility
                    // on prebuild so that cloning alone cannot manufacture a changed generation.
                    if (previousPath != null && pair.Key.hideFlags == HideFlags.HideInHierarchy &&
                        AssetDatabase.GetAssetPath(pair.Key) == previousPath)
                        pair.Value.hideFlags = HideFlags.HideInHierarchy;
                    copies.Add(pair.Key, pair.Value);
                    temporary.Add(pair.Value);
                }
                if (compiled != null)
                {
                    PosingSystemControllerGeneration.MarkCompiled(avatar, mainMerges);
                    if (copies.ContainsKey(mainSource))
                        throw new InvalidOperationException("Another controller unexpectedly references the reference template graph.");
                    copies.Add(mainSource, compiled.Controller);
                    temporary.UnionWith(compiled.Objects.Values);
                    // Session takes ownership, including unreachable objects that must be cleaned up.
                    compiled.Objects.Clear();
                }
                foreach (var source in sources) roots.Add((AnimatorController)copies[source]);
                main = (AnimatorController)copies[mainSource];
                RemoveMissingSelections(main);
                oneFrameSelection = PosingSystemOneFrameSelection.Restore(main) ||
                    PosingSystemControllerGeneration.ShouldUseOneFrame(avatar, mainMerges);
                optimizeDesktopSelection = PosingSystemDesktopSelection.Restore(main) ||
                    PosingSystemControllerGeneration.ShouldOptimize(avatar, mainMerges);
                // Older prebuilds retain their own template graph. Upgrade the cloned copy only.
                if (compiled == null && (!preserveCustomController ||
                    PosingSystemControllerGeneration.ShouldOptimize(avatar, mainMerges)))
                    UpgradePoseTransitions(main);
                foreach (var merge in mainMerges) merge.animator = main;
                if (breathSource != null)
                    foreach (var merge in breathing) merge.animator = (AnimatorController)copies[breathSource];
                foreach (var merge in original.Keys)
                    if (merge != null && original[merge] != null && copies.TryGetValue(original[merge], out var clone))
                        merge.animator = (RuntimeAnimatorController)clone;
                // Main/breathing roles must be shared even if legacy inputs were inconsistent.
                foreach (var merge in mainMerges) merge.animator = main;
                if (breathSource != null)
                    foreach (var merge in breathing) merge.animator = (AnimatorController)copies[breathSource];
            }

            public void SaveAsset(Object obj) { if (obj != null && !EditorUtility.IsPersistent(obj)) temporary.Add(obj); }
            public bool IsTemporaryAsset(Object obj) => obj == null || !EditorUtility.IsPersistent(obj);
            public Object CurrentContainer => null;
            public IEnumerable<Object> GetPersistedAssets() => Array.Empty<Object>();

            internal void Commit()
            {
                using var sample = PosingSystemProfiling.Sample("Posing: Session.Commit");
                if (oneFrameSelection) PosingSystemOneFrameSelection.Apply(main, SaveAsset);
                else if (optimizeDesktopSelection) PosingSystemDesktopSelection.Apply(main, SaveAsset);
                // After the desktop passes, which restore the conditions they saved before rebuilding their own.
                PosingSystemSleepSwitchExit.Apply(main);
                if (!preserveCustomController || optimizeDesktopSelection || oneFrameSelection)
                {
                    AddMissingHeightExits(main);
                    AddMissingSelections(main, avatar);
                }
                var merges = avatar.GetComponentsInChildren<ModularAvatarMergeAnimator>(true)
                    .Where(m => BelongsTo(m, avatar) && m.animator is AnimatorController c && (temporary.Contains(c) || roots.Contains(c))).ToArray();
                var controllers = merges.Select(m => (AnimatorController)m.animator).Distinct().ToArray();
                var graph = PosingSystemControllerGraph.Collect(controllers,
                    o => PosingSystemControllerGraph.IsGraphObject(o) && !EditorUtility.IsPersistent(o));
                temporary.UnionWith(graph);
                if (destination != null)
                {
                    foreach (var obj in graph) destination.SaveAsset(obj);
                    // NullAssetSaver leaves valid build objects in memory. They belong to the caller.
                    temporary.ExceptWith(graph);
                    retained.UnionWith(graph);
                    committed = true;
                    return;
                }

                var owner = new Owner(avatar);
                var reusable = owner.Matches(existing) && PosingSystemGraphReuse.OwnsControllers(existing, mainSource);
                var previousControllers = reusable ? existing.controllers : Array.Empty<AnimatorController>();
                var remap = new Dictionary<Object, Object>();
                var used = new HashSet<AnimatorController>();
                foreach (var controller in controllers)
                {
                    var old = controller == main ? (reusable ? mainSource : null) :
                        previousControllers.FirstOrDefault(c => c != mainSource && !used.Contains(c) && c.name == controller.name);
                    if (old == null) continue;
                    used.Add(old); remap[controller] = old;
                }
                Dictionary<Object, Object> targets;
                using (PosingSystemProfiling.Sample("Posing: Session.Match"))
                    targets = reusable ? PosingSystemGraphReuse.Match(graph, existing, remap) : remap;
                // Skip the write only if the entire result (including the controller roots,
                // their assignments and ownership) already exists. Changed roots still get Undo.
                if (reusable && targets.Count == graph.Count && controllers.Length == previousControllers.Length &&
                    existing.editorSession == SessionId && existing.ownerInstanceId == avatar.GetInstanceID() &&
                    existing.ownerGlobalId == owner.GlobalId && existing.ownerPath == owner.Path &&
                    existing.ownerName == avatar.name && existing.preserveCustomController == preserveCustomController &&
                    controllers.Select(c => targets[c]).SequenceEqual(previousControllers) &&
                    merges.All(m => original.TryGetValue(m, out var old) && old == targets[m.animator] &&
                        PrefabUtility.GetCorrespondingObjectFromSource(m)?.animator != old) &&
                    controllers.All(c => PosingSystemGraphReuse.SameController(c, targets)) &&
                    !HasLoadedUsers(AssetDatabase.GetAssetPath(existing), avatar))
                {
                    foreach (var merge in merges) merge.animator = original[merge];
                    committed = true;
                    return;
                }
                // No project-wide scan was needed for a read-only match. Before any
                // write, detach the entire graph if another owner still uses this file.
                using (PosingSystemProfiling.Sample("Posing: HasOtherUsers"))
                    if (reusable && HasOtherUsers(existing, avatar))
                    {
                        reusable = false;
                        remap.Clear();
                        targets.Clear();
                    }
                var path = reusable ? AssetDatabase.GetAssetPath(existing) : NewPath(owner, avatar.name);
                if (string.IsNullOrWhiteSpace(path))
                    throw new InvalidOperationException(PosingSystemLocalization.Text("[PosingSystem] 生成Motionの保存先AnimatorControllerが永続アセットではありません。"));
                var backups = remap.Values.ToDictionary(o => o, o => EditorJsonUtility.ToJson(o));
                var metadataBackup = reusable ? EditorJsonUtility.ToJson(existing) : null;
                var added = new List<Object>();
                var isNew = !reusable;
                PosingSystemGeneratedAsset metadata = existing;
                try
                {
                    if (isNew)
                    {
                        main.name = PosingSystemEditor.SanitizeAssetFileName(avatar.name, "Avatar");
                        AssetDatabase.CreateAsset(main, path);
                        if (AssetDatabase.GetAssetPath(main) != path)
                            throw new InvalidOperationException(PosingSystemLocalization.Text("[PosingSystem] 生成Motionの保存先AnimatorControllerが永続アセットではありません。"));
                        added.Add(main);
                        metadata = ScriptableObject.CreateInstance<PosingSystemGeneratedAsset>();
                        metadata.name = "Posing System ownership";
                        metadata.assetId = Guid.NewGuid().ToString("N");
                        AssetDatabase.AddObjectToAsset(metadata, main); added.Add(metadata);
                    }
                    foreach (var obj in graph)
                        if (!targets.ContainsKey(obj) || obj is AnimatorController)
                            PosingSystemControllerGraph.Remap(obj, targets);
                    foreach (var obj in graph)
                        if (!targets.ContainsKey(obj) && !EditorUtility.IsPersistent(obj))
                        { AssetDatabase.AddObjectToAsset(obj, path); added.Add(obj); }
                    // Keep old graph objects for Undo. Cleanup removes unreachable objects only when
                    // both Undo and Redo are empty and external references have been checked.
                    if (remap.Count > 0) Undo.RegisterCompleteObjectUndo(remap.Values.ToArray(), "ポーズのプレビルド");
                    foreach (var pair in remap) { EditorUtility.CopySerialized(pair.Key, pair.Value); EditorUtility.SetDirty(pair.Value); }
                    owner.Write(metadata);
                    metadata.preserveCustomController = preserveCustomController;
                    metadata.controllers = controllers.Select(c => remap.TryGetValue(c, out var value) ? (AnimatorController)value : c).ToArray();
                    metadata.committedUtc = DateTime.UtcNow.ToString("O");
                    EditorUtility.SetDirty(metadata);
                    // An object has its local id as soon as it is part of the asset, so the ids can
                    // normally be recorded before the file is written. Writing first and again
                    // afterwards saved the whole generated controller twice (seconds on every
                    // prebuild); that remains the fallback when an id is not available yet.
                    var generated = graph.Select(o => targets.TryGetValue(o, out var mapped) ? mapped : o).ToArray();
                    bool TryCollectIds(out HashSet<long> collected)
                    {
                        collected = new HashSet<long>(metadata.generatedLocalIds ?? Array.Empty<long>());
                        var complete = true;
                        foreach (var obj in generated)
                            if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(obj, out string _, out long localId) && localId != 0)
                                collected.Add(localId);
                            else complete = false;
                        return complete;
                    }
                    if (!TryCollectIds(out var ids))
                    {
                        AssetDatabase.SaveAssetIfDirty(metadata);
                        TryCollectIds(out ids);
                    }
                    metadata.currentObjectCount = generated.Length;
                    metadata.generatedLocalIds = ids.OrderBy(id => id).ToArray();
                    EditorUtility.SetDirty(metadata);
                    using (PosingSystemProfiling.Sample("Posing: Session.Save")) AssetDatabase.SaveAssetIfDirty(metadata);
                    foreach (var merge in merges)
                    {
                        var working = merge.animator;
                        var target = remap.TryGetValue(working, out var value) ? (RuntimeAnimatorController)value : working;
                        if (original.TryGetValue(merge, out var old)) merge.animator = old;
                        Undo.RecordObject(merge, "ポーズの生成物を割り当て");
                        merge.animator = target;
                        EditorUtility.SetDirty(merge);
                        if (PrefabUtility.IsPartOfPrefabInstance(merge)) PrefabUtility.RecordPrefabInstancePropertyModifications(merge);
                    }
                    committed = true;
                }
                catch
                {
                    foreach (var backup in backups) { EditorJsonUtility.FromJsonOverwrite(backup.Value, backup.Key); EditorUtility.SetDirty(backup.Key); }
                    if (metadataBackup != null) EditorJsonUtility.FromJsonOverwrite(metadataBackup, existing);
                    if (isNew && main != null && AssetDatabase.LoadMainAssetAtPath(path) == main) AssetDatabase.DeleteAsset(path);
                    else foreach (var obj in added.AsEnumerable().Reverse())
                        if (obj != null) { AssetDatabase.RemoveObjectFromAsset(obj); Object.DestroyImmediate(obj, true); }
                    if (!isNew)
                    {
                        try { EditorUtility.SetDirty(existing); AssetDatabase.SaveAssetIfDirty(existing); }
                        catch (Exception rollbackError)
                        { Debug.LogError("[PosingSystem] 生成失敗前のデータをメモリ上で復元しましたが、保存できません: " + rollbackError.Message); }
                    }
                    throw;
                }
            }

            public void Dispose()
            {
                using var sample = PosingSystemProfiling.Sample("Posing: Session.Dispose");
                if (!committed)
                {
                    foreach (var pair in original) if (pair.Key != null) pair.Key.animator = pair.Value;
                    for (int i = repairs.Count - 1; i >= 0; i--)
                        if (repairs[i] != null) Object.DestroyImmediate(repairs[i]);
                }
                // Include objects created by Animator APIs which do not explicitly call SaveAsset.
                var graph = PosingSystemControllerGraph.Collect(temporary.Where(o => o != null).ToArray(),
                    o => PosingSystemControllerGraph.IsGraphObject(o) && !EditorUtility.IsPersistent(o) && !retained.Contains(o));
                foreach (var obj in graph.Reverse()) if (obj != null) Object.DestroyImmediate(obj);
            }
        }

        internal static string NewPath(Owner owner, string name, bool forMove = false)
        {
            var root = OutputRootOverride ?? PosingSystemEditor.GetGeneratedFolderPath();
            var folder = root + "/" + owner.Kind + "/" + owner.Guid;
            if (root == "Assets" || root?.StartsWith("Assets/", StringComparison.Ordinal) == true)
            {
                PosingSystemEditor.EnsureAssetFolderExists(folder);
                if (AssetDatabase.IsValidFolder(folder))
                {
                    var path = AssetDatabase.GenerateUniqueAssetPath(folder + "/" +
                        PosingSystemEditor.SanitizeAssetFileName(name, "Avatar") + "_" + Guid.NewGuid().ToString("N") + ".controller");
                    if (!string.IsNullOrWhiteSpace(path)) return path;
                }
            }
            var message = PosingSystemLocalization.Format("保存先フォルダのパスを生成できませんでした。フォルダ「{0}」がプロジェクトに認識されているか確認してください。", folder);
            if (!forMove) throw new InvalidOperationException(message);
            // Saving the scene can still succeed. Leave this owner untouched and try again on the next save.
            Debug.LogWarning("[PosingSystem] " + PosingSystemLocalization.Format("生成物の移動を保留しました: {0}", message));
            return null;
        }

        internal static bool HasLoadedUsers(string path, GameObject avatar)
        {
            // The thumbnail preview is a temporary copy of the avatar, including its MA references.
            // Keep all other loaded copies authoritative, even when inactive or in an unsaved scene.
            var previewRoot = PosingSystemEditor.FindPreviewAvatarRoot();
            bool IsPreview(Component component) => previewRoot != null && component.transform.IsChildOf(previewRoot);

            foreach (var merge in Resources.FindObjectsOfTypeAll<ModularAvatarMergeAnimator>())
                if (!EditorUtility.IsPersistent(merge) && merge.gameObject.scene.IsValid() &&
                    !BelongsTo(merge, avatar) && !IsPreview(merge) && AssetDatabase.GetAssetPath(merge.animator) == path)
                    return true;
            foreach (var component in Resources.FindObjectsOfTypeAll<Component>())
            {
                if (component == null || component is Transform || EditorUtility.IsPersistent(component) ||
                    BelongsTo(component, avatar) || IsPreview(component)) continue;
                if (PosingSystemControllerGraph.References(component).Any(o => AssetDatabase.GetAssetPath(o) == path))
                    return true;
            }
            foreach (var obj in Resources.FindObjectsOfTypeAll<ScriptableObject>())
            {
                if (obj == null || obj is PosingSystemGeneratedAsset || obj is Editor || obj is EditorWindow ||
                    (EditorUtility.IsPersistent(obj) && !EditorUtility.IsDirty(obj))) continue;
                if (EditorUtility.CollectDependencies(new Object[] { obj }).Any(o => AssetDatabase.GetAssetPath(o) == path))
                    return true;
            }
            return false;
        }

        // Only one controller is cached, and only for the lifetime of this domain.
        // A clean result for a file belongs to its exact location and import hash.
        // Never use this optimization to authorize deletion or skip checking live users.
        static string checkedController, checkedGuid;
        static Dictionary<string, Hash128> independent = new(StringComparer.Ordinal);

        static PosingSystemGeneratedControllers()
        {
            void Invalidate(string path) => independent.Remove(path);
            CleanupAssetChanges.Changed += Invalidate;
            CleanupSaves.Changed += Invalidate;
            EditorSceneManager.sceneSaved += scene => Invalidate(scene.path);
        }

        internal static bool HasOtherUsers(PosingSystemGeneratedAsset metadata, GameObject avatar)
        {
            var path = AssetDatabase.GetAssetPath(metadata);
            if (HasLoadedUsers(path, avatar)) return true;
            var stage = PrefabStageUtility.GetPrefabStage(avatar);
            var ownerPath = stage != null ? stage.assetPath : avatar.scene.path;
            string guid = AssetDatabase.AssetPathToGUID(path);
            if (string.IsNullOrEmpty(guid)) return true;
            var same = path == checkedController && guid == checkedGuid;
            var previous = independent;
            var next = new Dictionary<string, Hash128>(same ? previous.Count : 0, StringComparer.Ordinal);
            var inspect = new List<string>();
            // Re-enumerate the project on every write. New and moved files, changed
            // dependencies, imports, and files with no usable hash require a fresh check.
            foreach (var asset in AssetDatabase.GetAllAssetPaths())
            {
                if (asset == path || asset == ownerPath ||
                    !(asset.StartsWith("Assets/", StringComparison.Ordinal) || asset.StartsWith("Packages/", StringComparison.Ordinal)) ||
                    AssetDatabase.IsValidFolder(asset)) continue;
                var hash = AssetDatabase.GetAssetDependencyHash(asset);
                if (hash.isValid) next[asset] = hash;
                if (!same || !hash.isValid || !previous.TryGetValue(asset, out var stored) || hash != stored)
                    inspect.Add(asset);
            }
            if (inspect.Count != 0 && AssetDatabase.GetDependencies(inspect.ToArray(), false).Contains(path))
                return true;
            checkedGuid = guid;
            checkedController = path;
            independent = next;
            return false;
        }
    }
}
#endif
