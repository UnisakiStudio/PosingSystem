using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using jp.unisakistudio.posingsystem;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Presets;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VRC.SDK3.Avatars.Components;
using Object = UnityEngine.Object;
using Cache = jp.unisakistudio.posingsystemeditor.PosingSystemPresetDefinesCache;
using Entry = jp.unisakistudio.posingsystemeditor.PosingSystemPresetCatalog.Entry;

namespace jp.unisakistudio.posingsystemeditor.tests
{
    public sealed class PresetIdentityTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private Scene scene;
        private string folder;
        private GameObject tool, other;

        [SetUp]
        public void SetUp()
        {
            Cache.ResetForTests();
            var id = AssetDatabase.CreateFolder("Assets", "__PresetIdentityTests_" + Guid.NewGuid().ToString("N"));
            folder = AssetDatabase.GUIDToAssetPath(id);
            Assert.That(folder, Does.StartWith("Assets/__PresetIdentityTests_"));
            AssetDatabase.CreateFolder(folder, "Tools");
            AssetDatabase.CreateFolder(folder, "Avatars");
            scene = EditorSceneManager.NewPreviewScene();
            tool = SaveTool("Tool");
            other = SaveTool("Other");
        }

        [TearDown]
        public void TearDown()
        {
            Cache.ResetForTests();
            if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);
            if (folder != null && folder.StartsWith("Assets/__PresetIdentityTests_", StringComparison.Ordinal))
                AssetDatabase.DeleteAsset(folder);
        }

        private PosingSystemPresetCatalog Load(bool force = false)
        {
            var catalog = Cache.RequestCatalog(new[] { folder }, force);
            Assert.That(catalog, Is.Not.Null, Cache.LastError);
            return catalog;
        }

        private GameObject New(string name)
        {
            var obj = new GameObject(name);
            SceneManager.MoveGameObjectToScene(obj, scene);
            return obj;
        }

        private GameObject SaveTool(string name, string directory = "Tools")
        {
            var go = New(name);
            go.AddComponent<PosingSystem>();
            var asset = PrefabUtility.SaveAsPrefabAsset(go, folder + "/" + directory + "/" + name + ".prefab");
            Object.DestroyImmediate(go);
            return asset;
        }

        private GameObject Instantiate(GameObject asset)
            => (GameObject)PrefabUtility.InstantiatePrefab(asset, scene);

        private GameObject Child(GameObject parent, GameObject asset)
        {
            var obj = Instantiate(asset);
            obj.transform.SetParent(parent.transform, false);
            return obj;
        }

        private GameObject Avatar(string name, GameObject product, string mode)
        {
            var template = New(name);
            template.AddComponent<VRCAvatarDescriptor>();
            if (mode == "nested" || mode == "renamed" || mode == "pair" || mode == "avatarVariant")
            {
                var child = Child(template, product);
                if (mode == "renamed") child.name = "Custom child";
                if (mode == "pair") Child(template, other);
            }
            var asset = PrefabUtility.SaveAsPrefabAsset(template, folder + "/Avatars/" + name + ".prefab");
            Object.DestroyImmediate(template);
            var avatar = Instantiate(asset);
            if (mode == "avatarVariant")
            {
                var variant = PrefabUtility.SaveAsPrefabAsset(avatar, folder + "/Avatars/" + name + "_Variant.prefab");
                Object.DestroyImmediate(avatar);
                avatar = Instantiate(variant);
            }
            if (mode == "external") Child(avatar, product);
            if (mode == "loose")
            {
                var child = New(product.name);
                child.transform.SetParent(avatar.transform, false);
                child.AddComponent<PosingSystem>();
            }
            return avatar;
        }

        private static string GuidOf(GameObject asset) => AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(asset));
        private static string HashOf(GameObject asset) => PosingSystemMenuItems.GetPosingSystemGUIDHash(GuidOf(asset));
        private static GameObject Source(GameObject go) => PrefabUtility.GetCorrespondingObjectFromSource(go);

        private GameObject Variant(GameObject parent, string name)
        {
            var root = Instantiate(parent);
            var variant = PrefabUtility.SaveAsPrefabAsset(root, folder + "/Tools/" + name + ".prefab");
            Object.DestroyImmediate(root);
            return variant;
        }

        // Before 3.3.6, the creator recorded the immediate source, often a child
        // of AvatarA.prefab. Serialize that reference and reload it from disk.
        private string SaveOldDefinition(PosingSystem from, GameObject targetAvatar, GameObject extra)
        {
            var source = Source(from.gameObject);
            var preset = new Preset(from);
            AssetDatabase.CreateAsset(preset, folder + "/Pose.preset");
            var definitions = ScriptableObject.CreateInstance<PosingSystemPresetDefines>();
            definitions.presetDefines.Add(new PosingSystemPresetDefines.PresetDefine
            {
                avatarName = "User preset", preset = preset,
                prefabs = new[] { source, extra }.Where(go => go != null)
                    .Select(go => new LazyLoadReference<GameObject>(go)).ToList(),
                prefabsHashes = new List<string> { HashOf(Source(targetAvatar)) },
                prefabsNames = new List<string> { targetAvatar.name }
            });
            Assert.That(Load().entries, Is.Empty);
            var path = folder + "/Definitions.asset";
            AssetDatabase.CreateAsset(definitions, path);
            AssetDatabase.SaveAssetIfDirty(definitions);
            Resources.UnloadAsset(definitions);
            return path;
        }

        [TestCase("external", "external", "same", 1)]
        [TestCase("external", "nested", "same", 1)]
        [TestCase("external", "renamed", "same", 1)]
        [TestCase("nested", "external", "same", 1)]
        [TestCase("nested", "nested", "same", 1)]
        [TestCase("renamed", "renamed", "same", 1)]
        [TestCase("loose", "external", "same", 0)]
        [TestCase("external", "external", "different", 0)]
        [TestCase("external", "external", "baseToVariant", 1)]
        [TestCase("external", "external", "variantToBase", 0)]
        [TestCase("pair", "pair", "sameAvatarDifferentTools", 0)]
        [TestCase("nested", "renamed", "sameVariant", 1)]
        [TestCase("avatarVariant", "avatarVariant", "same", 1)]
        [TestCase("nested", "nested", "variantToBase", 0)]
        [TestCase("nested", "renamed", "siblingVariants", 0)]
        [TestCase("nested", "nested", "baseToVariant", 0)]
        [TestCase("external", "nested", "baseToVariant", 1)]
        [TestCase("external", "external", "unrelatedSameName", 0)]
        [TestCase("external", "loose", "same", 1)]
        public void SavedDefinition_MatchesOnlyRegisteredProducts(string fromMode, string toMode, string kind, int expected)
        {
            GameObject sourceTool = tool, targetTool = tool;
            switch (kind)
            {
                case "different":
                case "sameAvatarDifferentTools":
                    targetTool = other;
                    break;
                case "sameVariant":
                    sourceTool = targetTool = Variant(tool, "Variant");
                    break;
                case "baseToVariant":
                    targetTool = Variant(tool, "Variant");
                    break;
                case "variantToBase":
                    sourceTool = Variant(tool, "Variant");
                    break;
                case "siblingVariants":
                    sourceTool = Variant(tool, "FirstVariant");
                    targetTool = Variant(tool, "SecondVariant");
                    break;
                case "unrelatedSameName":
                    AssetDatabase.CreateFolder(folder, "Unrelated");
                    targetTool = SaveTool(tool.name, "Unrelated");
                    Assert.That(GuidOf(targetTool), Is.Not.EqualTo(GuidOf(tool)));
                    break;
            }
            var a = Avatar("AvatarA", sourceTool, fromMode);
            var b = kind == "sameAvatarDifferentTools" ? a : Avatar("AvatarB", targetTool, toMode);
            var from = a.GetComponentsInChildren<PosingSystem>(true).First();
            var to = b.GetComponentsInChildren<PosingSystem>(true).Last();
            // The old creator only listed the sibling Variant for a direct product reference.
            var extra = kind == "baseToVariant" && fromMode == "external" ? targetTool : null;
            string path = SaveOldDefinition(from, b, extra);
            var saved = File.ReadAllBytes(path);
            var catalog = Load();
            var entry = catalog.entries.Single();
            Assert.That(Cache.GetAvatarMatchingEntries(catalog.entries, b).Count, Is.EqualTo(1));
            if (fromMode == "loose") Assert.That(entry.toolGuids, Is.Empty);
            else Assert.That(entry.toolGuids, Does.Contain(GuidOf(sourceTool)));
            var visible = Cache.GetMatchingEntries(catalog, to.gameObject, to.name);
            Assert.That(visible.Count, Is.EqualTo(expected), "Inspector");
            Assert.That(Cache.GetAvatarMatchingEntries(visible, b).Count, Is.EqualTo(expected), "Avatar group");
            Assert.That(Cache.GetInstallRecommendation(catalog, targetTool, b), Is.EqualTo(expected == 1 ? entry : null));
            Assert.That(Cache.PresetLoadRequestCount, Is.Zero);
            Assert.That(Cache.GetMatchingEntries(Load(true), to.gameObject, to.name).Count, Is.EqualTo(expected));
            Cache.ResetForTests();
            Assert.That(Cache.GetMatchingEntries(Load(), to.gameObject, to.name).Count, Is.EqualTo(expected));
            CollectionAssert.AreEqual(saved, File.ReadAllBytes(path), "Definition was rewritten");
        }

        [TestCase("nested", false)]
        [TestCase("avatarVariant", false)]
        [TestCase("renamed", true)]
        public void Creator_AutoDetectsProductRootAndItsOwnVariants(string mode, bool useVariant)
        {
            var variant = Variant(tool, "Variant");
            var sibling = Variant(tool, "Sibling");
            var avatar = Avatar("Avatar", useVariant ? variant : tool, mode);
            var creator = ScriptableObject.CreateInstance<PosingPresetCreatorWindow>();
            try
            {
                var type = creator.GetType();
                type.GetField("sourcePosingSystem", PrivateInstance).SetValue(creator, avatar.GetComponentInChildren<PosingSystem>());
                type.GetMethod("Initialize", PrivateInstance).Invoke(creator, null);
                var registered = (List<GameObject>)type.GetField("applicablePrefabs", PrivateInstance).GetValue(creator);
                CollectionAssert.AreEquivalent(useVariant ? new[] { variant } : new[] { tool, variant, sibling }, registered);
            }
            finally { Object.DestroyImmediate(creator); }
        }

        [Test]
        public void NameOnlyEntries_AreVisibleButNeverProposedForInstallation()
        {
            var avatar = Avatar("Avatar", tool, "renamed");
            var target = avatar.GetComponentInChildren<PosingSystem>();
            var names = new Entry { avatarName = "A", toolNames = { tool.name }, prefabsNames = { avatar.name } };
            var official = new Entry { avatarName = "B", official = true, toolGuids = { GuidOf(tool) },
                toolNames = { tool.name }, prefabsNames = { avatar.name } };
            var catalog = Load();
            catalog.entries.Add(names);
            Assert.That(Cache.GetInstallRecommendation(catalog, tool, avatar), Is.Null);
            catalog.entries.Add(official);
            CollectionAssert.AreEqual(new[] { names, official }, Cache.GetMatchingEntries(catalog, target.gameObject, target.name));
            Assert.That(Cache.GetInstallRecommendation(catalog, tool, avatar), Is.SameAs(official));
            var user = new Entry { avatarName = "C", toolGuids = { GuidOf(tool) }, prefabsNames = { avatar.name } };
            catalog.entries.Add(user);
            Assert.That(Cache.GetInstallRecommendation(catalog, tool, avatar), Is.SameAs(user));
        }

        [Test]
        public void Browser_RefreshesWhenOnlyTheToolIsUnpackedOrRenamed_WithoutProjectSearch()
        {
            var avatar = New("Avatar");
            var obj = Child(avatar, tool);
            var original = Cache.GetBrowserMatchKey(avatar, obj);
            PrefabUtility.UnpackPrefabInstance(obj, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            var unpacked = Cache.GetBrowserMatchKey(avatar, obj);
            Assert.That(unpacked, Is.Not.EqualTo(original));
            obj.name = "User name";
            Assert.That(Cache.GetBrowserMatchKey(avatar, obj), Is.Not.EqualTo(unpacked));
            Assert.That(Cache.AssetSearchRequestCount, Is.Zero);
        }
    }
}
