#if NDMF && MODULAR_AVATAR
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using jp.unisakistudio.posingsystem;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace jp.unisakistudio.posingsystemeditor
{
    // A single successful capture per owner and domain. Never hold a build clone, generated
    // motion, texture or material in the cache. Reuse only images still assigned by the user.
    internal sealed class PosingSystemThumbnailReuse
    {
        private sealed class Album : Dictionary<int, Hash128> { }
        private static readonly ConditionalWeakTable<PosingSystem, Album> Albums = new();
        private readonly PosingSystem owner;
        private readonly Album previous;
        private readonly Dictionary<PosingSystem.BaseAnimationDefine, Texture2D> images = new();
        private readonly Dictionary<PosingSystem.AnimationDefine, Hash128> keys = new();
        private readonly HashSet<PosingSystem.AnimationDefine> complete = new();
        private readonly int expected;
        private int reused;
        private Hash128 common;
        private Renderer[] renderers;
        private Transform[] bones;
        private bool ready;

        internal bool AllReused => expected > 0 && reused == expected;

        internal PosingSystemThumbnailReuse(PosingSystem owner, PosingSystem.BaseAnimationDefine[] poses, bool reuse)
        {
            this.owner = owner;
            expected = poses.Length;
            if (reuse && Albums.TryGetValue(owner, out previous))
                foreach (var pose in poses)
                    if (pose.previewImage != null) images[pose] = pose.previewImage;
            // A failed run must not certify any new image. The caller restores the old
            // assignments and the next attempt takes fresh photographs.
            Albums.Remove(owner);
        }

        // Called exactly once, after this run's VRCSDK / NDMF callbacks have succeeded.
        internal void Prepare(GameObject avatar)
        {
            try
            {
                if (owner.thumbnailPackObject == null || avatar.GetComponentInChildren<Cloth>() != null ||
                    UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null) return;
                var source = owner.GetAvatar();
                if (source == null) return;
                common.Append(source.GetInstanceID());
                common.Append(owner.thumbnailPackObject.GetInstanceID());
                common.Append((int)EditorUserBuildSettings.activeBuildTarget);
                common.Append(QualitySettings.GetQualityLevel());
                common.Append((int)QualitySettings.activeColorSpace);
                common.Append((int)QualitySettings.skinWeights);
                common.Append((int)RenderSettings.ambientMode);
                common.Append(RenderSettings.ambientIntensity);
                common.Append(RenderSettings.reflectionIntensity);
                common.Append(RenderSettings.fog ? 1 : 0);
                common.Append(RenderSettings.fogDensity);
                common.Append(RenderSettings.fogStartDistance);
                common.Append(RenderSettings.fogEndDistance);
                common.Append((int)RenderSettings.fogMode);
                var fog = RenderSettings.fogColor;
                common.Append(ref fog);
                var ambient = RenderSettings.ambientProbe;
                common.Append(ref ambient);
                if (!MaterialInput(RenderSettings.skybox)) return;
                foreach (var light in Object.FindObjectsOfType<Light>())
                {
                    if (!light.isActiveAndEnabled || (light.cullingMask & (1 << PosingSystem.PreviewMask)) == 0) continue;
                    if (light.transform.IsChildOf(avatar.transform) || light.cookie != null) return;
                    common.Append(EditorJsonUtility.ToJson(light));
                    var matrix = light.transform.localToWorldMatrix;
                    common.Append(ref matrix);
                }

                // A second visible object on the camera's layer can occlude the photograph.
                foreach (var other in Object.FindObjectsOfType<Renderer>())
                    if (other.enabled && other.gameObject.layer == PosingSystem.PreviewMask &&
                        !other.transform.IsChildOf(avatar.transform)) return;

                renderers = avatar.GetComponentsInChildren<Renderer>();
                var transforms = new List<Transform>();
                common.Append(renderers.Length);
                foreach (var renderer in renderers)
                {
                    if (renderer.HasPropertyBlock()) return;
                    Mesh mesh;
                    transforms.Add(renderer.transform);
                    if (renderer is SkinnedMeshRenderer skin)
                    {
                        mesh = skin.sharedMesh;
                        var skinBones = skin.bones;
                        common.Append(skinBones.Length);
                        transforms.AddRange(skinBones);
                        transforms.Add(skin.rootBone);
                        common.Append((int)skin.quality);
                        var bounds = skin.localBounds;
                        common.Append(ref bounds);
                        common.Append(skin.updateWhenOffscreen ? 1 : 0);
                    }
                    else if (renderer is MeshRenderer ordinary && ordinary.additionalVertexStreams == null)
                    {
                        common.Append(-1);
                        mesh = renderer.GetComponent<MeshFilter>()?.sharedMesh;
                    }
                    else return;
                    common.Append(mesh != null ? 1 : 0);
                    if (mesh != null && !AssetInput(mesh)) return;
                    common.Append(renderer.sortingLayerID);
                    common.Append(renderer.sortingOrder);
                    common.Append((int)renderer.shadowCastingMode);
                    common.Append(renderer.receiveShadows ? 1 : 0);
                    var materials = renderer.sharedMaterials;
                    common.Append(materials.Length);
                    foreach (var material in materials)
                        if (!MaterialInput(material)) return;
                }
                bones = transforms.ToArray();
                ready = true;
            }
            catch (System.Exception) { ready = false; } // Unknown dependencies require fresh images.
        }

        private readonly Dictionary<string, Hash128> dependencies = new();
        private readonly Dictionary<int, Hash128> generated = new();
        private bool AssetInput(Object asset)
        {
            if (asset == null || !EditorUtility.IsPersistent(asset) || EditorUtility.IsDirty(asset)) return false;
            var path = AssetDatabase.GetAssetPath(asset);
            if (string.IsNullOrEmpty(path)) return false;
            // NDMF replaces its temporary build containers on every SDK callback. Their IDs and
            // dependency hashes change even when AAO emits exactly the same geometry and materials.
            // Only these disposable inputs use content comparison. Authored assets keep their IDs.
            if (path.StartsWith("Packages/nadena.dev.ndmf/__Generated/_PosingSystem_ProcessedPreview_", System.StringComparison.Ordinal))
            {
                var id = asset.GetInstanceID();
                if (!generated.TryGetValue(id, out var fingerprint))
                {
                    if (asset is Mesh mesh && mesh.isReadable) fingerprint = MeshFingerprint(mesh);
                    else if (asset is Material material && material.shader != null)
                    {
                        fingerprint = Hash128.Compute(EditorJsonUtility.ToJson(material));
                        var shader = material.shader;
                        if (!EditorUtility.IsPersistent(shader) || EditorUtility.IsDirty(shader)) return false;
                        fingerprint.Append(shader.GetInstanceID());
                        var dependency = AssetDatabase.GetAssetDependencyHash(AssetDatabase.GetAssetPath(shader));
                        fingerprint.Append(ref dependency);
                    }
                    else return false;
                    generated.Add(id, fingerprint);
                }
                common.Append(ref fingerprint);
                return true;
            }
            if (!dependencies.TryGetValue(path, out var hash))
                dependencies[path] = hash = AssetDatabase.GetAssetDependencyHash(path);
            common.Append(asset.GetInstanceID());
            common.Append(ref hash);
            return true;
        }

        // Read the final build mesh once per capture, never once per pose. The vertex streams
        // alone omit morph targets, bind poses and skinning with more than four influences.
        internal static Hash128 MeshFingerprint(Mesh mesh)
        {
            var hash = new Hash128();
            var bounds = mesh.bounds;
            hash.Append(ref bounds);
            hash.Append(mesh.vertexCount);
            hash.Append(mesh.GetVertexAttributes());
            using (var snapshot = Mesh.AcquireReadOnlyMeshData(mesh))
            {
                var data = snapshot[0];
                hash.Append(data.vertexBufferCount);
                for (var stream = 0; stream < data.vertexBufferCount; stream++)
                    hash.Append(data.GetVertexData<byte>(stream));
                hash.Append((int)data.indexFormat);
                if (data.indexFormat == UnityEngine.Rendering.IndexFormat.UInt16)
                    hash.Append(data.GetIndexData<ushort>());
                else hash.Append(data.GetIndexData<uint>());
                hash.Append(data.subMeshCount);
                for (var i = 0; i < data.subMeshCount; i++)
                {
                    var sub = data.GetSubMesh(i);
                    hash.Append(ref sub);
                }
            }
            hash.Append(mesh.bindposes);
            if (mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.BlendWeight))
            {
                hash.Append(mesh.GetBonesPerVertex());
                hash.Append(mesh.GetAllBoneWeights());
            }
            hash.Append(mesh.blendShapeCount);
            if (mesh.blendShapeCount == 0) return hash;
            var positions = new Vector3[mesh.vertexCount];
            var normals = new Vector3[mesh.vertexCount];
            var tangents = new Vector3[mesh.vertexCount];
            for (var i = 0; i < mesh.blendShapeCount; i++)
            {
                hash.Append(mesh.GetBlendShapeName(i));
                var frames = mesh.GetBlendShapeFrameCount(i);
                hash.Append(frames);
                for (var j = 0; j < frames; j++)
                {
                    hash.Append(mesh.GetBlendShapeFrameWeight(i, j));
                    mesh.GetBlendShapeFrameVertices(i, j, positions, normals, tangents);
                    hash.Append(positions);
                    hash.Append(normals);
                    hash.Append(tangents);
                }
            }
            return hash;
        }

        private bool MaterialInput(Material material)
        {
            if (material == null) { common.Append(0); return true; }
            if (material.shader == null || !AssetInput(material)) return false;
            common.Append(material.ComputeCRC());
            foreach (var name in material.GetTexturePropertyNames())
            {
                var texture = material.GetTexture(name);
                if (texture == null) continue;
                if (texture is RenderTexture || !EditorUtility.IsPersistent(texture) || EditorUtility.IsDirty(texture)) return false;
                common.Append(texture.GetInstanceID());
                common.Append(unchecked((int)texture.updateCount));
                var hash = texture.imageContentsHash;
                common.Append(ref hash);
            }
            return true;
        }

        // Sampling and camera framing always run. Compare the actual pose, including any
        // changes the external build made to clothing, skinning or the generated motion.
        internal bool TryReuse(PosingSystem.AnimationDefine pose, AnimationClip clip, Camera camera, int size)
        {
            if (!ready || pose == null || !pose.enabled || pose.isCustomIcon || pose.animationClip == null || clip == null)
                return false;
            try
            {
                var key = common;
                if (!AppendMotion(ref key, clip)) return false;
                key.Append(size);
                key.Append(pose.displayName ?? "");
                key.Append(pose.isRollover ? 1 : 0);
                key.Append(pose.animationClip.GetInstanceID());
                key.Append(camera.cullingMask);
                var view = camera.worldToCameraMatrix;
                var projection = camera.projectionMatrix;
                key.Append(ref view);
                key.Append(ref projection);
                foreach (var bone in bones)
                {
                    var world = bone != null ? bone.localToWorldMatrix : Matrix4x4.zero;
                    key.Append(ref world);
                }
                foreach (var renderer in renderers)
                {
                    if (renderer.HasPropertyBlock()) return false;
                    key.Append(renderer.enabled && renderer.gameObject.activeInHierarchy && !renderer.forceRenderingOff ? 1 : 0);
                    if (renderer is SkinnedMeshRenderer skin && skin.sharedMesh != null)
                        for (int i = 0, count = skin.sharedMesh.blendShapeCount; i < count; i++)
                            key.Append(skin.GetBlendShapeWeight(i));
                }
                keys[pose] = key;
                if (!images.TryGetValue(pose, out var image) || image == null || image.width != size ||
                    image.height != size || !previous.TryGetValue(image.GetInstanceID(), out var saved) ||
                    !MatchesPack(image) || saved != WithPixels(key, image)) return false;
                pose.previewImage = image;
                complete.Add(pose);
                reused++;
                return true;
            }
            catch (System.Exception) { return false; }
        }

        // These generated clips are new objects on every build. Reading their curves directly
        // avoids serializing Unity's second copy of the same keyframes for the Animation window.
        private static bool AppendMotion(ref Hash128 key, AnimationClip clip)
        {
            if (AnimationUtility.GetObjectReferenceCurveBindings(clip).Length != 0 ||
                AnimationUtility.GetAnimationEvents(clip).Length != 0) return false;
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            if (settings.additiveReferencePoseClip != null || settings.hasAdditiveReferencePose) return false;
            key.Append(clip.frameRate);
            key.Append(clip.length);
            key.Append((int)clip.wrapMode);
            key.Append(settings.startTime);
            key.Append(settings.stopTime);
            key.Append(settings.orientationOffsetY);
            key.Append(settings.level);
            key.Append(settings.cycleOffset);
            key.Append(settings.loopTime ? 1 : 0);
            key.Append(settings.loopBlend ? 1 : 0);
            key.Append(settings.loopBlendOrientation ? 1 : 0);
            key.Append(settings.loopBlendPositionY ? 1 : 0);
            key.Append(settings.loopBlendPositionXZ ? 1 : 0);
            key.Append(settings.keepOriginalOrientation ? 1 : 0);
            key.Append(settings.keepOriginalPositionY ? 1 : 0);
            key.Append(settings.keepOriginalPositionXZ ? 1 : 0);
            key.Append(settings.heightFromFeet ? 1 : 0);
            key.Append(settings.mirror ? 1 : 0);
            var bindings = AnimationUtility.GetCurveBindings(clip);
            key.Append(bindings.Length);
            foreach (var binding in bindings)
            {
                if (binding.type != typeof(Animator) && binding.type != typeof(Transform)) return false;
                var curve = AnimationUtility.GetEditorCurve(clip, binding);
                if (curve == null) return false;
                key.Append(binding.type == typeof(Animator) ? 0 : 1);
                key.Append(binding.path);
                key.Append(binding.propertyName);
                key.Append((int)curve.preWrapMode);
                key.Append((int)curve.postWrapMode);
                key.Append(curve.keys);
            }
            return true;
        }

        private bool MatchesPack(Texture2D image) => image.isReadable && AssetDatabase.IsSubAsset(image) &&
            AssetDatabase.GetAssetPath(image) == AssetDatabase.GetAssetPath(owner.thumbnailPackObject);

        private static Hash128 WithPixels(Hash128 value, Texture2D image)
        {
            value.Append((int)image.format);
            value.Append(image.GetRawTextureData());
            return value;
        }

        internal void Rendered(PosingSystem.AnimationDefine pose)
        {
            if (pose != null && keys.ContainsKey(pose)) complete.Add(pose);
        }

        internal void Commit()
        {
            var album = new Album();
            foreach (var pose in complete)
            {
                var image = pose.previewImage;
                if (image == null) continue;
                try
                {
                    if (MatchesPack(image)) album[image.GetInstanceID()] = WithPixels(keys[pose], image);
                }
                catch (System.Exception) { /* Leave an unreadable image out of the next run. */ }
            }
            Albums.Remove(owner);
            if (album.Count != 0) Albums.Add(owner, album);
        }
    }
}
#endif
