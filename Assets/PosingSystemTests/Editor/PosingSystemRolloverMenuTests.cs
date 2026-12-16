using System.Linq;
using jp.unisakistudio.posingsystem;
using nadena.dev.modular_avatar.core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Avatars.ScriptableObjects;
using Object = UnityEngine.Object;

namespace jp.unisakistudio.posingsystemeditor.tests
{
    public class PosingSystemRolloverMenuTests
    {
        private GameObject root;
        private PosingSystem ps;
        private Transform settings;

        [SetUp] public void SetUp()
        {
            root = new GameObject("Rollover menu test");
            ps = root.AddComponent<PosingSystem>();
            root.AddComponent<ModularAvatarParameters>();
            ps.features = new PosingSystemFeatureSettings { mirror = false, footHeight = false, breathing = false, fingerGestureControl = false, rollover = true };
            settings = new GameObject("Settings").transform; settings.SetParent(root.transform, false);
            var mirror = Item(settings, "Mirror"); mirror.Control.parameter.name = "USSPS_Mirror";
        }
        [TearDown] public void TearDown() { Undo.ClearAll(); Object.DestroyImmediate(root); }

        private static ModularAvatarMenuItem Item(Transform parent, string name)
        {
            var obj = new GameObject(name); obj.transform.SetParent(parent, false);
            var item = obj.AddComponent<ModularAvatarMenuItem>();
            item.Control.type = VRCExpressionsMenu.Control.ControlType.Toggle;
            item.Control.parameter = new VRCExpressionsMenu.Control.Parameter();
            item.Control.name = item.label = name;
            return item;
        }

        [Test]
        public void MovedAndCopiedPosesWithTheSameNameRemainDirectTogglesAfterBuild()
        {
            var product = Item(root.transform, "Product");
            product.gameObject.AddComponent<ModularAvatarMenuInstaller>();
            product.Control.type = VRCExpressionsMenu.Control.ControlType.SubMenu;
            product.MenuSource = SubmenuSource.Children;
            ps.SubmenuRoot = new GameObject("Pose menus").transform;
            ps.SubmenuRoot.SetParent(product.transform, false);
            var group = Item(ps.SubmenuRoot, "Sitting");
            group.Control.type = VRCExpressionsMenu.Control.ControlType.SubMenu;
            group.MenuSource = SubmenuSource.Children;
            group.Control.parameter.name = "USSPS_LastMenu";
            group.Control.value = 22;
            var layer = new PosingSystem.LayerDefine("", "", "SitDeep", 22, "Sitting", new());
            ps.defines.Add(layer);
            ModularAvatarMenuItem AddPose(string id, int value)
            {
                layer.animations.Add(new PosingSystem.AnimationDefine
                    { displayName = "Relax", menuEntryId = id, enabled = true, typeParameterValue = value });
                var item = Item(group.transform, "Relax");
                item.Control.parameter.name = "SitDeep";
                item.Control.value = value;
                return item;
            }
            var moved = AddPose("first", 3);
            var original = AddPose("second", 7);
            ps.menuMoves.Add(new PosingSystem.MenuMove { item = "@pose/first", parent = "" });
            ps.menuMoves.Add(new PosingSystem.MenuMove { operation = "folder", item = "@box", parent = "", folderName = "Favorites" });
            ps.menuMoves.Add(new PosingSystem.MenuMove { operation = "copy", item = "@placed/copy", source = "@pose/second", parent = "@box" });

            PosingSystemMenuLayout.Apply(ps);

            void CheckToggle(ModularAvatarMenuItem item, Transform parent, float value)
            {
                Assert.That(item.transform.parent, Is.EqualTo(parent));
                Assert.That(item.Control.type, Is.EqualTo(VRCExpressionsMenu.Control.ControlType.Toggle));
                Assert.That(item.Control.name, Is.EqualTo("Relax"));
                Assert.That(item.Control.parameter.name, Is.EqualTo("SitDeep"));
                Assert.That(item.Control.value, Is.EqualTo(value));
            }
            CheckToggle(moved, product.transform, 3);
            CheckToggle(original, group.transform, 7);
            var folder = product.transform.Find("Favorites");
            Assert.That(folder.childCount, Is.EqualTo(1));
            var copy = folder.GetChild(0).GetComponent<ModularAvatarMenuItem>();
            Assert.That(copy, Is.Not.EqualTo(original));
            CheckToggle(copy, folder, 7);
            Assert.That(group.Control.type, Is.EqualTo(VRCExpressionsMenu.Control.ControlType.SubMenu));
            Assert.That(group.Control.parameter.name, Is.EqualTo("USSPS_LastMenu"));
            Assert.That(group.Control.value, Is.EqualTo(22f));
        }

