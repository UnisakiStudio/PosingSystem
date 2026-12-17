using System.Collections.Generic;
using System.Linq;
using jp.unisakistudio.posingsystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Pose = jp.unisakistudio.posingsystem.PosingSystem.AnimationDefine;

namespace jp.unisakistudio.posingsystemeditor
{
    internal static class PosingSystemPoseRecovery
    {
        // Look up the product, not a local prefab variant or the common base prefab.
        // A fully unpacked object still has its product component and variant.
        private static string ProductGuid(PosingSystem target) =>
            target.GetType().FullName switch
            {
                "jp.unisakistudio.kawaiiposing.KawaiiPosing" => "ebbb07b93f9f2a6409f9eb86f5f4a75c",
                "jp.unisakistudio.coolposing.CoolPosing" => "84563ad9369145fa83c96027f436eec9",
                "jp.unisakistudio.chibiposing.ChibiPosing" => "1a92b8a88f821b045941fa0727a1124e",
                "jp.unisakistudio.virtuallove.VirtualLove" => new SerializedObject(target).FindProperty("isBoy")?.boolValue switch
                {
                    true => "3d0690cd5e3cb534d84ad9db0b898076",
                    false => "7ba638e559344a94ab99fba1318ed6ac",
                    _ => null
                },
                _ => null
            };

        // Old unitypackages share GUIDs with the VPM packages. The installed
        // package's canonical path is authoritative even when Unity remapped its GUID.
        internal static string ProductPath(string guid) => guid switch
        {
            "ebbb07b93f9f2a6409f9eb86f5f4a75c" => "Packages/jp.unisakistudio.kawaiiposing/可愛いポーズ.prefab",
            "84563ad9369145fa83c96027f436eec9" => "Packages/jp.unisakistudio.coolposing/カッコいいポーズ.prefab",
            "1a92b8a88f821b045941fa0727a1124e" => "Packages/jp.unisakistudio.chibiposing/ちびっこポーズ.prefab",
            "3d0690cd5e3cb534d84ad9db0b898076" => "Packages/jp.unisakistudio.virtuallove/三点だいしゅき(男).prefab",
            "7ba638e559344a94ab99fba1318ed6ac" => "Packages/jp.unisakistudio.virtuallove/三点だいしゅき(女).prefab",
            _ => null
        };

        internal static PosingSystem Original(PosingSystem target)
        {
            var path = ProductPath(ProductGuid(target));
            if (path == null) return null;
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!asset || AssetDatabase.GetAssetPath(asset) != path) return null;
            var original = asset.GetComponent<PosingSystem>();
            return original && target.GetType() == original.GetType() ? original : null;
        }

        internal static bool IsProductMotion(string prefabPath, Motion clip) =>
            clip && prefabPath != null && AssetDatabase.GetAssetPath(clip).StartsWith(
                prefabPath.Substring(0, prefabPath.LastIndexOf('/') + 1) + "Animations/", System.StringComparison.Ordinal);

        // The old unitypackage can own all of the original GUIDs. After removing it
        // even the installed prefab can have null references. Only use exact stock
        // identities and exact package paths, never pose name alone or list order.
        internal static AnimationClip MissingKawaiiCenter(string prefabPath,
            (string param, string state, int group, string name) key)
        {
            if (prefabPath != ProductPath("ebbb07b93f9f2a6409f9eb86f5f4a75c") ||
                !Kawaii320.Files.TryGetValue(key, out var file)) return null;
            var path = "Packages/jp.unisakistudio.kawaiiposing/Animations/" + file;
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            return clip && AssetDatabase.GetAssetPath(clip) == path ? clip : null;
        }

