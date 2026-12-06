// Editor-only. Turns the Blender export of the climb clip into the shipped assets (T-004, D-007, D-011).
//
//  * Source: Assets/_Reference/GrabClimbSource.fbx (git-ignored: it carries the rip-derived player skeleton, D-011).
//    It is imported as Humanoid with root motion NOT baked into the pose, so the body pose plays in place and the
//    body's travel (up onto the ledge) becomes the RootT curves.
//  * Output (committed, in the "grabandclimbit" bundle):
//      Assets/GrabAndClimbIt/Animations/GrabClimb.anim       humanoid muscle curves only, no skeleton data
//      Assets/GrabAndClimbIt/Animations/GrabClimbPath.json   root travel per frame in metres (character space:
//                                                            x right, y up, z forward); the mod moves the player along it
//  * Menu "Valheim/GrabAndClimbIt/Extract GrabClimb clip". Batch: -executeMethod GrabAndClimbIt.EditorTools.GrabClimbClipExtractor.Extract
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
        private const int LastFrame = 52;
        private const string Log = "GrabClimbClipExtractor";

        [MenuItem("Valheim/GrabAndClimbIt/Extract GrabClimb clip")]
        public static void Extract()
        {
            var importer = AssetImporter.GetAtPath(SourcePath) as ModelImporter;
            if (importer == null)
            {
                Debug.LogError($"{Log}: source missing - path={SourcePath} (run GrabAndClimbIt-Blender/scripts/export_climb_clip.py first)");
                return;
            }
            ConfigureImporter(importer);
            AnimationClip source = LoadClip();
            Avatar avatar = AssetDatabase.LoadAssetAtPath<Avatar>(SourcePath);
            if (source == null || avatar == null || !avatar.isHuman || !avatar.isValid)
            {
                Debug.LogError($"{Log}: import failed - clip={(source != null ? source.name : "<none>")}, avatar={(avatar != null ? avatar.name : "<none>")}, human={(avatar != null && avatar.isHuman)}, valid={(avatar != null && avatar.isValid)}");
                return;
            }
            Directory.CreateDirectory(OutputFolder);
            int curves = WriteClip(source);
            float humanScale = MeasureHumanScale(avatar);
            Vector3 travel = WritePath(source, humanScale);
            AssignBundle(ClipPath);
            AssignBundle(PathJsonPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"{Log}: extracted - clip={ClipPath}, curves={curves}, length={source.length:F3}s, fps={source.frameRate}, human={source.humanMotion}, humanScale={humanScale:F3}, travel=({travel.x:F2}, {travel.y:F2}, {travel.z:F2})m");
        }

        private static void ConfigureImporter(ModelImporter importer)
        {
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            var clip = new ModelImporterClipAnimation
            {
                name = ClipName,
                takeName = importer.defaultClipAnimations.Length > 0 ? importer.defaultClipAnimations[0].takeName : ClipName,
                firstFrame = 0,
                lastFrame = LastFrame,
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
                Animator animator = instance.GetComponent<Animator>() ?? instance.AddComponent<Animator>();
                animator.avatar = avatar;
                return animator.humanScale;
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        private static Vector3 WritePath(AnimationClip source, float humanScale)
        {
            AnimationCurve x = Curve(source, "RootT.x");
            AnimationCurve y = Curve(source, "RootT.y");
            AnimationCurve z = Curve(source, "RootT.z");
            int frames = Mathf.RoundToInt(source.length * source.frameRate);
            Vector3 start = Sample(x, y, z, 0f) * humanScale;
            var json = new StringBuilder();
            json.Append($"{{\"clip\":\"{ClipName}\",\"fps\":{F(source.frameRate)},\"length\":{F(source.length)},\"humanScale\":{F(humanScale)},\"samples\":[");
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

        private static AnimationCurve Curve(AnimationClip clip, string property)
        {
            AnimationCurve curve = AnimationUtility.GetEditorCurve(clip, EditorCurveBinding.FloatCurve(string.Empty, typeof(Animator), property));
            if (curve == null)
            {
                Debug.LogWarning($"{Log}: curve missing - property={property}, clip={clip.name}; travel on that axis is 0");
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
