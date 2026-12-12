using jp.unisakistudio.posingsystem;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace jp.unisakistudio.posingsystemeditor.tests
{
    public class PosingSystemThumbnailReuseTests
    {
        private string path;
        private GameObject source, clone;
        private PosingSystem owner;
        private Camera camera;
        private AnimationClip built;
        private PosingSystem.AnimationDefine pose;
        private Texture2D previous;

        [SetUp]
        public void SetUp()
        {
            source = new GameObject("Source");
            source.AddComponent<VRCAvatarDescriptor>();
            owner = source.AddComponent<PosingSystem>();
            owner.thumbnailPackObject = ScriptableObject.CreateInstance<PosingSystemThumbnailPack>();
            path = AssetDatabase.GenerateUniqueAssetPath("Assets/USSPS_ThumbnailReuse.asset");
            AssetDatabase.CreateAsset(owner.thumbnailPackObject, path);
            previous = new Texture2D(64, 64, TextureFormat.ARGB32, false);
            previous.SetPixel(0, 0, Color.white);
            previous.Apply();
            AssetDatabase.AddObjectToAsset(previous, owner.thumbnailPackObject);
            EditorUtility.SetDirty(owner.thumbnailPackObject);
            AssetDatabase.SaveAssetIfDirty(owner.thumbnailPackObject);

            camera = PosingSystemConverter.CreateIconCamera();
            clone = new GameObject("Processed");
            var outfit = new GameObject("Outfit", typeof(MeshRenderer), typeof(MeshFilter));
            outfit.transform.SetParent(clone.transform, false);
            built = new AnimationClip();
            AnimationUtility.SetEditorCurve(built, EditorCurveBinding.FloatCurve("", typeof(Animator), "RootT.x"),
                AnimationCurve.Constant(0, 1, 0));
            pose = new PosingSystem.AnimationDefine(built, "Pose") { enabled = true };
        }

        [TearDown]
        public void TearDown()
        {
            if (camera != null) Object.DestroyImmediate(camera.gameObject);
            if (source != null) Object.DestroyImmediate(source);
            if (clone != null) Object.DestroyImmediate(clone);
            if (built != null) Object.DestroyImmediate(built);
            if (path != null) AssetDatabase.DeleteAsset(path);
        }

        private PosingSystemThumbnailReuse Begin(bool reuse = true)
        {
            var capture = new PosingSystemThumbnailReuse(owner, new PosingSystem.BaseAnimationDefine[] { pose }, reuse);
            pose.previewImage = null;
            capture.Prepare(clone);
            return capture;
        }

        private void KeepFirstImage()
        {
            var first = Begin();
            Assert.IsFalse(first.TryReuse(pose, built, camera, 64));
            pose.previewImage = previous;
            first.Rendered(pose);
            first.Commit();
        }

        [Test]
        public void ReusesOnlyPreviousSuccessfulImageAndManualRefreshForcesAnotherCapture()
        {
            KeepFirstImage();
            var second = Begin();
            Assert.IsTrue(second.TryReuse(pose, built, camera, 64));
            Assert.AreSame(previous, pose.previewImage);
            Assert.IsTrue(second.AllReused);
            second.Commit();

            var manual = Begin(false);
            Assert.IsFalse(manual.TryReuse(pose, built, camera, 64));
            Assert.IsFalse(manual.AllReused);
            // A rejected preprocessing run restores the user's references but publishes no cache.
            pose.previewImage = previous;
            Assert.IsFalse(Begin().TryReuse(pose, built, camera, 64));
        }

        [TestCase("outfit")]
        [TestCase("camera")]
        [TestCase("size")]
        [TestCase("clip")]
        [TestCase("settings")]
        [TestCase("event")]
        [TestCase("pixels")]
        [TestCase("disabled")]
        [TestCase("material-properties")]
        public void ChangedRenderInputRequiresRecapture(string input)
        {
            KeepFirstImage();
            var outfit = clone.transform.GetChild(0);
            switch (input)
            {
                case "outfit": outfit.localPosition = Vector3.one; break;
                case "camera": camera.transform.position = Vector3.right; break;
                case "clip":
                    AnimationUtility.SetEditorCurve(built, EditorCurveBinding.FloatCurve("", typeof(Animator), "RootT.x"),
                        AnimationCurve.Linear(0, 0, 1, 1));
                    break;
                case "settings":
                    var settings = AnimationUtility.GetAnimationClipSettings(built);
                    settings.mirror = !settings.mirror;
                    AnimationUtility.SetAnimationClipSettings(built, settings);
                    break;
                case "event": AnimationUtility.SetAnimationEvents(built, new[] { new AnimationEvent() }); break;
                case "pixels": previous.SetPixel(0, 0, Color.red); previous.Apply(); break;
                case "disabled": pose.enabled = false; break;
                case "material-properties":
                    var properties = new MaterialPropertyBlock();
                    properties.SetColor("_Color", Color.blue);
                    outfit.GetComponent<Renderer>().SetPropertyBlock(properties);
                    break;
            }
            var next = Begin();
            Assert.IsFalse(next.TryReuse(pose, built, camera, input == "size" ? 256 : 64));
            Assert.IsFalse(next.AllReused);
            Assert.IsNull(pose.previewImage);
        }
    }
}