        // Extracted from 可愛いポーズ.prefab in jp.unisakistudio.kawaiiposing-3.2.0.zip
        // by resolving each animationClip GUID against the shipped .anim.meta files.
        // These are serialized identifiers, not localized display text.
        private static class Kawaii320
        {
            internal static readonly Dictionary<(string, string, int, string), string> Files = new()
            {
                { ("SitStand", "SitStand", 1, "傍観者"), "SitStand_Boukansha.anim" },
                { ("SitStand", "SitStand", 1, "堤防"), "SitStand_Teibou.anim" },
                { ("SitStand", "SitStand", 1, "直立"), "SitStand_Kiritsu.anim" },
                { ("SitStand", "SitStand", 1, "後方彼氏"), "SitStand_KouhouKareshi.anim" },
                { ("SitStand", "SitStand", 1, "のーんびり"), "SitStand_Nonbiri.anim" },
                { ("SitStand", "SitStand", 1, "おすまし"), "SitStand_Osumashi.anim" },
                { ("SitStand", "SitStand", 1, "照れ"), "SitStand_Tere.anim" },
                { ("SitStand", "SitStand", 1, "待ちぼうけ"), "SitStand_Machibouke.anim" },
                { ("SitStand", "SitStand", 1, "アイドル"), "SitStand_Idol.anim" },
                { ("SitStand", "SitStand", 1, "警戒"), "SitStand_Keikai.anim" },
                { ("SitStand", "SitStand", 1, "不機嫌"), "SitStand_Hukigen.anim" },
                { ("SitStand", "SitStand", 1, "バンザイ"), "SitStand_Banzai.anim" },
                { ("SitStand", "SitStand", 1, "はりつけ"), "SitStand_Haritsuke.anim" },
                { ("SitStand", "SitStand", 1, "びっくり"), "SitStand_Bikkuri.anim" },
                { ("SitStand", "SitStand", 1, "ゾンビ"), "SitStand_Zombie.anim" },
                { ("SitShallow", "SitShallow", 12, "リラックス"), "SitShallow_Relax.anim" },
                { ("SitShallow", "SitShallow", 12, "内股座り"), "SitShallow_Uchimata.anim" },
                { ("SitShallow", "SitShallow", 12, "足組み"), "SitShallow_Ashikumi.anim" },
                { ("SitShallow", "SitShallow", 12, "足組み２"), "SitShallow_Ashikumi2.anim" },
                { ("SitShallow", "SitShallow", 12, "低姿勢"), "SitShallow_Teishisei.anim" },
                { ("SitShallow", "SitShallow", 12, "お伺いポーズ"), "SitShallow_Oukagai.anim" },
                { ("SitShallow", "SitShallow", 12, "くずし"), "SitShallow_Kuzushi.anim" },
                { ("SitShallow", "SitShallow", 12, "前かがみ"), "SitShallow_Maekagami.anim" },
                { ("SitShallow", "SitShallow", 12, "面接"), "SitShallow_Mensetsu.anim" },
                { ("SitShallow", "SitShallow", 12, "肘付き"), "SitShallow_Hijitateanim.anim" },
                { ("SitShallow", "SitShallow", 12, "観察中"), "SitShallow_Kantastu.anim" },
                { ("SitShallow", "SitShallow", 12, "足降ろし"), "SitShallow_Ashiburan.anim" },
                { ("SitShallow", "SitShallow", 12, "よりかかり"), "SitShallow_Yorikakari.anim" },
                { ("SitShallow", "SitShallow", 12, "空気椅子"), "SitShallow_Kuukiisu.anim" },
                { ("SitShallow", "SitShallow", 12, "ラダー運動"), "SitShallow_LadderStep.anim" },
                { ("SitShallow", "SitShallow", 12, "警戒（左）"), "SitShallow_KeikaiLeft.anim" },
                { ("SitShallow", "SitShallow", 12, "警戒（右）"), "SitShallow_KeikaiRight.anim" },
                { ("SitShallow", "SitShallow", 12, "従者のポーズ"), "SitShallow_Jyuyo.anim" },
                { ("SitShallow", "SitShallow", 12, "忍者走り"), "SitShallow_NinjaBashiri.anim" },
                { ("SitShallow", "SitShallow", 12, "蹲踞"), "SitShallow_Sonkyo.anim" },
                { ("SitDeep", "SitDeep", 22, "女の子座り"), "SitDeep_Girl.anim" },
                { ("SitDeep", "SitDeep", 22, "お姉さん座り"), "SitDeep_Oneesan.anim" },
                { ("SitDeep", "SitDeep", 22, "あぐら"), "SitDeep_Agura.anim" },
                { ("SitDeep", "SitDeep", 22, "あぐら２"), "SitDeep_Agura2.anim" },
                { ("SitDeep", "SitDeep", 22, "体育座り"), "SitDeep_Taiiku.anim" },
                { ("SitDeep", "SitDeep", 22, "膝立て"), "SitDeep_Hizatate.anim" },
                { ("SitDeep", "SitDeep", 22, "斜め座り"), "SitDeep_Naname.anim" },
                { ("SitDeep", "SitDeep", 22, "ねころび"), "SitDeep_Nekorobi.anim" },
                { ("SitDeep", "SitDeep", 22, "ねころび２"), "SitDeep_Nekorobi2.anim" },
                { ("SitDeep", "SitDeep", 22, "ねころび３"), "SitDeep_Nekorobi3.anim" },
                { ("SitDeep", "SitDeep", 22, "キック"), "SitDeep_Kick.anim" },
                { ("SitDeep", "SitDeep", 22, "リラックス１"), "SitDeep_Relax.anim" },
                { ("SitDeep", "SitDeep", 22, "リラックス２"), "SitDeep_Relax2.anim" },
                { ("SitDeep", "SitDeep", 22, "リラックス３"), "SitDeep_Relax3.anim" },
                { ("SitDeep", "SitDeep", 22, "クマ人形"), "SitDeep_Kuma.anim" },
                { ("SitDeep", "SitDeep", 22, "足組み"), "SitDeep_Ashikumi.anim" },
                { ("SitDeep", "SitDeep", 22, "合蹠のポーズ"), "SitDeep_Gasseki.anim" },
                { ("SitSleepUp", "SitSleepUp", 32, "足伸ばし"), "SitSleepUp_Straight.anim" },
                { ("SitSleepUp", "SitSleepUp", 32, "リラックス"), "SitSleepUp_Sleep.anim" },
                { ("SitSleepUp", "SitSleepUp", 32, "膝立て"), "SitSleepUp_Hizatate.anim" },
                { ("SitSleepUp", "SitSleepUp", 32, "昼寝"), "SitSleepUp_Hirune.anim" },
                { ("SitSleepUp", "SitSleepUp", 32, "腕枕（左）"), "SitSleepUp_UdemakuraLeft.anim" },
                { ("SitSleepUp", "SitSleepUp", 32, "腕枕（右）"), "SitSleepUp_UdemakuraRight.anim" },
                { ("SitSleepUp", "SitSleepUp", 32, "お疲れ"), "SitSleepUp_Otsukare.anim" },
                { ("SitSleepUp", "SitSleepUp", 32, "猫のポーズ（左）"), "SitSleepUp_NekoLeft.anim" },
                { ("SitSleepUp", "SitSleepUp", 32, "猫のポーズ（右）"), "SitSleepUp_NekoRight.anim" },
                { ("SitSleepUp", "SitSleepUp", 32, "左向き寝"), "SitSleepUp_LeftSleep.anim" },
                { ("SitSleepUp", "SitSleepUp", 32, "左向き昼寝"), "SitSleepUp_LeftHirune1.anim" },
                { ("SitSleepUp", "SitSleepUp", 32, "左向き昼寝２"), "SitSleepUp_LeftHirune2.anim" },
                { ("SitSleepUp", "SitSleepUp", 32, "右向き寝"), "SitSleepUp_RightSleep.anim" },
                { ("SitSleepUp", "SitSleepUp", 32, "右向き昼寝"), "SitSleepUp_RightHirune.anim" },
                { ("SitSleepUp", "SitSleepUp", 32, "五体投地"), "SitSleepUp_Gotaitouchi.anim" },
                { ("SitSleepUp", "SitSleepUp", 32, "服従"), "SitSleepUp_Hukujuu.anim" },
                { ("SitSleepUp", "SitSleepUp", 32, "抱きしめ"), "SitSleepUp_Dakishime.anim" },
                { ("SitSleepDown", "SitSleepDown", 33, "くつろぎ２"), "SitSleepDown_Kutsurogi2.anim" },
                { ("SitSleepDown", "SitSleepDown", 33, "ぐだり１"), "SitSleepDown_Gudari.anim" },
                { ("SitSleepDown", "SitSleepDown", 33, "ぐだり２"), "SitSleepDown_Gudari2.anim" },
                { ("SitSleepDown", "SitSleepDown", 33, "ぐだり３"), "SitSleepDown_Gudari3.anim" },
                { ("SitSleepDown", "SitSleepDown", 33, "ねころび１"), "SitSleepDown_NekorobiLeft.anim" },
                { ("SitSleepDown", "SitSleepDown", 33, "くつろぎ１"), "SitSleepDown_Kutsurogi.anim" },
                { ("SitSleepDown", "SitSleepDown", 33, "ねころび２"), "SitSleepDown_NekorobiRight.anim" },
                { ("SitSleepDown", "SitSleepDown", 33, "のんびり"), "SitSleepDown_Nonbiri.anim" },
                { ("SitSleepDown", "SitSleepDown", 33, "うずくまり"), "SitSleepDown_Uzukumari.anim" },
                { ("SitSleepDown", "SitSleepDown", 33, "行き倒れ"), "SitSleepDown_Ikidaore.anim" },
                { ("SitSleepDown", "SitSleepDown", 33, "伏せ"), "SitSleepDown_Huse.anim" },
                { ("SitSleepDown", "SitSleepDown", 33, "待ち伏せ"), "SitSleepDown_Machibuse.anim" },
                { ("SitSleepDown", "SitSleepDown", 33, "カエルのポーズ１"), "SitSleepDown_Kaeru.anim" },
                { ("SitSleepDown", "SitSleepDown", 33, "カエルのポーズ２"), "SitSleepDown_Kaeru2.anim" },
                { ("SitSleepDown", "SitSleepDown", 33, "プランク"), "SitSleepDown_Plank.anim" },
                { ("SitSleepDown", "SitSleepDown", 33, "腕立て伏せ"), "SitSleepDown_Udetate.anim" },
            };
        }

