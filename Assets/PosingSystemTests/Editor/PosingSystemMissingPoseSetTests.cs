using System.Linq;
using jp.unisakistudio.posingsystem;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using Object = UnityEngine.Object;
using Pose = jp.unisakistudio.posingsystem.PosingSystem.AnimationDefine;

namespace jp.unisakistudio.posingsystemeditor.tests
{
    public class PosingSystemMissingPoseSetTests
    {
        private GameObject avatar;

        private PosingSystem CreateProduct(bool unpack)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(
                AssetDatabase.GUIDToAssetPath("ebbb07b93f9f2a6409f9eb86f5f4a75c"));
            if (!asset) Assert.Ignore("Requires the Kawaii Posing prefab");
            avatar = new GameObject("PrivateAvatarName");
            avatar.AddComponent<VRCAvatarDescriptor>();
            var item = (GameObject)PrefabUtility.InstantiatePrefab(asset, avatar.transform);
            if (unpack)
                PrefabUtility.UnpackPrefabInstance(item, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            return item.GetComponent<PosingSystem>();
        }

        [TearDown]
        public void TearDown()
        {
            if (avatar) Object.DestroyImmediate(avatar);
        }

        [TestCase("ebbb07b93f9f2a6409f9eb86f5f4a75c", 85)]
        [TestCase("84563ad9369145fa83c96027f436eec9", 69)]
        [TestCase("1a92b8a88f821b045941fa0727a1124e", 85)]
        [TestCase("3d0690cd5e3cb534d84ad9db0b898076", 22)]
        [TestCase("7ba638e559344a94ab99fba1318ed6ac", 22)]
        public void RecoveryUsesOnlyTheInstalledProduct(string guid, int centers)
        {
            var path = PosingSystemPoseRecovery.ProductPath(guid);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.That(asset != null, path);
            var component = asset.GetComponent<PosingSystem>();
            Assert.That(PosingSystemPoseRecovery.Original(component), Is.EqualTo(component));
            var entries = component.defines.SelectMany(d => d.animations).ToArray();
            Assert.That(entries.Length, Is.EqualTo(centers));
            foreach (var row in entries)
            {
                Assert.That(PosingSystemPoseRecovery.IsProductMotion(path, row.animationClip), Is.True);
                if (row.rolloverSideAnimation)
                    Assert.That(PosingSystemPoseRecovery.IsProductMotion(path, row.rolloverSideAnimation), Is.True);
            }
            var different = PosingSystemPoseRecovery.ProductPath(centers == 69 ?
                "ebbb07b93f9f2a6409f9eb86f5f4a75c" : "84563ad9369145fa83c96027f436eec9");
            Assert.That(PosingSystemPoseRecovery.IsProductMotion(different, entries[0].animationClip), Is.False);
            var local = new AnimationClip { name = entries[0].animationClip.name };
            try { Assert.That(PosingSystemPoseRecovery.IsProductMotion(path, local), Is.False); }
            finally { Object.DestroyImmediate(local); }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FolderCheckFindsInactiveAvatarsAndDisabledPosesWithoutMatchingSiblingFolders(bool unpack)
        {
            var system = CreateProduct(unpack);
            avatar.SetActive(false);
            var rows = system.defines.SelectMany(d => d.animations).ToList();
            foreach (var row in rows) row.enabled = false;
            const string root = "Packages/jp.unisakistudio.kawaiiposing";
            Assert.That(PosingSystemPoseRecovery.FindFolderUser(root + "/Animations", out var path),
                Is.EqualTo(system));
            Assert.That(path, Does.StartWith(root + "/Animations/"));
            Assert.That(PosingSystemPoseRecovery.FindFolderUser(root + "/Animation", out _), Is.Null);
            Assert.That(PosingSystemPoseRecovery.FindFolderUser(root + "/AnimationsBackup", out _), Is.Null);
            foreach (var row in rows) { row.animationClip = null; row.rolloverSideAnimation = null; }
            if (!unpack)
            {
                Assert.That(PosingSystemPoseRecovery.FindFolderUser(root, out var prefab), Is.EqualTo(system));
                Assert.That(prefab, Does.EndWith(".prefab"));
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AllCentersMissingReportsOneActionWithoutEditingTheScene(bool unpack)
        {
            var system = CreateProduct(unpack);
            var rows = system.defines.SelectMany(d => d.animations).ToArray();
            Assert.That(rows.Length, Is.EqualTo(85));
            foreach (var row in rows) row.animationClip = null;
            if (!unpack) PrefabUtility.RecordPrefabInstancePropertyModifications(system);
            var dirty = EditorUtility.GetDirtyCount(system);
            var issues = PosingSystemDiagnostics.Collect(system);
            var missing = issues.Single(i => i.Code == "PS092");
            Assert.That(missing.Severity, Is.EqualTo(MessageType.Error));
            Assert.That(missing.Message, Does.Contain(PosingSystemLocalization.Format("標準ポーズのアニメーションを復元（{0}件）", 85)));
            Assert.That(PosingSystemDiagnostics.ForDisplay(issues).Any(i => i.Code == "PS070"), Is.False);
            Assert.That(issues.Count(i => i.Code == "PS070"), Is.EqualTo(3));
            var error = Assert.Throws<PosingSystemDiagnostics.DiagnosticException>(() =>
                PosingSystemDiagnostics.ThrowIfInvalid(system));
            Assert.That(error.Message, Does.Contain("PS092").And.Not.Contain("PS070"));
            var line = PosingSystemSupportReport.AtFailure(new[] { "PS000" }, system)
                .Single(s => s.Contains("[pose-references]"));
            Assert.That(line, Does.Contain("enabled=85 missing=85").And.Contain("sides=3")
                .And.Contain("source=1 stockMissing=0 recoverable=85").And.Contain("legacyFolder=")
                .And.Contain("legacyPrefab=").And.Contain("legacyClips=").And.Not.Contain("PrivateAvatarName"));
            if (unpack) Assert.That(line, Does.Contain("overrides=0"));
            Assert.That(rows.All(p => !p.animationClip), Is.True);
            Assert.That(EditorUtility.GetDirtyCount(system), Is.EqualTo(dirty));
            Assert.That(PosingSystemPoseRecovery.Restore(system), Is.EqualTo(85));
            Assert.That(PosingSystemPoseRecovery.MissingSet(system), Is.Null);
        }

        [Test]
        public void DamagedTemplateMatchesAllShippedCentersWithoutEditingSourceOrTarget()
        {
            var system = CreateProduct(true);
            var original = PosingSystemPoseRecovery.Original(system);
            var copy = Object.Instantiate(original.gameObject, avatar.transform).GetComponent<PosingSystem>();
            var rows = system.defines.SelectMany(d => d.animations).ToArray();
            var expected = rows.ToDictionary(r => r, r => r.animationClip);
            foreach (var row in rows) row.animationClip = null;
            foreach (var layer in copy.defines)
            {
                layer.animations.Reverse();
                foreach (var row in layer.animations) row.animationClip = null;
            }
            var repairs = PosingSystemPoseRecovery.Candidates(system, copy).ToArray();
            Assert.That(repairs.Length, Is.EqualTo(85));
            foreach (var repair in repairs) Assert.That(repair.center, Is.EqualTo(expected[repair.target]));
            Assert.That(rows.All(p => !p.animationClip), Is.True);
            Assert.That(copy.defines.SelectMany(d => d.animations).All(p => !p.animationClip), Is.True);
            Assert.That(original.defines.SelectMany(d => d.animations).All(p => p.animationClip), Is.True);
        }

        [Test]
        public void DamagedTemplateSkipsAmbiguousCustomAndMismatchedKeys()
        {
            var system = CreateProduct(true);
            var copy = Object.Instantiate(PosingSystemPoseRecovery.Original(system).gameObject, avatar.transform)
                .GetComponent<PosingSystem>();
            var layer = system.defines[0];
            var rows = layer.animations;
            var source = copy.defines[0].animations;
            var custom = rows[6].animationClip;
            for (int i = 0; i < 6; i++) { rows[i].animationClip = null; source[i].animationClip = null; }
            source.Add(new Pose { displayName = rows[0].displayName });
            rows.Add(new Pose { displayName = rows[1].displayName });
            source[2].displayName = rows[2].displayName = "Local Name";
            rows[3].animationClip = custom;
            rows[4].enabled = false;
            rows[5].adjustmentClip = (AnimationClip)custom;
            var only = PosingSystemPoseRecovery.Candidates(system, copy).Single();
            Assert.That(only.target, Is.SameAs(rows[5]));
            Assert.That(rows[5].adjustmentClip, Is.EqualTo(custom));
            Assert.That(rows[3].animationClip, Is.EqualTo(custom));
            var path = PosingSystemPoseRecovery.ProductPath("ebbb07b93f9f2a6409f9eb86f5f4a75c");
            Assert.That(PosingSystemPoseRecovery.MissingKawaiiCenter(path,
                (layer.paramName, layer.stateMachineName, -1, rows[5].displayName)), Is.Null);
            Assert.That(PosingSystemPoseRecovery.MissingKawaiiCenter("Assets/可愛いポーズ.prefab",
                (layer.paramName, layer.stateMachineName, layer.locomotionTypeValue, rows[5].displayName)), Is.Null);
        }

        [Test]
        public void PartialAndDisabledRowsDoNotBlockAsAWholeSet()
        {
            var system = CreateProduct(true);
            var rows = system.defines.SelectMany(d => d.animations).ToArray();
            rows[0].animationClip = null;
            Assert.That(PosingSystemPoseRecovery.MissingSet(system), Is.Null);
            foreach (var row in rows) row.animationClip = null;
            foreach (var row in rows.Skip(3)) row.enabled = false;
            Assert.That(PosingSystemPoseRecovery.MissingSet(system), Is.Null);
            Assert.That(PosingSystemPoseRecovery.Count(system), Is.EqualTo(3));
            foreach (var row in rows) row.enabled = false;
            Assert.That(PosingSystemPoseRecovery.MissingSet(system), Is.Null);
            Assert.That(PosingSystemPoseRecovery.Restore(system), Is.Zero);
        }

        [Test]
        public void MissingSidesCanAlsoBeFixedWithoutChangingPrivateEntries()
        {
            var system = CreateProduct(true);
            var rows = system.defines.SelectMany(d => d.animations).ToArray();
            foreach (var row in rows) { row.animationClip = null; row.rolloverSideAnimation = null; }
            var custom = new Pose { displayName = "PrivatePoseName" };
            system.defines[0].animations.Add(custom);
            Assert.That(PosingSystemPoseRecovery.MissingSet(system), Is.Not.Null);
            Assert.That(PosingSystemPoseRecovery.MissingDetails(system),
                Does.Contain("missing=86").And.Contain("sides=0").And.Contain("recoverable=85")
                    .And.Not.Contain("PrivatePoseName"));
            Assert.That(PosingSystemPoseRecovery.Restore(system), Is.EqualTo(85));
            Assert.That(custom.animationClip, Is.Null);
            Assert.That(rows.Count(r => r.rolloverSideAnimation), Is.EqualTo(3));
        }
    }
}
