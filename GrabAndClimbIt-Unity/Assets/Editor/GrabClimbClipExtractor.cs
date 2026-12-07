// GrabClimbClipExtractor.cs - the Unity editor tool that turns the Blender climb export into the shipped assets.
// Editor-only. Turns the Blender export of the climb clip into the shipped assets (T-004, D-007, D-011).
//
//  * Source: Assets/_Reference/GrabClimbSource.fbx (git-ignored: it carries the rip-derived player skeleton, D-011).
//    It is imported as Humanoid with root motion NOT baked into the pose, so the body pose plays in place and the
//    body's travel (up onto the ledge) becomes the RootT curves.
//  * Output (committed, in the "grabandclimbit" bundle):
//      Assets/GrabAndClimbIt/Animations/GrabClimb.anim humanoid muscle curves only, no skeleton data
//      Assets/GrabAndClimbIt/Animations/GrabClimbPath.json root travel per frame in metres (character space:
//                                                            x right, y up, z forward); the mod moves the player along
//                                                            it
//  * The JSON also carries clip facts measured on the clip played IN PLACE (PlayableGraph on the source avatar, as the
//  game plays it, D-015):
//    footLiftStart / footLiftEnd (how far the in-place pose holds the feet above the root at the first / last frame),
//    ledgeHeight and wallDistance (where the gripping wrists put the ledge top and face, relative to the root at the
//    first frame), gripStart / gripEnd (s).
//  * Menu "Valheim/GrabAndClimbIt/Extract GrabClimb clip". Batch: -executeMethod
//  GrabAndClimbIt.EditorTools.GrabClimbClipExtractor.Extract
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace GrabAndClimbIt.EditorTools
{
    public static class GrabClimbClipExtractor
    {
        private const string SourcePath = "Assets/_Reference/GrabClimbSource.fbx";
        private const string OutputFolder = "Assets/GrabAndClimbIt/Animations";
        private const string ClipPath = OutputFolder + "/GrabClimb.anim";
        private const string PathJsonPath = OutputFolder + "/GrabClimbPath.json";
        private const string BundleName = "grabandclimbit";
        private const string ClipName = "GrabClimb";
        // the clip's last frame comes from the FBX take (Blender LAST_FRAME): a fixed 52 cut the re-timed 59-frame clip
        // (2026-12-06)
        private static int s_lastFrame;
        // palms on the ledge: GRIP_FIRST / GRIP_LAST in GrabAndClimbIt-Blender/scripts/author_climb_blocking.py (and
        // GripWindow.GrabClimb in the mod)
        private const int GripFirstFrame = 5;
        private const int GripLastFrame = 38;
        // where the wrist sits on a gripping hand (Blender HAND_ON_LEDGE): above the ledge top and out from the face
        // (m)
        private const float WristAboveTop = 0.04f;
        private const float WristOutFromFace = 0.03f;
        private const string Log = "GrabClimbClipExtractor";

        [MenuItem("Valheim/GrabAndClimbIt/Extract GrabClimb clip")]
        public static void Extract()
        {
            var importer = AssetImporter.GetAtPath(SourcePath) as ModelImporter;
            if (importer == null)
            {
                Debug.LogError($"{Log}: source missing - path={SourcePath} (run " +
                    $"GrabAndClimbIt-Blender/scripts/export_climb_clip.py first)");
                return;
            }
            ConfigureImporter(importer);
            AnimationClip source = LoadClip();
            Avatar avatar = AssetDatabase.LoadAssetAtPath<Avatar>(SourcePath);
            if (source == null || avatar == null || !avatar.isHuman || !avatar.isValid)
            {
                Debug.LogError($"{Log}: import failed - clip={(source != null ? source.name : "<none>")}, " +
                    $"avatar={(avatar != null ? avatar.name : "<none>")}, " +
                        $"human={(avatar != null && avatar.isHuman)}, valid={(avatar != null && avatar.isValid)}");
                return;
            }
            Directory.CreateDirectory(OutputFolder);
            int curves = WriteClip(source);
            float humanScale = MeasureHumanScale(avatar);
            ClipFacts facts = MeasureInPlace(source, avatar, humanScale);
            Vector3 travel = WritePath(source, humanScale, facts);
            AssignBundle(ClipPath);
            AssignBundle(PathJsonPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"{Log}: extracted - clip={ClipPath}, curves={curves}, length={source.length:F3}s, " +
                $"fps={source.frameRate}, human={source.humanMotion}, humanScale={humanScale:F3}, " +
                    $"travel=({travel.x:F2}, {travel.y:F2}, {travel.z:F2})m, {facts}");
        }

        private static void ConfigureImporter(ModelImporter importer)
        {
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            ModelImporterClipAnimation take =
                importer.defaultClipAnimations.Length > 0 ? importer.defaultClipAnimations[0] : null;
            s_lastFrame = take != null ? Mathf.RoundToInt(take.lastFrame) : 0;
            Debug.Log($"{Log}: take {(take != null ? take.takeName : "<none>")} frames 0..{s_lastFrame}");
            var clip = new ModelImporterClipAnimation
            {
                name = ClipName,
                takeName = take != null ? take.takeName : ClipName,
                firstFrame = 0,
                lastFrame = s_lastFrame,
                loopTime = false,
                lockRootRotation = true,
                keepOriginalOrientation = true,
                lockRootHeightY = false,
                keepOriginalPositionY = true,
                lockRootPositionXZ = false,
                keepOriginalPositionXZ = true,
            };
            importer.clipAnimations = new[] { clip };
            importer.SaveAndReimport();
        }

        private static AnimationClip LoadClip()
        {
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(SourcePath))
            {
                if (asset is AnimationClip clip && clip.name == ClipName)
                {
                    return clip;
                }
            }
            return null;
        }

        private static int WriteClip(AnimationClip source)
        {
            var clip = new AnimationClip { frameRate = source.frameRate };
            EditorCurveBinding[] bindings = AnimationUtility.GetCurveBindings(source);
            foreach (EditorCurveBinding binding in bindings)
            {
                AnimationUtility.SetEditorCurve(clip, binding, AnimationUtility.GetEditorCurve(source, binding));
            }
            AnimationUtility.SetAnimationClipSettings(clip, AnimationUtility.GetAnimationClipSettings(source));
            clip.name = ClipName;
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
            if (existing != null)
            {
                EditorUtility.CopySerialized(clip, existing); // keeps the GUID the bundle and references use
                EditorUtility.SetDirty(existing);
            }
            else
            {
                AssetDatabase.CreateAsset(clip, ClipPath);
            }
            return bindings.Length;
        }

        private static float MeasureHumanScale(Avatar avatar)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(SourcePath);
            GameObject instance = Object.Instantiate(model);
            try
            {
                Animator animator = instance.GetComponent<Animator>();
                if (animator == null) animator = instance.AddComponent<Animator>(); // Unity's == null, not ??
                animator.avatar = avatar;
                return animator.humanScale;
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        /// <summary>Plays the clip through a PlayableGraph on the source avatar (in place, as in game) and reads the
        /// clip facts the mod needs.</summary>
        private static ClipFacts MeasureInPlace(AnimationClip source, Avatar avatar, float humanScale)
        {
            AnimationCurve py = Curve(source, "RootT.y");
            AnimationCurve pz = Curve(source, "RootT.z");
            float y0 = py != null ? py.Evaluate(0f) : 0f;
            float z0 = pz != null ? pz.Evaluate(0f) : 0f;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(SourcePath);
            GameObject instance = Object.Instantiate(model);
            var graph = UnityEngine.Playables.PlayableGraph.Create("GrabClimbClipExtractor.measure");
            try
            {
                Animator animator = instance.GetComponent<Animator>();
                if (animator == null) animator = instance.AddComponent<Animator>(); // Unity's == null, not ??
                animator.avatar = avatar;
                animator.applyRootMotion = false;
                // no camera in the editor: a culled Animator would leave the rest pose
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                Transform root = instance.transform;
                Transform leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                Transform rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
                Transform leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
                Transform rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
                float restAnkle = AnkleHeight(root, leftFoot, rightFoot);
                graph.SetTimeUpdateMode(UnityEngine.Playables.DirectorUpdateMode.Manual);
                var clip = UnityEngine.Animations.AnimationClipPlayable.Create(graph, source);
                clip.SetApplyFootIK(false);
                var output = UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "measure", animator);
                UnityEngine.Playables.PlayableOutputExtensions.SetSourcePlayable(output, clip);
                graph.Play();
                var facts = new ClipFacts
                {
                    GripStart = GripFirstFrame / source.frameRate,
                    GripEnd = GripLastFrame / source.frameRate
                };
                float ledgeSum = 0f, wallSum = 0f;
                int gripSamples = 0;
                for (int frame = 0; frame <= s_lastFrame; frame++)
                {
                    graph.Evaluate(frame == 0 ? 0f : 1f / source.frameRate);
                    float t = frame / source.frameRate;
                    float lift = AnkleHeight(root, leftFoot, rightFoot) - restAnkle;
                    if (frame == 0) facts.FootLiftStart = lift;
                    if (frame == s_lastFrame) facts.FootLiftEnd = lift;
                    if (frame < GripFirstFrame || frame > GripLastFrame) continue;
                    float pathUp = ((py != null ? py.Evaluate(t) : 0f) - y0) * humanScale;
                    float pathForward = ((pz != null ? pz.Evaluate(t) : 0f) - z0) * humanScale;
                    Vector3 l = root.InverseTransformPoint(leftHand.position);
                    Vector3 r = root.InverseTransformPoint(rightHand.position);
                    ledgeSum += ((l.y + r.y) * 0.5f) + pathUp - WristAboveTop;
                    wallSum += ((l.z + r.z) * 0.5f) + pathForward + WristOutFromFace;
                    gripSamples++;
                }
                facts.LedgeHeight = ledgeSum / gripSamples;
                facts.WallDistance = wallSum / gripSamples;
                return facts;
            }
            finally
            {
                graph.Destroy();
                Object.DestroyImmediate(instance);
            }
        }

        private static Vector3 WritePath(AnimationClip source, float humanScale, ClipFacts facts)
        {
            AnimationCurve x = Curve(source, "RootT.x");
            AnimationCurve y = Curve(source, "RootT.y");
            AnimationCurve z = Curve(source, "RootT.z");
            int frames = Mathf.RoundToInt(source.length * source.frameRate);
            Vector3 start = Sample(x, y, z, 0f) * humanScale;
            var json = new StringBuilder();
            json.Append($"{{\"clip\":\"{ClipName}\",\"fps\":{F(source.frameRate)},\"length\":{F(source.length)},\"hum" +
                $"anScale\":{F(humanScale)},");
            json.Append($"\"footLiftStart\":{F(facts.FootLiftStart)},\"footLiftEnd\":{F(facts.FootLiftEnd)},\"ledgeHe" +
                $"ight\":{F(facts.LedgeHeight)},");
            json.Append($"\"wallDistance\":{F(facts.WallDistance)},\"gripStart\":{F(facts.GripStart)},\"gripEnd\"" +
                $":{F(facts.GripEnd)},\"samples\":[");
            Vector3 offset = Vector3.zero;
            for (int i = 0; i <= frames; i++)
            {
                float t = i / source.frameRate;
                offset = Sample(x, y, z, t) * humanScale - start;
                json.Append(i == 0 ? string.Empty : ",");
                json.Append($"[{F(t)},{F(offset.x)},{F(offset.y)},{F(offset.z)}]");
            }
            json.Append("]}");
            File.WriteAllText(PathJsonPath, json.ToString());
            AssetDatabase.ImportAsset(PathJsonPath);
            return offset;
        }

        /// <summary>Facts of the clip played in place (m, s). See the file header.</summary>
        private struct ClipFacts
        {
            public float FootLiftStart, FootLiftEnd, LedgeHeight, WallDistance, GripStart, GripEnd;

            public override string ToString() =>
                $"footLift={FootLiftStart:F3}/{FootLiftEnd:F3}m, ledge={LedgeHeight:F3}m, wall={WallDistance:F3}m, " +
                    $"grip={GripStart:F3}..{GripEnd:F3}s";
        }

        /// <summary>The lower ankle's height above the root, in the root's space (m).</summary>
        private static float AnkleHeight(Transform root, Transform leftFoot, Transform rightFoot)
        {
            float left = root.InverseTransformPoint(leftFoot.position).y;
            float right = root.InverseTransformPoint(rightFoot.position).y;
            return Mathf.Min(left, right);
        }

        private static AnimationCurve Curve(AnimationClip clip, string property)
        {
            EditorCurveBinding binding = EditorCurveBinding.FloatCurve(string.Empty, typeof(Animator), property);
            AnimationCurve curve = AnimationUtility.GetEditorCurve(clip, binding);
            if (curve == null)
            {
                Debug.LogWarning($"{Log}: curve missing - property={property}, clip={clip.name}; travel on that axis " +
                    $"is 0");
            }
            return curve;
        }

        private static Vector3 Sample(AnimationCurve x, AnimationCurve y, AnimationCurve z, float t) =>
            new Vector3(x?.Evaluate(t) ?? 0f, y?.Evaluate(t) ?? 0f, z?.Evaluate(t) ?? 0f);

        private static string F(float value) => value.ToString("0.####", CultureInfo.InvariantCulture);

        private static void AssignBundle(string assetPath)
        {
            AssetImporter assetImporter = AssetImporter.GetAtPath(assetPath);
            if (assetImporter != null && assetImporter.assetBundleName != BundleName)
            {
                assetImporter.assetBundleName = BundleName;
                assetImporter.SaveAndReimport();
            }
        }
    }
}
