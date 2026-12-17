using System.Collections.Generic;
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
    public class PosingSystemPoseRecoveryTests
    {
        private const string Kawaii = "ebbb07b93f9f2a6409f9eb86f5f4a75c";
        private GameObject avatar;
        private PosingSystem Product(string guid, bool unpack = false)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            if (!source) Assert.Ignore("Requires product prefab " + guid);
            avatar = new GameObject("Recovery test");
            avatar.AddComponent<VRCAvatarDescriptor>();
            var item = (GameObject)PrefabUtility.InstantiatePrefab(source, avatar.transform);
            if (unpack) PrefabUtility.UnpackPrefabInstance(item, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            return item.GetComponent<PosingSystem>();
        }

        [TearDown]
        public void RemoveAvatar()
        {
            if (avatar) Object.DestroyImmediate(avatar);
        }

        private static Pose[] All(PosingSystem system) =>
            system.defines.SelectMany(layer => layer.animations).ToArray();

        [Test]
        public void LegacyMigrationKeepsInheritedSidesWhenCentralClipsAreUnavailable()
        {
            var system = Product(Kawaii);
            var poses = All(system);
            system.legacyRolloverPosesMigrated = false;
            var sides = poses.Where(p => p.isRollover).Select(p => p.rolloverSideAnimation).ToArray();
            Assert.That(sides, Has.Length.EqualTo(3));
            foreach (var pose in poses) pose.animationClip = null;
            PrefabUtility.RecordPrefabInstancePropertyModifications(system);
            LegacyRolloverPoseMigration.Apply(system);
            Assert.That(All(system).Where(p => p.isRollover).Select(p => p.rolloverSideAnimation), Is.EqualTo(sides));
            Assert.That(system.legacyRolloverPosesMigrated, Is.False);
        }

        [Test]
        public void MissingCentersMatchTheReportedDiagnosticsAndUndoRestoresThePreviousState()
        {
            var system = Product(Kawaii);
            var entries = All(system);
            var originals = entries.Select(p => p.animationClip).ToArray();
            var sides = entries.Select(p => p.rolloverSideAnimation).ToArray();
            Assert.That(originals, Has.Length.EqualTo(85));
            foreach (var pose in entries) pose.animationClip = null;
            // A saved scene records missing references as overrides on the instance.
            // Without the overrides, Undo reloads the pristine prefab instead.
            PrefabUtility.RecordPrefabInstancePropertyModifications(system);
            var issues = PosingSystemDiagnostics.Collect(system);
            Assert.That(issues.Count(i => i.Code == "PS025"), Is.EqualTo(85));
            Assert.That(issues.Count(i => i.Code == "PS070"), Is.EqualTo(3));
            Assert.That(PosingSystemPoseRecovery.Count(system), Is.EqualTo(85));
            Assert.That(entries.All(p => !p.animationClip), Is.True);
            Undo.IncrementCurrentGroup();
            Assert.That(PosingSystemPoseRecovery.Restore(system), Is.EqualTo(85));
            Undo.FlushUndoRecordObjects();
            Assert.That(All(system).Select(p => p.animationClip), Is.EqualTo(originals));
            Assert.That(All(system).Select(p => p.rolloverSideAnimation), Is.EqualTo(sides));
            Assert.That(PosingSystemDiagnostics.Collect(system).Any(i => i.Code == "PS025" || i.Code == "PS070"), Is.False);
            Assert.That(PosingSystemPoseRecovery.Restore(system), Is.Zero);
            Undo.IncrementCurrentGroup();
            Undo.PerformUndo();
            Assert.That(All(system).Count(p => !p.animationClip), Is.EqualTo(85));
            Undo.PerformRedo();
            Assert.That(All(system).Select(p => p.animationClip), Is.EqualTo(originals));
        }

        [Test]
        public void UnpackedAndReorderedProductsRecoverTheirOwnClipsAndSidePoses()
        {
            CheckProduct(Kawaii, 85);
            CheckProduct("84563ad9369145fa83c96027f436eec9", 69);
            CheckProduct("1a92b8a88f821b045941fa0727a1124e", 85);
            CheckProduct("3d0690cd5e3cb534d84ad9db0b898076", 22);
            CheckProduct("7ba638e559344a94ab99fba1318ed6ac", 22);
        }

        private void CheckProduct(string guid, int size)
        {
            var system = Product(guid, true);
            system.defines.Reverse();
            foreach (var layer in system.defines) layer.animations.Reverse();
            var poses = All(system);
            var clips = poses.Select(p => (p.animationClip, p.rolloverSideAnimation)).ToArray();
            Assert.That(poses.Length, Is.EqualTo(size), guid);
            foreach (var pose in poses)
            {
                pose.animationClip = null;
                pose.rolloverSideAnimation = null;
            }
            Assert.That(PosingSystemPoseRecovery.Restore(system), Is.EqualTo(size), guid);
            // Unity's serialized null objects compare equal to null using its == operator.
            var restored = All(system);
            for (int i = 0; i < clips.Length; ++i)
            {
                Assert.That(restored[i].animationClip == clips[i].animationClip, guid + "/" + i);
                Assert.That(restored[i].rolloverSideAnimation == clips[i].rolloverSideAnimation, guid + "/" + i);
            }
            RemoveAvatar();
        }

        [Test]
        public void SkipsDuplicatesCustomNamesDisabledEntriesAndChangedReferences()
        {
            var system = Product(Kawaii);
            var first = system.defines.First(x => x.animations.Count >= 6);
            var rows = first.animations;
            var custom = rows[4].animationClip;
            rows[0].animationClip = null;
            rows.Add(new Pose { displayName = rows[0].displayName });
            rows[1].displayName = "Renamed";
            rows[1].animationClip = null;
            rows[2].enabled = false;
            rows[2].animationClip = null;
            rows[3].animationClip = custom;
            var fixedClip = rows[5].animationClip;
            rows[5].animationClip = null;
            rows[5].disablePoseIk = true;
            rows[5].menuEntryId = "saved-placement";
            rows[5].rotate = 87;
            Assert.That(PosingSystemPoseRecovery.Restore(system), Is.EqualTo(1));
            Assert.That(rows[5].animationClip, Is.EqualTo(fixedClip));
            Assert.That(rows[5].disablePoseIk);
            Assert.That(rows[5].menuEntryId, Is.EqualTo("saved-placement"));
            Assert.That(rows[5].rotate, Is.EqualTo(87));
            Assert.That(rows.Take(3).All(p => !p.animationClip), Is.True);
            Assert.That(rows.Last().animationClip, Is.Null);
            Assert.That(rows[3].animationClip, Is.EqualTo(custom));
            Assert.That(rows[2].enabled, Is.False);
        }

        [Test]
        public void RestoresSideOnlyForTheMatchingCenterAndRespectsEditsSinceTheCheck()
        {
            var system = Product(Kawaii);
            var rolls = All(system).Where(p => p.isRollover).ToArray();
            var side = rolls[0].rolloverSideAnimation;
            rolls[0].rolloverSideAnimation = null;
            rolls[1].animationClip = null;
            Assert.That(PosingSystemPoseRecovery.Count(system), Is.EqualTo(2));
            rolls[1].rolloverSideAnimation = side;
            rolls[2].animationClip = rolls[0].animationClip;
            rolls[2].rolloverSideAnimation = null;
            Assert.That(PosingSystemPoseRecovery.Restore(system), Is.EqualTo(1));
            Assert.That(rolls[0].rolloverSideAnimation, Is.EqualTo(side));
            Assert.That(rolls[1].animationClip, Is.Null);
            Assert.That(rolls[1].rolloverSideAnimation, Is.EqualTo(side));
            Assert.That(rolls[2].rolloverSideAnimation, Is.Null);
        }

        [Test]
        public void DoesNotEditProductAssetsOrGuessAnUnknownProduct()
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(Kawaii));
            if (asset) Assert.That(PosingSystemPoseRecovery.Restore(asset.GetComponent<PosingSystem>()), Is.Zero);
            avatar = new GameObject("Unknown product");
            var system = avatar.AddComponent<PosingSystem>();
            system.defines = new List<PosingSystem.LayerDefine> {
                new PosingSystem.LayerDefine("", "", "SitSleepUp", 32, "", new List<Pose> { new Pose { displayName = "足伸ばし" } })
            };
            Assert.That(PosingSystemPoseRecovery.Restore(system), Is.Zero);
            Assert.That(All(system).Single().animationClip, Is.Null);
        }
    }
}