        // Shipped entries do not have a stable menuEntryId. Neither list order nor
        // generated parameter values identify a pose after edits.
        private static IEnumerable<(string param, string state, int group, Pose pose)> Rows(PosingSystem system)
        {
            if (system.defines == null) yield break;
            foreach (var layer in system.defines)
            {
                if (layer?.animations == null) continue;
                foreach (var pose in layer.animations)
                    if (pose != null && !string.IsNullOrWhiteSpace(pose.displayName))
                        yield return (layer.paramName, layer.stateMachineName, layer.locomotionTypeValue, pose);
            }
        }

        internal static bool CanEdit(PosingSystem system) =>
            system && !EditorApplication.isPlayingOrWillChangePlaymode && !EditorUtility.IsPersistent(system) &&
            system.gameObject.scene.IsValid() && !EditorSceneManager.IsPreviewScene(system.gameObject.scene);

        internal static IEnumerable<(Pose target, Motion center, AnimationClip side)> Candidates(PosingSystem system, PosingSystem original)
        {
            if (!original) yield break;

            var path = ProductPath(ProductGuid(system));
            var source = Rows(original).ToLookup(r => (r.param, r.state, r.group, r.pose.displayName));
            foreach (var group in Rows(system).GroupBy(r => (r.param, r.state, r.group, r.pose.displayName)))
            {
                // Include disabled rows in the uniqueness test, but never edit them.
                var matches = source[group.Key];
                if (group.Count() != 1 || matches.Count() != 1) continue;
                var pose = group.First().pose;
                var stock = matches.First().pose;
                if (!pose.enabled || stock.isMotionTime != pose.isMotionTime ||
                    (pose.isMotionTime && stock.motionTimeParamName != pose.motionTimeParamName)) continue;
                var center = stock.animationClip;
                if (!center && !pose.animationClip && !stock.isMotionTime)
                    center = MissingKawaiiCenter(path, group.Key);
                if (!IsProductMotion(path, center) || (pose.animationClip && pose.animationClip != center)) continue;
                if (pose.isRollover && pose.rolloverSideAnimation && pose.rolloverSideAnimation != stock.rolloverSideAnimation) continue;
                if (pose.isRollover && stock.isRollover && !pose.rolloverSideAnimation && stock.rolloverSideAnimation &&
                    !IsProductMotion(path, stock.rolloverSideAnimation)) continue;
                if (!pose.animationClip || (pose.isRollover && stock.isRollover &&
                    !pose.rolloverSideAnimation && stock.rolloverSideAnimation))
                    yield return (pose, center, stock.isRollover ? stock.rolloverSideAnimation : null);
            }
        }