        [Test]
        public void NewPoseAppearsInATrashedPoseTypeInPreviewAndBuild()
        {
            var product = Item(root.transform, "Product");
            product.gameObject.AddComponent<ModularAvatarMenuInstaller>();
            product.Control.type = VRCExpressionsMenu.Control.ControlType.SubMenu;
            product.MenuSource = SubmenuSource.Children;
            ps.SubmenuRoot = new GameObject("Pose menus").transform;
            ps.SubmenuRoot.SetParent(product.transform, false);
            var group = Item(ps.SubmenuRoot, "Standing");
            group.Control.type = VRCExpressionsMenu.Control.ControlType.SubMenu;
            group.Control.parameter.name = "USSPS_LastMenu";
            group.MenuSource = SubmenuSource.Children;
            var layer = new PosingSystem.LayerDefine("", "", "Pose", 0, "Standing", new());
            ps.defines.Add(layer);
            ModularAvatarMenuItem AddPose(string name, int value)
            {
                layer.animations.Add(new PosingSystem.AnimationDefine { displayName = name, enabled = true, typeParameterValue = value });
                var toggle = Item(group.transform, name);
                toggle.Control.parameter.name = "Pose";
                toggle.Control.value = value;
                return toggle;
            }
            var oldPose = AddPose("Old", 1);
            var key = PosingSystemMenuLayout.GroupId("Standing");
            var layout = PosingSystemMenuLayout.Read(ps);
            var serialized = new SerializedObject(ps);
            PosingSystemMenuWheel.SaveDeletion(serialized, layout, layout.Find(key), PosingSystemMenuLayout.Trash);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var newPose = AddPose("New", 2);
            Assert.That(PosingSystemMenuLayout.Read(ps).Find(key).Children.Single().Name, Is.EqualTo("New"));
            PosingSystemMenuLayout.Apply(ps);
            Assert.That(newPose.transform.parent, Is.EqualTo(group.transform));
            Assert.That(group.transform.IsChildOf(product.transform), Is.True);
            Assert.That(oldPose.transform.IsChildOf(product.transform), Is.False);
        }

        [Test]
        public void UpdatedProductKeepsNewItemsInsidePreviouslyTrashedFolders()
        {
            var product = Item(root.transform, "Product");
            product.gameObject.AddComponent<ModularAvatarMenuInstaller>();
            var group = Item(product.transform, "Settings");
            var nested = Item(group.transform, "Nested");
            foreach (var menu in new[] { product, group, nested })
            {
                menu.Control.type = VRCExpressionsMenu.Control.ControlType.SubMenu;
                menu.MenuSource = SubmenuSource.Children;
            }
            var oldItem = Item(nested.transform, "Old");
            var serialized = new SerializedObject(ps);
            var layout = PosingSystemMenuLayout.Read(ps);
            PosingSystemMenuWheel.SaveDeletion(serialized, layout, layout.Find("Settings"), PosingSystemMenuLayout.Trash);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Assert.That(PosingSystemMenuLayout.Read(ps).Find("Settings"), Is.Null);

            var addition = Item(nested.transform, "New");
            layout = PosingSystemMenuLayout.Read(ps);
            Assert.That(layout.Find("Settings/Nested").Children.Single().Menu, Is.EqualTo(addition));
            PosingSystemMenuLayout.Apply(ps);
            Assert.That(addition.transform.IsChildOf(product.transform), Is.True);
            Assert.That(oldItem.transform.IsChildOf(product.transform), Is.False);
        }

