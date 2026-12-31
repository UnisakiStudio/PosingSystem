#if NDMF && MODULAR_AVATAR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace jp.unisakistudio.posingsystemeditor
{
    [InitializeOnLoad]
    internal static class PosingSystemGeneratedCleanup
    {
        internal sealed class Decision
        {
            internal string Path, Reason;
            internal bool DeleteFile;
            internal Object[] Unused = Array.Empty<Object>();
        }
        // Tests disable event-driven cleanup; they never sweep the user's open scene.
        internal static bool Suspend;
        static readonly HashSet<string> Pending = new();
        static PosingSystemGeneratedCleanup()
        {
            EditorSceneManager.sceneOpened += (scene, _) => Schedule(scene);
            EditorSceneManager.sceneSaved += OnSaved;
            EditorApplication.delayCall += () => {
                for (var i = 0; i < SceneManager.sceneCount; i++) Schedule(SceneManager.GetSceneAt(i));
            };
        }

        static void Schedule(Scene scene)
        {
            if (Suspend || !scene.IsValid() || !scene.isLoaded || string.IsNullOrEmpty(scene.path) ||
                EditorSceneManager.IsPreviewScene(scene)) return;
            var guid = AssetDatabase.AssetPathToGUID(scene.path);
            if (!Pending.Add(guid)) return;
            EditorApplication.delayCall += () => {
                if (Suspend) { Pending.Remove(guid); return; }
                Queue.Enqueue((scene, guid));
                if (Working) return;
                Working = true;
                EditorApplication.update += Step;
            };
        }

        // Opening or saving a scene must not synchronously sweep old projects. Keep only
        // one scan in flight, coalesce repeat requests and discard stale evidence.
        static readonly Queue<(Scene scene, string guid)> Queue = new();
        static IEnumerator<bool> work;
        internal static bool Working { get; private set; }

        internal static void Step()
        {
            try
            {
                if (work == null)
                {
                    var (scene, guid) = Queue.Peek();
                    work = Scan(scene, guid).GetEnumerator();
                }
                if (work.MoveNext()) return;
            }
            catch (Exception ex) { Debug.LogWarning("[PosingSystem] " + PosingSystemLocalization.Format("生成物の整理を保留しました: {0}", PosingSystemLocalization.TextMessage(ex.Message))); }
            work?.Dispose();
            work = null;
            Pending.Remove(Queue.Dequeue().guid);
            if (Queue.Count != 0) return;
            EditorApplication.update -= Step;
            Working = false;
        }

        internal static string[] NeedsInspection(string[] indexed, HashSet<string> inScene)
        {
            // Old releases did not record the number of current nodes. A live file
            // with no proven history can wait until the next successful conversion.
            // Never load all subassets just to discover whether a prune is needed.
            var history = Resources.FindObjectsOfTypeAll<PosingSystemGeneratedAsset>()
                .Where(d => d != null && d.currentObjectCount > 0 &&
                    d.generatedLocalIds?.Length > d.currentObjectCount)
                .Select(AssetDatabase.GetAssetPath).ToHashSet();
            return indexed.Where(p => !inScene.Contains(p) || history.Contains(p)).ToArray();
        }

        static bool OnlyGenerated(string path)
        {
            var contents = AssetDatabase.LoadAllAssetsAtPath(path);
            var owner = contents.OfType<PosingSystemGeneratedAsset>().SingleOrDefault();
            if (owner == null || owner.generatedLocalIds == null) return false;
            var ids = owner.generatedLocalIds.ToHashSet();
            return contents.All(o => o != null && (o == owner ||
                (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(o, out string _, out long id) && ids.Contains(id))));
        }

        static IEnumerable<bool> Scan(Scene scene, string guid)
        {
            bool Busy() => Suspend || !scene.IsValid() || !scene.isLoaded || scene.isDirty ||
                EditorApplication.isUpdating || EditorApplication.isCompiling ||
                EditorApplication.isPlayingOrWillChangePlaymode || PosingSystemGeneratedControllers.IsGenerating ||
                BuildPipeline.isBuildingPlayer || EditorUtility.scriptCompilationFailed;
            if (Busy() || AssetDatabase.AssetPathToGUID(scene.path) != guid) yield break;
            var indexed = IndexedPaths(guid);
            if (indexed.Length == 0) yield break;
            var candidates = NeedsInspection(indexed, AssetDatabase.GetDependencies(scene.path, false).ToHashSet());
            if (candidates.Length == 0 || GuardReason() != null || HasMissingScripts(scene)) yield break;

            var version = AssetDatabase.GlobalArtifactDependencyVersion;
            var changes = new HashSet<string>();
            bool Stale() => Busy() || changes.Count != 0 || version != AssetDatabase.GlobalArtifactDependencyVersion;
            void Changed(string path) => changes.Add(path);
            void Saved(Scene saved) => Changed(saved.path);
            CleanupAssetChanges.Changed += Changed;
            CleanupSaves.Changed += Changed;
            EditorSceneManager.sceneSaved += Saved;
            try
            {
                // A file with added user objects cannot be cleaned. Reject small
                // candidates now, before a project-wide query. For large controllers
                // first look for cheap proof of use (scene/prefab references).
                var eligible = new List<string>();
                var timer = System.Diagnostics.Stopwatch.StartNew();
                foreach (var path in candidates)
                {
                    var file = new System.IO.FileInfo(path);
                    if (!file.Exists || file.Length > 1024 * 1024 || OnlyGenerated(path)) eligible.Add(path);
                    if (timer.ElapsedMilliseconds < 6) continue;
                    yield return true;
                    if (Stale()) yield break;
                    timer.Restart();
                }
                candidates = eligible.ToArray();
                if (candidates.Length == 0 || Stale()) yield break;
                var external = new HashSet<string>();
                var pending = candidates.ToHashSet();
                var batch = new List<string>(32);
                var clock = System.Diagnostics.Stopwatch.StartNew();
                // Include the other candidates as possible referrers. Unity can report
                // a file as its own dependency, so check those paths separately.
                // Check scenes and prefabs first. They often prove a file is still
                // needed before we touch any large legacy controllers.
                var paths = AssetDatabase.GetAllAssetPaths();
                foreach (var path in paths.OrderBy(p => p.EndsWith(".unity", StringComparison.OrdinalIgnoreCase) ||
                             p.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase) ? 0 :
                             p.EndsWith(".controller", StringComparison.OrdinalIgnoreCase) ? 2 : 1))
                {
                    if (path != scene.path && !pending.Contains(path) &&
                        (path.StartsWith("Assets/") || path.StartsWith("Packages/")) && !AssetDatabase.IsValidFolder(path))
                        batch.Add(path);
                    if (batch.Count == 32 || (batch.Count > 0 && path.EndsWith(".controller", StringComparison.OrdinalIgnoreCase)))
                    {
                        external.UnionWith(AssetDatabase.GetDependencies(batch.ToArray(), false));
                        batch.Clear();
                        if (pending.All(external.Contains)) yield break;
                    }
                    if (clock.ElapsedMilliseconds < 6) continue;
                    yield return true;
                    if (Stale()) yield break;
                    clock.Restart();
                }
                if (batch.Count != 0) external.UnionWith(AssetDatabase.GetDependencies(batch.ToArray(), false));
                foreach (var path in candidates)
                {
                    foreach (var dep in AssetDatabase.GetDependencies(path, false))
                        if (dep != path) external.Add(dep);
                    if (clock.ElapsedMilliseconds < 6) continue;
                    yield return true;
                    if (Stale()) yield break;
                    clock.Restart();
                }
                foreach (var path in candidates)
                {
                    if (external.Contains(path)) continue;
                    yield return true;
                    // Never carry a deletion decision across an Editor update. Recheck
                    // owners, unsaved edits, Undo, imports and live references together.
                    bool Invalid() => Stale() || AssetDatabase.AssetPathToGUID(scene.path) != guid;
                    if (Invalid() || GuardReason() != null || HasMissingScripts(scene)) yield break;
                    if (VerifiedCandidates(guid, new[] { path }).Length == 0) continue;
                    var decision = AnalyzeVerified(scene.path, new[] { path }, external).Single();
                    if (!decision.DeleteFile && decision.Unused.Length == 0) continue;
                    if (Invalid() || GuardReason() != null) yield break;
                    Apply(decision);
                    changes.Remove(path);
                    version = AssetDatabase.GlobalArtifactDependencyVersion;
                }
            }
            finally
            {
                CleanupAssetChanges.Changed -= Changed;
                CleanupSaves.Changed -= Changed;
                EditorSceneManager.sceneSaved -= Saved;
            }
        }

        static bool HasMissingScripts(Scene scene) =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .Any(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) != 0);

        internal static void OnSaved(Scene scene)
        {
            try { UpdateSavedOwner(scene); }
            catch (Exception ex) { Debug.LogWarning("[PosingSystem] " + PosingSystemLocalization.Format("生成物の所有情報の更新を保留しました: {0}", PosingSystemLocalization.TextMessage(ex.Message))); }
        }

        static void UpdateSavedOwner(Scene scene)
        {
            if (Suspend || PosingSystemGeneratedControllers.IsGenerating || !scene.IsValid() ||
                !scene.isLoaded || string.IsNullOrEmpty(scene.path) || EditorSceneManager.IsPreviewScene(scene)) return;

            // Only assets generated in this Editor session can need a first-save move or an ID update.
            // Look up their owners before touching any MA references. Other avatars and third-party
            // controllers do not need to be opened when the user saves a scene.
            var session = PosingSystemGeneratedControllers.SessionId;
            foreach (var item in Resources.FindObjectsOfTypeAll<PosingSystemGeneratedAsset>())
            {
                if (item == null || item.formatVersion != 1 || item.editorSession != session ||
                    !EditorUtility.IsPersistent(item)) continue;
                var avatar = EditorUtility.InstanceIDToObject(item.ownerInstanceId) as GameObject;
                if (avatar == null || avatar.scene != scene) continue;
                var owner = new PosingSystemGeneratedControllers.Owner(avatar);
                bool firstSave = item.ownerKind == "Unsaved";
                if (!firstSave)
                {
                    if (item.ownerKind != owner.Kind || item.ownerGuid != owner.Guid) continue;
                    if (item.ownerGlobalId == owner.GlobalId && item.ownerName == avatar.name &&
                        item.ownerPath == owner.Path) continue;
                }

                var path = AssetDatabase.GetAssetPath(item);
                if (string.IsNullOrEmpty(path) || !avatar.GetComponentsInChildren<nadena.dev.modular_avatar.core.ModularAvatarMergeAnimator>(true)
                    .Any(m => m.animator != null && PosingSystemGeneratedControllers.BelongsTo(m, avatar) &&
                        AssetDatabase.GetAssetPath(m.animator) == path)) continue;
                if (firstSave)
                {
                    // Only relocate our own newly generated file. MoveAsset keeps its
                    // GUID and local IDs, including references from closed scenes and prefabs.
                    // A later write still has to check every user and detach if shared.
                    if (owner.Kind != "Scenes" || item.ownerGuid != session + "-" + scene.handle ||
                        !path.Contains("/Unsaved/" + item.ownerGuid + "/") || string.IsNullOrEmpty(item.assetId) ||
                        !PosingSystemGraphReuse.OwnsControllers(item, AssetDatabase.LoadMainAssetAtPath(path) as UnityEditor.Animations.AnimatorController) ||
                        PosingSystemGeneratedControllers.HasLoadedUsers(path, avatar)) continue;
                    var newPath = PosingSystemGeneratedControllers.NewPath(owner, avatar.name, forMove: true);
                    if (string.IsNullOrWhiteSpace(newPath)) continue;
                    var error = AssetDatabase.MoveAsset(path, newPath);
                    if (!string.IsNullOrEmpty(error)) { Debug.LogWarning("[PosingSystem] " + PosingSystemLocalization.Format("生成物の移動を保留しました: {0}", PosingSystemLocalization.TextMessage(error))); continue; }
                }
                owner.Write(item);
                AssetDatabase.SaveAssetIfDirty(item);
            }
            Schedule(scene);
        }

        internal static string[] Candidates(string sceneGuid) => VerifiedCandidates(sceneGuid, IndexedPaths(sceneGuid));

        static string[] IndexedPaths(string sceneGuid)
        {
            // Filter indexed paths before loading subassets. The generated root may have moved.
            var sceneDirectory = "/Scenes/" + sceneGuid + "/";
            return AssetDatabase.FindAssets("t:PosingSystemGeneratedAsset").Select(AssetDatabase.GUIDToAssetPath)
                .Distinct().Where(path => path.StartsWith("Assets/", StringComparison.Ordinal) &&
                    path.Contains(sceneDirectory) && path.EndsWith(".controller", StringComparison.Ordinal)).ToArray();
        }

        static string[] VerifiedCandidates(string sceneGuid, string[] paths)
        {
            return paths.Where(path => {
                    var data = AssetDatabase.LoadAllAssetsAtPath(path).OfType<PosingSystemGeneratedAsset>().SingleOrDefault();
                    return data != null && data.formatVersion == 1 && data.ownerKind == "Scenes" &&
                        data.ownerGuid == sceneGuid && !string.IsNullOrEmpty(data.assetId) &&
                        data.controllers != null && data.controllers.Length > 0 &&
                        data.controllers.All(c => c != null && AssetDatabase.GetAssetPath(c) == path) &&
                        data.generatedLocalIds != null && data.generatedLocalIds.Length > 0 &&
                        GlobalObjectId.TryParse(data.ownerGlobalId, out _) &&
                        AssetDatabase.LoadMainAssetAtPath(path) is UnityEditor.Animations.AnimatorController;
                }).ToArray();
        }

        internal static string GuardReason()
        {
            if (EditorUtility.scriptCompilationFailed) return "コンパイルエラーのため参照を確認できない";
            if (PosingSystemGeneratedControllers.IsGenerating || EditorApplication.isCompiling || EditorApplication.isUpdating ||
                EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer) return "生成・ビルド・再生・インポート中";
            if (PrefabStageUtility.GetCurrentPrefabStage() != null) return "Prefab編集中";
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene.isLoaded && (scene.isDirty || string.IsNullOrEmpty(scene.path))) return "未保存のシーン編集";
            }
            // Unity has no supported API for enumerating references held by Undo. Inspect the two
            // stacks conservatively; if this internal read-only API changes, automatic deletion stops.
            try
            {
                var method = typeof(Undo).GetMethod("GetRecords", BindingFlags.Static | BindingFlags.NonPublic,
                    null, new[] { typeof(List<string>), typeof(List<string>) }, null);
                if (method == null) return "Undoの保護状態を確認できない";
                var undo = new List<string>(); var redo = new List<string>();
                method.Invoke(null, new object[] { undo, redo });
                if (undo.Count != 0 || redo.Count != 0) return "UndoまたはRedoの履歴あり";
            }
            catch { return "Undoの保護状態を確認できない"; }
            if (Resources.FindObjectsOfTypeAll<Object>().Any(o => EditorUtility.IsPersistent(o) && EditorUtility.IsDirty(o)))
                return "未保存のアセット編集";
            return null;
        }

        internal static List<Decision> Analyze(string scenePath, string[] candidates)
        {
            var sceneGuid = AssetDatabase.AssetPathToGUID(scenePath);
            if (string.IsNullOrEmpty(sceneGuid)) throw new InvalidOperationException(PosingSystemLocalization.TextMessage("所有シーンを確認できません。"));
            var allowed = Candidates(sceneGuid).ToHashSet();
            if (candidates.Any(p => !allowed.Contains(p))) throw new InvalidOperationException(PosingSystemLocalization.TextMessage("管理対象外の生成物です。"));
            return AnalyzeVerified(scenePath, candidates);
        }

        static HashSet<Object> LiveReferences()
        {
            var roots = Resources.FindObjectsOfTypeAll<Object>().Where(o => !EditorUtility.IsPersistent(o) &&
                (o is GameObject || o is Component || o is ScriptableObject ||
                 o is RuntimeAnimatorController || o is Motion || o is AvatarMask)).ToArray();
            return EditorUtility.CollectDependencies(roots).ToHashSet();
        }

        static List<Decision> AnalyzeVerified(string scenePath, string[] candidates, HashSet<string> external = null)
        {
            var candidateSet = candidates.ToHashSet();
            var sceneReferences = AssetDatabase.GetDependencies(scenePath, false).ToHashSet();
            // A controller still referenced by its owner with no previous generation
            // to prune needs no project-wide search. Unknown / legacy counts take the full path.
            if (candidates.All(path => sceneReferences.Contains(path) && HasOnlyCurrentGeneration(path)))
                return candidates.Select(path => new Decision { Path = path, Reason = "使用中" }).ToList();

            var externallyUsedFiles = external;
            if (externallyUsedFiles == null)
            {
                var assets = AssetDatabase.GetAllAssetPaths().Where(p => p != scenePath && !candidateSet.Contains(p) &&
                    (p.StartsWith("Assets/") || p.StartsWith("Packages/")) && !AssetDatabase.IsValidFolder(p)).ToArray();
                externallyUsedFiles = AssetDatabase.GetDependencies(assets, false).ToHashSet();
                foreach (var path in candidates)
                    foreach (var dependency in AssetDatabase.GetDependencies(path, false))
                        if (dependency != path) externallyUsedFiles.Add(dependency);
            }
            var usedFiles = new HashSet<string>(externallyUsedFiles);
            usedFiles.UnionWith(sceneReferences);

            var live = LiveReferences();
            foreach (var obj in live) { var path = AssetDatabase.GetAssetPath(obj); if (path.Length > 0) usedFiles.Add(path); }
            var result = new List<Decision>();
            foreach (var path in candidates)
            {
                var decision = new Decision { Path = path };
                result.Add(decision);
                var contents = AssetDatabase.LoadAllAssetsAtPath(path);
                var data = contents.OfType<PosingSystemGeneratedAsset>().Single();
                var generated = data.generatedLocalIds.ToHashSet();
                bool WasGenerated(Object obj) => obj != null &&
                    AssetDatabase.TryGetGUIDAndLocalFileIdentifier(obj, out string _, out long id) && generated.Contains(id);
                if (contents.Any(o => o == null || (o != data && !WasGenerated(o))))
                { decision.Reason = "生成元を確認できない追加データあり"; continue; }
                if (!usedFiles.Contains(path)) { decision.DeleteFile = true; decision.Reason = "保存済み・編集中の参照なし"; continue; }
                if (externallyUsedFiles.Contains(path)) { decision.Reason = "別アセットから参照あり"; continue; }
                if (data.controllers == null || data.controllers.Any(c => c == null)) { decision.Reason = "管理情報が不完全"; continue; }
                var roots = data.controllers.Cast<Object>().Concat(live.Where(o => AssetDatabase.GetAssetPath(o) == path))
                    .Append(data).Append(AssetDatabase.LoadMainAssetAtPath(path));
                var reachable = PosingSystemControllerGraph.Collect(roots, o => AssetDatabase.GetAssetPath(o) == path);
                decision.Unused = contents.Where(o => o != null && WasGenerated(o) && !reachable.Contains(o) && PosingSystemControllerGraph.IsGraphObject(o)).ToArray();
                decision.Reason = decision.Unused.Length > 0 ? "ファイル内の未参照生成物" : "使用中";
            }
            return result;
        }

        private static bool HasOnlyCurrentGeneration(string path)
        {
            var data = AssetDatabase.LoadAssetAtPath<PosingSystemGeneratedAsset>(path);
            return data != null && data.currentObjectCount > 0 &&
                data.generatedLocalIds?.Length == data.currentObjectCount;
        }

        // Called only with freshly checked evidence. Tests exercise this on their own asset folder;
        // production reaches it exclusively through Schedule, after GuardReason and Analyze.
        internal static void Apply(Decision decision)
        {
            if (decision.DeleteFile)
            {
                if (!AssetDatabase.MoveAssetToTrash(decision.Path))
                    throw new InvalidOperationException(PosingSystemLocalization.TextMessage(string.Format("生成ファイルをごみ箱へ移動できません: {0}", decision.Path)));
                Debug.Log("[PosingSystem] " + PosingSystemLocalization.Format("未使用の生成ファイルをごみ箱へ移動しました: {0}", decision.Path));
                return;
            }
            var removedIds = new HashSet<long>();
            foreach (var obj in decision.Unused)
                if (obj != null && AssetDatabase.GetAssetPath(obj) == decision.Path)
                {
                    if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(obj, out string _, out long id)) removedIds.Add(id);
                    AssetDatabase.RemoveObjectFromAsset(obj); Object.DestroyImmediate(obj, true);
                }
            if (decision.Unused.Length > 0)
            {
                var data = AssetDatabase.LoadAllAssetsAtPath(decision.Path).OfType<PosingSystemGeneratedAsset>().Single();
                data.generatedLocalIds = data.generatedLocalIds.Except(removedIds).ToArray();
                EditorUtility.SetDirty(data); AssetDatabase.SaveAssetIfDirty(data);
            }
        }
    }

    internal sealed class CleanupSaves : AssetModificationProcessor
    {
        internal static event Action<string> Changed;
        static string[] OnWillSaveAssets(string[] paths)
        {
            if (Changed != null) foreach (var path in paths) Changed?.Invoke(path);
            return paths;
        }
    }

    internal sealed class CleanupAssetChanges : AssetPostprocessor
    {
        internal static event Action<string> Changed;
        private static void OnPostprocessAllAssets(string[] imported, string[] deleted,
            string[] moved, string[] movedFrom)
        {
            if (Changed == null) return;
            foreach (var paths in new[] { imported, deleted, moved, movedFrom })
                foreach (var path in paths) Changed(path);
        }
    }
}
#endif
