using jp.unisakistudio.posingsystem;
using nadena.dev.modular_avatar.core;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace jp.unisakistudio.posingsystemeditor.tests
{
    public class PosingSystemPreviewOwnershipTests
    {
        [TestCase(HideFlags.None)]
        [TestCase(HideFlags.HideAndDontSave)]
        public void MatchingNameDoesNotTransferOwnership(HideFlags flags)
        {
            PosingSystemEditor.CleanupAllPreviewAvatars();
            var other = new GameObject("PreviewAvatarRoot") { hideFlags = flags };
            var child = new GameObject("CustomerChild");
            child.transform.SetParent(other.transform);
            try
            {
                var ours = PosingSystemEditor.GetPreviewAvatarRoot();
                Assert.AreNotSame(other, ours.gameObject);
                ours.name = "Renamed preview";
                Assert.AreSame(ours, PosingSystemEditor.GetPreviewAvatarRoot());

                PosingSystemEditor.CleanupAllPreviewAvatars();
                Assert.IsTrue(ours == null);
                Assert.IsTrue(other != null && child != null);
                Assert.AreSame(other.transform, child.transform.parent);
                Assert.AreEqual(flags, other.hideFlags);
            }
            finally
            {
                PosingSystemEditor.CleanupAllPreviewAvatars();
                if (other != null) Object.DestroyImmediate(other);
            }
        }

        [Test]
        public void OnlyOurPreviewIsIgnoredWhenLookingForControllerUsers()
        {
            var path = AssetDatabase.GenerateUniqueAssetPath("Assets/USSPS_PreviewOwnership.controller");
            var avatar = new GameObject("Owner");
            var other = new GameObject("PreviewAvatarRoot");
            try
            {
                var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
                var metadata = ScriptableObject.CreateInstance<PosingSystemGeneratedAsset>();
                AssetDatabase.AddObjectToAsset(metadata, controller);
                AssetDatabase.SaveAssetIfDirty(controller);
                avatar.AddComponent<VRCAvatarDescriptor>();
                var ps = avatar.AddComponent<PosingSystem>();
                avatar.AddComponent<ModularAvatarMergeAnimator>().animator = controller;

                var clone = Object.Instantiate(avatar, PosingSystemEditor.GetPreviewAvatarRoot());
                PosingSystemEditor.SetPreviewAvatarVisibility(clone, false);
                ps.previewAvatarObject = clone;
                Assert.AreSame(controller, clone.GetComponent<ModularAvatarMergeAnimator>().animator);
                Assert.IsFalse(PosingSystemGeneratedControllers.HasOtherUsers(metadata, avatar));

                other.SetActive(false);
                var external = other.AddComponent<ModularAvatarMergeAnimator>();
                external.animator = controller;
                Assert.IsTrue(PosingSystemGeneratedControllers.HasOtherUsers(metadata, avatar));
                external.animator = null;

                other.hideFlags = HideFlags.HideAndDontSave;
                other.AddComponent<Animator>().runtimeAnimatorController = controller;
                Assert.IsTrue(PosingSystemGeneratedControllers.HasOtherUsers(metadata, avatar));

                PosingSystemEditor.CleanupAllPreviewAvatars();
                Assert.IsNull(ps.previewAvatarObject);
                Assert.IsTrue(other != null);
            }
            finally
            {
                PosingSystemEditor.CleanupAllPreviewAvatars();
                if (other != null) Object.DestroyImmediate(other);
                Object.DestroyImmediate(avatar);
                AssetDatabase.DeleteAsset(path);
            }
        }
    }
}
