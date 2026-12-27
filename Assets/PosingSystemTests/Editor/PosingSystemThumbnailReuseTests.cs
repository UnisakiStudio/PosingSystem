using jp.unisakistudio.posingsystem;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace jp.unisakistudio.posingsystemeditor.tests
{
    public class PosingSystemThumbnailReuseTests
    {
        private string path, materialPath;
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
            if (materialPath != null) AssetDatabase.DeleteAsset(materialPath);
        }

        private Material SavedMaterial(string shader)
        {
            materialPath = AssetDatabase.GenerateUniqueAssetPath("Assets/USSPS_ThumbnailMaterial.mat");
            AssetDatabase.CreateAsset(new Material(Shader.Find(shader)), materialPath);
            return AssetDatabase.LoadAssetAtPath<Material>(materialPath);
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

        [Test]
        public void PreviewProtectsUnsavedRendererInputsAndReleasesUnclaimedCopies()
        {
            var mesh = new Mesh();
            var texture = new Texture2D(2, 2);
            var material = new Material(Shader.Find("Unlit/Texture")) { mainTexture = texture };
            try
            {
                var original = source.AddComponent<SkinnedMeshRenderer>();
                var skin = clone.AddComponent<SkinnedMeshRenderer>();
                var filter = clone.GetComponentInChildren<MeshFilter>();
                var renderer = filter.GetComponent<MeshRenderer>();
                original.sharedMesh = skin.sharedMesh = filter.sharedMesh = mesh;
                original.sharedMaterial = skin.sharedMaterial = renderer.sharedMaterial = material;
                filter.gameObject.SetActive(false);
                Mesh copiedMesh;
                Material copiedMaterial;
                Texture copiedTexture;
                using (var copies = new PosingSystemConverter.PreviewInputCopies())
                {
                    copies.Isolate(clone);
                    copiedMesh = skin.sharedMesh;
                    copiedMaterial = skin.sharedMaterial;
                    copiedTexture = copiedMaterial.mainTexture;
                    Assert.AreNotSame(mesh, copiedMesh);
                    Assert.AreNotSame(material, copiedMaterial);
                    Assert.AreNotSame(texture, copiedTexture);
                    Assert.AreSame(copiedMesh, filter.sharedMesh);
                    Assert.AreSame(copiedMaterial, renderer.sharedMaterial);
                    Assert.IsTrue(copiedMesh && copiedMaterial && copiedTexture);
                }
                Assert.IsTrue(copiedMesh == null && copiedMaterial == null && copiedTexture == null);
                Assert.IsTrue(mesh && material && texture);
                Assert.AreSame(mesh, original.sharedMesh);
                Assert.AreSame(material, original.sharedMaterial);
                Assert.AreSame(texture, material.mainTexture);
            }
            finally
            {
                Object.DestroyImmediate(mesh);
                Object.DestroyImmediate(material);
                Object.DestroyImmediate(texture);
            }
        }

        [Test]
        public void SavedMaterialIsCopiedOnlyWhenItsTextureIsUnsaved()
        {
            var material = SavedMaterial("Unlit/Texture");
            material.mainTexture = previous;
            var renderer = clone.GetComponentInChildren<MeshRenderer>();
            renderer.sharedMaterial = material;
            using (var copies = new PosingSystemConverter.PreviewInputCopies())
            {
                copies.Isolate(clone);
                Assert.AreEqual(material, renderer.sharedMaterial);
            }
            var texture = new Texture2D(2, 2);
            try
            {
                material.mainTexture = texture;
                using (var copies = new PosingSystemConverter.PreviewInputCopies())
                {
                    copies.Isolate(clone);
                    Assert.AreNotEqual(material, renderer.sharedMaterial);
                    Assert.IsTrue(renderer.sharedMaterial.mainTexture);
                    Assert.AreNotSame(texture, renderer.sharedMaterial.mainTexture);
                    Assert.AreSame(texture, material.mainTexture);
                }
                Assert.IsTrue(material && texture);
                Assert.AreSame(texture, material.mainTexture);
            }
            finally
            {
                material.mainTexture = previous;
                Object.DestroyImmediate(texture);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void CopiesUnsavedTexturesEvenInPropertiesMissingFromCurrentShader(bool saved)
        {
            var material = saved ? SavedMaterial("Unlit/Texture") : new Material(Shader.Find("Unlit/Color"));
            var textures = saved ? new Texture[] { new Texture2D(2, 2) }
                : new Texture[] { new Texture2D(2, 2), new Cubemap(2, TextureFormat.RGBA32, false),
                new Texture3D(2, 2, 2, TextureFormat.RGBA32, false) };
            var renderer = clone.GetComponentInChildren<MeshRenderer>();
            renderer.sharedMaterial = material;
            try
            {
                if (saved)
                {
                    material.mainTexture = textures[0];
                    material.shader = Shader.Find("Unlit/Color");
                }
                using var data = new SerializedObject(material);
                var slots = data.FindProperty("m_SavedProperties.m_TexEnvs");
                var start = saved ? 0 : slots.arraySize;
                if (!saved)
                {
                    slots.arraySize += textures.Length;
                    for (var i = 0; i < textures.Length; i++)
                    {
                        var slot = slots.GetArrayElementAtIndex(start + i);
                        slot.FindPropertyRelative("first").stringValue = "_OldProperty" + i;
                        slot.FindPropertyRelative("second.m_Texture").objectReferenceValue = textures[i];
                    }
                    data.ApplyModifiedPropertiesWithoutUndo();
                }
                Assert.AreEqual(textures[0], slots.GetArrayElementAtIndex(start)
                    .FindPropertyRelative("second.m_Texture").objectReferenceValue);
                using (var copies = new PosingSystemConverter.PreviewInputCopies())
                {
                    copies.Isolate(clone);
                    Assert.AreNotEqual(material, renderer.sharedMaterial);
                    using var copy = new SerializedObject(renderer.sharedMaterial);
                    var clonedSlots = copy.FindProperty("m_SavedProperties.m_TexEnvs");
                    for (var i = 0; i < textures.Length; i++)
                    {
                        var cloneSlot = clonedSlots.GetArrayElementAtIndex(start + i);
                        var texture = cloneSlot.FindPropertyRelative("second.m_Texture").objectReferenceValue;
                        Assert.IsInstanceOf(textures[i].GetType(), texture);
                        Assert.AreNotSame(textures[i], texture);
                    }
                }
                data.Update();
                for (var i = 0; i < textures.Length; i++)
                {
                    Assert.IsTrue(textures[i]);
                    var slot = slots.GetArrayElementAtIndex(start + i);
                    Assert.AreSame(textures[i], slot.FindPropertyRelative("second.m_Texture").objectReferenceValue);
                }
            }
            finally
            {
                if (!saved) Object.DestroyImmediate(material);
                foreach (var texture in textures) Object.DestroyImmediate(texture);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ChangesToSkinCullingRequireNewImages(bool changeBounds)
        {
            var skin = clone.AddComponent<SkinnedMeshRenderer>();
            skin.localBounds = new Bounds(Vector3.zero, Vector3.one);
            KeepFirstImage();
            var next = Begin();
            Assert.IsTrue(next.TryReuse(pose, built, camera, 64));
            next.Commit();
            if (changeBounds) skin.localBounds = new Bounds(Vector3.up, Vector3.one);
            else skin.updateWhenOffscreen = !skin.updateWhenOffscreen;
            Assert.IsFalse(Begin().TryReuse(pose, built, camera, 64));
        }

        [Test]
        public void ParticleMeshesAndLightCookiesUsePreviewCopies()
        {
            var mesh = new Mesh { vertices = new[] { Vector3.zero, Vector3.right, Vector3.up },
                triangles = new[] { 0, 1, 2 } };
            var second = Object.Instantiate(mesh);
            var texture = new Texture2D(2, 2);
            try
            {
                var light = clone.AddComponent<Light>();
                light.type = LightType.Directional;
                light.cookie = texture;
                var particles = clone.AddComponent<ParticleSystem>();
                particles.Stop();
                var emitter = particles.GetComponent<ParticleSystemRenderer>();
                emitter.renderMode = ParticleSystemRenderMode.Mesh;
                emitter.SetMeshes(new[] { mesh, second });
                var shape = particles.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Mesh;
                shape.mesh = mesh;
                using (var copies = new PosingSystemConverter.PreviewInputCopies())
                {
                    copies.Isolate(clone);
                    Assert.IsTrue(light.cookie && light.cookie != texture);
                    var slots = new Mesh[2];
                    Assert.AreEqual(2, emitter.GetMeshes(slots));
                    Assert.IsTrue(slots[0] && slots[0] != mesh && slots[1] && slots[1] != second);
                    Assert.AreSame(slots[0], shape.mesh);
                }
                Assert.IsTrue(mesh && second && texture);
            }
            finally
            {
                Object.DestroyImmediate(mesh);
                Object.DestroyImmediate(second);
                Object.DestroyImmediate(texture);
            }
        }

        [Test]
        public void CopiedRenderTextureRetainsItsPixels()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                Assert.Ignore("Requires a graphics device for RenderTexture.");
            var original = new RenderTexture(4, 4, 0);
            var readback = new Texture2D(1, 1);
            var material = new Material(Shader.Find("Unlit/Texture")) { mainTexture = original };
            var active = RenderTexture.active;
            try
            {
                original.Create();
                RenderTexture.active = original;
                GL.Clear(false, true, Color.magenta);
                RenderTexture.active = active;
                var renderer = clone.GetComponentInChildren<MeshRenderer>();
                renderer.sharedMaterial = material;
                using (var copies = new PosingSystemConverter.PreviewInputCopies())
                {
                    copies.Isolate(clone);
                    var duplicate = (RenderTexture)renderer.sharedMaterial.mainTexture;
                    Assert.AreNotSame(original, duplicate);
                    Assert.IsTrue(duplicate.IsCreated());
                    RenderTexture.active = duplicate;
                    readback.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
                    RenderTexture.active = active;
                    Assert.AreEqual(Color.magenta, readback.GetPixel(0, 0));
                }
                Assert.IsTrue(original.IsCreated());
            }
            finally
            {
                RenderTexture.active = active;
                Object.DestroyImmediate(material);
                Object.DestroyImmediate(readback);
                Object.DestroyImmediate(original);
            }
        }

        [TestCase("position")]
        [TestCase("normal")]
        [TestCase("uv")]
        [TestCase("color")]
        [TestCase("indices")]
        [TestCase("bindpose")]
        [TestCase("bone")]
        [TestCase("morph-position")]
        [TestCase("morph-normal")]
        [TestCase("morph-tangent")]
        [TestCase("morph-weight")]
        [TestCase("bounds")]
        public void GeneratedMeshDependsOnVisibleContentAcrossBuilds(string input)
        {
            var mesh = new Mesh();
            Mesh copy = null;
            try
            {
                var pose = Matrix4x4.identity;
                var v = new[] { Vector3.zero, Vector3.right, Vector3.up };
                var weight = new BoneWeight { boneIndex0 = 0, weight0 = 1 };
                mesh.vertices = v;
                mesh.triangles = new[] { 0, 1, 2 };
                mesh.normals = new[] { Vector3.back, Vector3.back, Vector3.back };
                mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.up };
                mesh.colors = new[] { Color.white, Color.white, Color.white };
                mesh.bindposes = new[] { pose, pose };
                mesh.boneWeights = new[] { weight, weight, weight };
                var empty = new Vector3[3];
                mesh.AddBlendShapeFrame("Face", 100, v, v, v);
                copy = Object.Instantiate(mesh);
                Assert.AreNotEqual(mesh.GetInstanceID(), copy.GetInstanceID());
                var original = PosingSystemThumbnailReuse.MeshFingerprint(mesh);
                Assert.AreEqual(original, PosingSystemThumbnailReuse.MeshFingerprint(copy));
                switch (input)
                {
                    case "position": copy.vertices = new[] { Vector3.one * .1f, Vector3.right, Vector3.up }; break;
                    case "normal": copy.normals = new[] { Vector3.forward, Vector3.back, Vector3.back }; break;
                    case "uv": copy.uv = new[] { Vector2.one, Vector2.right, Vector2.up }; break;
                    case "color": copy.colors = new[] { Color.black, Color.white, Color.white }; break;
                    case "indices": copy.triangles = new[] { 0, 2, 1 }; break;
                    case "bindpose": copy.bindposes = new[] { Matrix4x4.Translate(Vector3.up), pose }; break;
                    case "bone":
                        weight.boneIndex0 = 1;
                        copy.boneWeights = new[] { weight, weight, weight };
                        break;
                    case "bounds": copy.bounds = new Bounds(Vector3.one, Vector3.one); break;
                    default:
                        copy.ClearBlendShapes();
                        copy.AddBlendShapeFrame("Face", input == "morph-weight" ? 80 : 100,
                            input == "morph-position" ? empty : v, input == "morph-normal" ? empty : v,
                            input == "morph-tangent" ? empty : v);
                        break;
                }
                Assert.AreNotEqual(original, PosingSystemThumbnailReuse.MeshFingerprint(copy), input);
            }
            finally
            {
                if (copy != null) Object.DestroyImmediate(copy);
                Object.DestroyImmediate(mesh);
            }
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
