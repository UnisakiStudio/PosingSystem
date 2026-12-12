using System.Linq;
using jp.unisakistudio.posingsystem;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace jp.unisakistudio.posingsystemeditor.tests
{
    public partial class PosingSystemHumanoidFeatureTests
    {
        [TestCase(false, false)]
        [TestCase(true, true)]
        public void ThumbnailFailure_RestoresEntirePackWhenOneCameraFails(bool prebuild, bool failOnOverride)
        {
            var ps = UserSettings(out var pose);
            var other = new PosingSystem.OverrideAnimationDefine();
            ps.overrideDefines.Add(other);
            var clone = Object.Instantiate(root);
            var pack = ScriptableObject.CreateInstance<PosingSystemThumbnailPack>();
            var path = AssetDatabase.GenerateUniqueAssetPath("Assets/USSPS_ThumbnailFailure.asset");
            try
            {
                AssetDatabase.CreateAsset(pack, path);
                ps.thumbnailPackObject = pack;
                ps.savedInstanceId = GlobalObjectId.GetGlobalObjectIdSlow(ps).ToString();
                var first = pose.previewImage = new Texture2D(4, 4);
                var second = other.previewImage = new Texture2D(4, 4);
                AssetDatabase.AddObjectToAsset(first, pack);
                AssetDatabase.AddObjectToAsset(second, pack);
                EditorUtility.SetDirty(pack);
                AssetDatabase.SaveAssetIfDirty(pack);

                PosingSystem.BaseAnimationDefine failed = failOnOverride ? other : pose;
                PosingSystem.BaseAnimationDefine completed = failOnOverride ? pose : other;
                failed.animationClip = null;
                Texture2D partial = null;
                Assert.Throws<System.NullReferenceException>(() => PosingSystemEditor.RenewThumbnails(ps, prebuild,
                    (owner, pictures) =>
                    {
                        Assert.That(pose.previewImage, Is.Null);
                        Assert.That(other.previewImage, Is.Null);
                        partial = completed.previewImage = new Texture2D(4, 4);
                        AssetDatabase.AddObjectToAsset(partial, pack);
                        // Losing the camera causes a real capture exception before the GPU is needed.
                        PosingSystemConverter.TakeIconScreenshotCore(failed, owner, null, clone, true, null, pictures);
                    }));

                Assert.That(AnimationMode.InAnimationMode(), Is.False);
                Assert.That(ps.thumbnailPackObject, Is.SameAs(pack));
                Assert.That(pose.previewImage, Is.SameAs(first));
                Assert.That(other.previewImage, Is.SameAs(second));
                Assert.That(partial == null, Is.True);
                Assert.That(AssetDatabase.LoadAllAssetRepresentationsAtPath(path).OfType<Texture2D>(),
                    Is.EquivalentTo(new[] { first, second }));
            }
            finally
            {
                Object.DestroyImmediate(clone);
                AssetDatabase.DeleteAsset(path);
            }
        }
    }
}