        [Test]
        public void MenuLayoutPromotesSelectedControlsInOrderAndSkipsDisabledControls()
        {
            var product = Item(root.transform, "Product");
            product.gameObject.AddComponent<ModularAvatarMenuInstaller>();
            product.Control.type = VRCExpressionsMenu.Control.ControlType.SubMenu;
            product.MenuSource = SubmenuSource.Children;
            var group = Item(product.transform, "Settings");
            group.Control.type = VRCExpressionsMenu.Control.ControlType.SubMenu;
            group.MenuSource = SubmenuSource.Children;
            var mirror = Item(group.transform, "Mirror");
            var feet = Item(product.transform, "Lock feet");
            var disabled = Item(group.transform, "Disabled");
            disabled.tag = "EditorOnly";

            PosingSystemMenuLayout.Apply(ps);
            Assert.That(mirror.transform.parent, Is.EqualTo(group.transform));
            ps.firstLevelMenuPaths.AddRange(new[] { "Settings/Disabled", "Lock feet", "Settings/Mirror", "Missing" });
            PosingSystemMenuLayout.Apply(ps);
            Assert.That(product.transform.GetChild(0), Is.EqualTo(feet.transform));
            Assert.That(product.transform.GetChild(1), Is.EqualTo(mirror.transform));
            Assert.That(disabled.transform.parent, Is.EqualTo(group.transform));
        }

        [Test]
        public void WheelMovesCanReorderMoveIntoFoldersAndReturnToRootWithoutEditingTheSource()
        {
            var product = Item(root.transform, "Product");
            product.gameObject.AddComponent<ModularAvatarMenuInstaller>();
            product.Control.type = VRCExpressionsMenu.Control.ControlType.SubMenu;
            product.MenuSource = SubmenuSource.Children;
            var folder = Item(product.transform, "Settings");
            folder.Control.type = VRCExpressionsMenu.Control.ControlType.SubMenu;
            folder.MenuSource = SubmenuSource.Children;
            var a = Item(product.transform, "A");
            var b = Item(folder.transform, "B");
            ps.menuMoves.Add(new PosingSystem.MenuMove { item = "A", parent = "Settings", before = "Settings/B" });
            ps.menuMoves.Add(new PosingSystem.MenuMove { item = "Settings", parent = "Settings" });
            var preview = PosingSystemMenuLayout.Read(ps);
            Assert.That(preview.Find("Settings").Children.Select(c => c.Menu.name), Is.EqualTo(new[] { "A", "B" }));
            Assert.That(a.transform.parent, Is.EqualTo(product.transform));
            ps.menuMoves.Add(new PosingSystem.MenuMove { item = "Settings/B", parent = "", before = "Settings" });
            PosingSystemMenuLayout.Apply(ps);
            Assert.That(product.transform.GetChild(0), Is.EqualTo(b.transform));
            Assert.That(folder.transform.GetChild(0), Is.EqualTo(a.transform));
        }

        [Test]
        public void MultiplePlacementsKeepIndependentIdsAndNeverRemoveAnOriginalWithItsFolder()
        {
            var product = Item(root.transform, "Product");
            product.gameObject.AddComponent<ModularAvatarMenuInstaller>();
            product.Control.type = VRCExpressionsMenu.Control.ControlType.SubMenu;
            product.MenuSource = SubmenuSource.Children;
            var feet = Item(product.transform, "Feet");
            feet.Control.parameter.name = "LocomotionLock";
            feet.Control.value = 1;
            var ordinary = Item(product.transform, "Original");
            ps.menuMoves.Add(new PosingSystem.MenuMove { operation = "folder", item = "@box", parent = "", folderName = "Favorites" });
            ps.menuMoves.Add(new PosingSystem.MenuMove { operation = "copy", item = "@first", source = "Feet", parent = "@box" });
            ps.menuMoves.Add(new PosingSystem.MenuMove { operation = "copy", item = "@second", source = "Feet", parent = "@box" });
            ps.menuMoves.Add(new PosingSystem.MenuMove { operation = "remove", item = "@first" });
            ps.menuMoves.Add(new PosingSystem.MenuMove { item = "Original", parent = "@box" });
            ps.menuMoves.Add(new PosingSystem.MenuMove { operation = "remove", item = "@box" });
            var projection = PosingSystemMenuLayout.Read(ps);
            Assert.That(projection.Find("@box").Children.Select(c => c.Path), Is.EqualTo(new[] { "@second", "Original" }));
            Assert.That(ordinary.transform.parent, Is.EqualTo(product.transform));
            PosingSystemMenuLayout.Apply(ps);
            var group = product.transform.Find("Favorites");
            Assert.That(ordinary.transform.parent, Is.EqualTo(group));
            var alias = group.GetChild(0).GetComponent<ModularAvatarMenuItem>();
            Assert.That(alias, Is.Not.EqualTo(feet));
            Assert.That(alias.Control.parameter.name, Is.EqualTo(feet.Control.parameter.name));
            Assert.That(alias.Control.value, Is.EqualTo(feet.Control.value));
            Assert.That(feet.transform.parent, Is.EqualTo(product.transform));
        }