        internal static int Count(PosingSystem system) =>
            CanEdit(system) ? Candidates(system, Original(system)).Count() : 0;

        // This also runs on an SDK build copy. Only the Inspector on the user's scene
        // object can actually restore references. Leave partial lists to PS025/PS070.
        internal static PosingSystemDiagnostics.Issue MissingSet(PosingSystem system)
        {
            if (system.defines == null) return null;
            int missing = 0;
            foreach (var layer in system.defines)
            {
                if (layer?.animations == null) continue;
                foreach (var pose in layer.animations)
                {
                    if (pose == null || !pose.enabled) continue;
                    if (pose.animationClip) return null;
                    missing++;
                }
            }
            if (missing < 2 || ProductGuid(system) == null) return null;
            var original = Original(system);
            if (original)
            {
                // Require the whole standard set, matching by identity even after reordering.
                var keys = Rows(system).Where(r => r.pose.enabled)
                    .Select(r => (r.param, r.state, r.group, r.pose.displayName)).ToHashSet();
                var stock = Rows(original).Where(r => r.pose.enabled).ToArray();
                if (stock.Length < 2 || stock.Any(r => !keys.Contains((r.param, r.state, r.group, r.pose.displayName))))
                    return null;
            }
            // With a missing product, recognise only a full-sized standard list.
            // The smallest supported product ships 22 poses.
            else if (missing < 22 || Rows(system).Count(r => r.pose.enabled &&
                PosingSystemLocalization.IsStandardDisplayName(r.pose.displayName)) != missing) return null;

            int count = Candidates(system, original).Count();
            var path = ProductPath(ProductGuid(system));
            if (count == 0 && original && Rows(original).All(r => IsProductMotion(path, r.pose.animationClip))) return null;
            var action = count > 0
                ? PosingSystemLocalization.Text("設定の確認") + " → " +
                    PosingSystemLocalization.Format("標準ポーズのアニメーションを復元（{0}件）", count)
                : PosingSystemLocalization.Text("復元元が見つかりません。商品が正しくインストールされているか確認してください。");
            return new PosingSystemDiagnostics.Issue("PS092",
                PosingSystemLocalization.Format("アニメーションが見つからないポーズが{0}件あります。", missing),
                action, MessageType.Error, system);
        }

