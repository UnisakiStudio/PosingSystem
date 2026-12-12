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
    }
}