        [Test]
        public void PaletteUsesFeatureTabSettingsAndEnablesBothBreathingSwitchesOnlyAtDrop()
        {
            var serialized = new SerializedObject(ps);
            serialized.FindProperty("features.breathing").boolValue = false;
            serialized.FindProperty("additiveBreathing.enabled").boolValue = false;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            foreach (var setting in PosingSystemSettingsInspector.MenuAdditions)
            {
                var key = PosingSystemMenuLayout.FeatureId(setting.Path);
                serialized.FindProperty(setting.Path).boolValue = false;
                PosingSystemMenuWheel.SaveCopy(serialized, key, "", null);
                Assert.That(serialized.FindProperty(setting.Path).boolValue, Is.True);
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(ps.menuMoves.Last().operation, Is.EqualTo(PosingSystemMenuLayout.Activate));
                PosingSystemMenuWheel.SaveCopy(serialized, key, "", null);
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(ps.menuMoves.Last().operation, Is.EqualTo(PosingSystemMenuLayout.Copy));
            }
            Assert.That(ps.features.breathing && ps.additiveBreathing.enabled, Is.True);
        }

        [Test]
        public void TrashingAFolderKeepsOtherPlacementsAndLetsThePaletteRestoreItsOriginals()
        {
            var product = Item(root.transform, "Product");
            product.gameObject.AddComponent<ModularAvatarMenuInstaller>();
            product.Control.type = VRCExpressionsMenu.Control.ControlType.SubMenu;
            product.MenuSource = SubmenuSource.Children;
            var feet = Item(product.transform, "Feet");
            feet.Control.parameter.name = "LocomotionLock";
            ps.menuMoves.Add(new PosingSystem.MenuMove { operation = "folder", item = "@box", parent = "", folderName = "Box" });
            ps.menuMoves.Add(new PosingSystem.MenuMove { operation = "copy", item = "@first", source = "Feet", parent = "" });
            ps.menuMoves.Add(new PosingSystem.MenuMove { item = "Feet", parent = "@box" });
            ps.menuMoves.Add(new PosingSystem.MenuMove { operation = "trash", item = "@box" });
            ps.menuMoves.Add(new PosingSystem.MenuMove { operation = "copy", item = "@restored", source = "Feet", parent = "" });
            var layout = PosingSystemMenuLayout.Read(ps);
            Assert.That(layout.Find("@box"), Is.Null);
            Assert.That(layout.Find("Feet"), Is.Null);
            Assert.That(layout.Originals.Count(e => e.Path == "Feet"), Is.EqualTo(1));
            Assert.That(layout.Root.Children.Select(e => e.Path), Is.EqualTo(new[] { "@first", "@restored" }));
            Assert.That(feet.transform.parent, Is.EqualTo(product.transform));
            PosingSystemMenuLayout.Apply(ps);
            Assert.That(product.transform.childCount, Is.EqualTo(2));
            foreach (Transform child in product.transform)
                Assert.That(child.GetComponent<ModularAvatarMenuItem>().Control.parameter.name, Is.EqualTo("LocomotionLock"));
        }
        [Test]
        public void LastFeaturePlacementDisablesTheCardAndReenablingRestoresOnePlacement()
        {
            var product = Item(root.transform, "Product");
            product.gameObject.AddComponent<ModularAvatarMenuInstaller>();
            product.Control.type = VRCExpressionsMenu.Control.ControlType.SubMenu;
            product.MenuSource = SubmenuSource.Children;
            var group = Item(product.transform, "Settings");
            group.Control.type = VRCExpressionsMenu.Control.ControlType.SubMenu;
            group.MenuSource = SubmenuSource.Children;
            var mirror = Item(group.transform, "Mirror");
            mirror.Control.parameter.name = "USSPS_Mirror";
            ps.features.mirror = true;
            ps.menuMoves.Add(new PosingSystem.MenuMove { operation = "folder", item = "@box", folderName = "Favorites", parent = "" });
            ps.menuMoves.Add(new PosingSystem.MenuMove { operation = "copy", item = "@copy", source = "Settings/Mirror", parent = "@box" });
            var serialized = new SerializedObject(ps);
            void Trash(string path)
            {
                var layout = PosingSystemMenuLayout.Read(ps);
                serialized.Update();
                PosingSystemMenuWheel.SaveDeletion(serialized, layout, layout.Find(path), PosingSystemMenuLayout.Trash);
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            const string feature = "features.mirror";
            Trash("Settings/Mirror");
            Assert.That(ps.features.mirror, Is.True);
            Trash("@box");
            Assert.That(ps.features.mirror, Is.False);
            serialized.Update();
            serialized.FindProperty(feature).boolValue = true;
            PosingSystemMenuWheel.RestoreFeature(serialized, feature);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var restored = PosingSystemMenuLayout.Read(ps).Find("Settings").Children.Single();
            Assert.That(restored.Name, Is.EqualTo("Mirror"));
            Trash(restored.Path);
            Assert.That(ps.features.mirror, Is.False);
            serialized.Update();
            PosingSystemMenuWheel.SaveCopy(serialized, PosingSystemMenuLayout.FeatureId(feature), "", null);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Assert.That(ps.features.mirror, Is.True);
            PosingSystemMenuLayout.Apply(ps);
            Assert.That(product.transform.Cast<Transform>().Count(t => t.name == "Mirror"), Is.EqualTo(1));
            Assert.That(group.transform.childCount, Is.Zero);
        }
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(true, true)]
        [TestCase(false, false)]
        public void ResynchronizingAfterEditorOnlyRemovalKeepsEnabledSettingsInTheirSubmenu(bool floor, bool rollover)
        {
            settings.name = "設定";
            var submenu = settings.gameObject.AddComponent<ModularAvatarMenuItem>();
            submenu.Control.type = VRCExpressionsMenu.Control.ControlType.SubMenu;
            ps.features.floating = floor;
            ps.features.rollover = rollover;
            PosingSystemFeatureUtility.Synchronize(ps);
            foreach (var item in root.GetComponentsInChildren<ModularAvatarMenuItem>(true))
                if (item != null && item.CompareTag("EditorOnly")) Object.DestroyImmediate(item.gameObject);
            PosingSystemFeatureUtility.Synchronize(ps);
            var controls = root.GetComponentsInChildren<ModularAvatarMenuItem>();
            Assert.That(controls.Count(m => m.name == PosingSystemFeatureUtility.FloorHeightMenuName), Is.EqualTo(floor ? 1 : 0));
            Assert.That(controls.Count(m => m.name == PosingSystemFeatureUtility.RollMenuName), Is.EqualTo(rollover ? 1 : 0));
            foreach (var item in controls.Where(m => m.name == PosingSystemFeatureUtility.FloorHeightMenuName ||
                m.name == PosingSystemFeatureUtility.RollMenuName))
                Assert.That(item.transform.parent, Is.SameAs(settings));
        }