        private const string LegacyKawaiiFolder = "Assets/UnisakiStudio/KawaiiPosing";

        // The original prefab and the live scene overrides can point to different places.
        // Do not discard inactive avatars, disabled poses or adjusted motion references.
        internal static PosingSystem FindFolderUser(string folder, out string usedPath)
        {
            var prefix = folder.TrimEnd('/') + "/";
            foreach (var system in Object.FindObjectsOfType<PosingSystem>(true))
            {
                var scene = system.gameObject.scene;
                if (!scene.isLoaded || EditorSceneManager.IsPreviewScene(scene)) continue;
                foreach (var path in ReferencedAssets(system))
                {
                    if (string.IsNullOrEmpty(path) || !path.StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase)) continue;
                    usedPath = path;
                    return system;
                }
            }
            usedPath = null;
            return null;
        }

        private static IEnumerable<string> ReferencedAssets(PosingSystem system)
        {
            yield return PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(system.gameObject);
            var template = PrefabUtility.GetCorrespondingObjectFromOriginalSource(system);
            if (template) yield return AssetDatabase.GetAssetPath(template);
            var script = MonoScript.FromMonoBehaviour(system);
            if (script) yield return AssetDatabase.GetAssetPath(script);
            using var serialized = new SerializedObject(system);
            using var property = serialized.GetIterator();
            for (bool enter = true; property.Next(enter);)
            {
                // Lists and nested settings hold clips. Avoid descending into every
                // character of prebuild data, animation names and other strings.
                enter = property.propertyType == SerializedPropertyType.Generic;
                if (property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue is Motion motion)
                    yield return AssetDatabase.GetAssetPath(motion);
            }
        }

        private static bool InLegacyFolder(string path) =>
            path.StartsWith(LegacyKawaiiFolder + "/", System.StringComparison.OrdinalIgnoreCase);

        // Count serialized states only. Never include paths, names, GUIDs, or instance IDs.
        internal static string MissingDetails(PosingSystem system)
        {
            var original = Original(system);
            int enabled = 0, missing = 0, unresolved = 0, overrides = 0, sides = 0, adjusted = 0;
            using var serialized = new SerializedObject(system);
            for (int i = 0; i < system.defines.Count; i++)
            {
                var poses = system.defines[i]?.animations;
                if (poses == null) continue;
                for (int j = 0; j < poses.Count; j++)
                {
                    var pose = poses[j];
                    if (pose == null || !pose.enabled) continue;
                    enabled++;
                    if (pose.animationClip) continue;
                    missing++;
                    if (pose.rolloverSideAnimation) sides++;
                    if (pose.adjustmentClip) adjusted++;
                    using var field = serialized.FindProperty($"defines.Array.data[{i}].animations.Array.data[{j}].animationClip");
                    if (field == null) continue;
                    if (field.objectReferenceInstanceIDValue != 0) unresolved++;
                    if (field.prefabOverride) overrides++;
                }
            }
            // The previous unitypackage shares its prefab GUID and 85 centre clip GUIDs
            // with the current Kawaii package, but none of the three rollover sides.
            var legacy = AssetDatabase.IsValidFolder(LegacyKawaiiFolder);
            var guid = ProductGuid(system);
            var legacyPrefab = guid != null && InLegacyFolder(AssetDatabase.GUIDToAssetPath(guid));
            int legacyClips = original ? Rows(original).Count(r => r.pose.animationClip &&
                InLegacyFolder(AssetDatabase.GetAssetPath(r.pose.animationClip))) : 0;
            return $"[pose-references] enabled={enabled} missing={missing} unresolved={unresolved} overrides={overrides}" +
                $" sides={sides} adjusted={adjusted} source={(original ? 1 : 0)}" +
                $" stockMissing={(original ? Rows(original).Count(r => !r.pose.animationClip) : 0)} recoverable={Candidates(system, original).Count()}" +
                $" legacyFolder={(legacy ? 1 : 0)} legacyPrefab={(legacyPrefab ? 1 : 0)} legacyClips={legacyClips}";
        }

        internal static int Restore(PosingSystem system)
        {
            // The scene or the product can change while the Inspector is open.
            if (!CanEdit(system)) return 0;
            var repairs = Candidates(system, Original(system)).ToList();
            if (repairs.Count == 0) return 0;
            Undo.RecordObject(system, "Restore standard pose animations");
            foreach (var (pose, center, side) in repairs)
            {
                if (!pose.animationClip) pose.animationClip = center;
                if (pose.isRollover && !pose.rolloverSideAnimation && side)
                    pose.rolloverSideAnimation = side;
            }
            PosingSystemEditorChangeUtility.MarkChanged(system);
            return repairs.Count;
        }
    }
}