        [TestCase(false)] [TestCase(true)]
        public void RolloverMenu_NewToggle_IsDirectAndIdempotent(bool undo)
        {
            PosingSystemFeatureUtility.Synchronize(ps, undo);
            PosingSystemFeatureUtility.Synchronize(ps, undo);
            AssertDirect();
            ps.features.rollover = false;
            PosingSystemFeatureUtility.Synchronize(ps, undo);
            var toggle = FindToggle();
            Assert.That(toggle.gameObject.activeSelf, Is.False);
            Assert.That(toggle.tag, Is.EqualTo("EditorOnly"));
            ps.features.rollover = true;
            PosingSystemFeatureUtility.Synchronize(ps, undo);
            AssertDirect();
        }

        [TestCase(false)] [TestCase(true)]
        public void RolloverMenu_MigratesOldSubmenu_AndPreservesCustomChildren(bool empty)
        {
            var old = Item(settings, "頭の傾きで寝返り（試験機能）");
            old.MenuSource = SubmenuSource.Children;
            old.Control.type = VRCExpressionsMenu.Control.ControlType.SubMenu;
            if (!empty) Item(old.transform, "寝返りを有効にする").Control.parameter.name = PosingSystemFeatureUtility.RollActive;
            var custom = Item(old.transform, "User control"); custom.Control.parameter.name = "UserParameter";
            PosingSystemFeatureUtility.Synchronize(ps);
            AssertDirect();
            Assert.That(old == null, Is.True);
            Assert.That(custom.transform.parent, Is.EqualTo(settings));
            Assert.That(custom.Control.parameter.name, Is.EqualTo("UserParameter"));
        }

        [Test] public void RolloverMenu_MigrationUndoRedo_RestoresHierarchyAndToggle()
        {
            var old = Item(settings, "頭の傾きで寝返り（試験機能）");
            old.MenuSource = SubmenuSource.Children; old.Control.type = VRCExpressionsMenu.Control.ControlType.SubMenu;
            var toggle = Item(old.transform, "寝返りを有効にする"); toggle.Control.parameter.name = PosingSystemFeatureUtility.RollActive;
            Undo.IncrementCurrentGroup(); var group = Undo.GetCurrentGroup();
            PosingSystemFeatureUtility.Synchronize(ps, true);
            Undo.FlushUndoRecordObjects(); Undo.CollapseUndoOperations(group); Undo.IncrementCurrentGroup();
            AssertDirect();
            Undo.PerformUndo();
            Assert.That(FindToggle().transform.parent.name, Is.EqualTo("頭の傾きで寝返り（試験機能）"));
            Undo.PerformRedo();
            AssertDirect();
        }

        [Test] public void RolloverMenu_CreationUndoRedo_RestoresConfiguredControl()
        {
            Undo.IncrementCurrentGroup(); var group = Undo.GetCurrentGroup();
            PosingSystemFeatureUtility.Synchronize(ps, true);
            Undo.FlushUndoRecordObjects(); Undo.CollapseUndoOperations(group); Undo.IncrementCurrentGroup();
            AssertDirect();
            Undo.PerformUndo();
            Assert.That(root.GetComponentsInChildren<ModularAvatarMenuItem>(true)
                .Any(m => m.Control.parameter?.name == PosingSystemFeatureUtility.RollActive), Is.False);
            Undo.PerformRedo();
            AssertDirect();
        }

        private ModularAvatarMenuItem FindToggle() => root.GetComponentsInChildren<ModularAvatarMenuItem>(true)
            .Single(m => m.Control.parameter?.name == PosingSystemFeatureUtility.RollActive);
        private void AssertDirect()
        {
            var toggle = FindToggle();
            Assert.That(toggle.transform.parent, Is.EqualTo(settings));
            Assert.That(toggle.Control.type, Is.EqualTo(VRCExpressionsMenu.Control.ControlType.Toggle));
            Assert.That(toggle.Control.name, Is.EqualTo("寝返り"));
            Assert.That(toggle.name, Is.EqualTo("寝返り"));
            Assert.That(toggle.label, Is.EqualTo("寝返り"));
            Assert.That(toggle.Control.value, Is.EqualTo(1));
            Assert.That(toggle.automaticValue, Is.False);
            Assert.That(toggle.gameObject.activeSelf, Is.True);
            Assert.That(root.GetComponentsInChildren<ModularAvatarMenuItem>(true)
                .Any(m => m.Control.type == VRCExpressionsMenu.Control.ControlType.SubMenu && m.name.Contains("寝返り")), Is.False);
        }
    }
}
