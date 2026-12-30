using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using EchoesNorth.Gameplay;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace EchoesNorth.EditorTools
{
    /// <summary>Turns the imported models into ready characters: materials, animation, and a saree or sarong where needed.</summary>
    public static class PeopleBuilder
    {
        private const string Art = "Assets/Art/", Made = "Assets/Art/Generated/";

        public static void Build()
        {
            Directory.CreateDirectory(Made);
            var men = Controller("Men", "m_idle_neutral_02", "m_gestic_talk_neutral_01");
            Controller("Sad", "m_gestic_listen_sad_01", "m_gestic_talk_sad_01", "m_sit_chair_gestic_thoughtful");
            Controller("Angry", "m_idle_angry_01", "m_gestic_talk_nervous_01");
            var women = Controller("Women", "f_idle_neutral_01", "f_gestic_talk_neutral_01");
            var unwell = Controller("Unwell", "m_idle_cough_01", "m_gestic_talk_neutral_01");
            Character("nimal", men);
            Character("asela", men);
            Character("ruwan", men);
            Character("man1", men);
            Character("man2", men);
            Character("man3", men);
            Character("kugan", men);
            Character("sickman", unwell, "sarong_blue", false);
            Character("yogarani", women, "saree_rose", true);
            Character("woman2", women, "saree_gold", true);
        }

        public static GameObject Prefab(string name) =>
            AssetDatabase.LoadAssetAtPath<GameObject>(Made + name + ".prefab") ?? throw new FileNotFoundException(name);

        public static RuntimeAnimatorController Mood(string name) =>
            AssetDatabase.LoadAssetAtPath<AnimatorController>(Made + name + ".controller") ?? throw new FileNotFoundException(name);

        /// <summary>Loads a made asset, or creates it. Reusing the file keeps references in the scene valid.</summary>
        public static T Keep<T>(string file, Func<T> create) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(Made + file);
            if (asset != null) return asset;
            Directory.CreateDirectory(Made);
            asset = create();
            AssetDatabase.CreateAsset(asset, Made + file);
            return asset;
        }

        public static Mesh KeepMesh(Mesh fresh, string file)
        {
            fresh.name = Path.GetFileNameWithoutExtension(file);
            var kept = Keep(file, () => new Mesh());
            EditorUtility.CopySerialized(fresh, kept);
            EditorUtility.SetDirty(kept);
            return kept;
        }

        private static AnimatorController Controller(string name, string idle, string talk, string sit = "m_sit_chair_idle_neutral_01")
        {
            var path = Made + name + ".controller";
            AssetDatabase.DeleteAsset(path);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Offset", AnimatorControllerParameterType.Float);
            controller.AddParameter("Talking", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Seated", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Writing", AnimatorControllerParameterType.Bool);
            var machine = controller.layers[0].stateMachine;

            var move = controller.CreateBlendTreeInController("Move", out var tree);
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(Clip(idle), 0);
            foreach (var clipName in new[] { "m_walk_neutral_01", "m_run_slow_01" })
            {
                // The step length is fixed, so the clip is played faster to match a faster pace.
                var clip = Clip(clipName);
                var pace = clip.averageSpeed.z * (clipName.Contains("walk") ? 1.4f : 1f);
                tree.AddChild(clip, pace);
                var children = tree.children;
                children[children.Length - 1].timeScale = pace / clip.averageSpeed.z;
                tree.children = children;
                Debug.Log($"{clipName}: {clip.averageSpeed.z:F2} m/s");
            }
            move.cycleOffsetParameterActive = true;
            move.cycleOffsetParameter = "Offset";
            var talking = machine.AddState("Talk");
            talking.motion = Clip(talk);
            var seated = machine.AddState("Seated");
            seated.motion = Clip(sit);
            var writing = machine.AddState("Writing");
            writing.motion = Clip("m_documents_note");
            Link(move, talking, "Talking");
            Link(move, seated, "Seated");
            Link(move, writing, "Writing");
            machine.defaultState = move;
            return controller;
        }

        private static void Link(AnimatorState from, AnimatorState to, string when)
        {
            foreach (var (a, b, mode) in new[] { (from, to, AnimatorConditionMode.If), (to, from, AnimatorConditionMode.IfNot) })
            {
                var t = a.AddTransition(b);
                t.hasExitTime = false;
                t.hasFixedDuration = true;
                t.duration = 0.35f;
                t.AddCondition(mode, 0, when);
            }
        }

        private static AnimationClip Clip(string name) =>
            AssetDatabase.LoadAllAssetsAtPath(Art + "Animations/" + name + ".fbx").OfType<AnimationClip>().First(c => c.name == name);

        private static Texture2D? Texture(string path) => AssetDatabase.LoadAssetAtPath<Texture2D>(Art + path);

        public static Material Surface(string name, Texture2D? colour, Texture2D? normal, Color tint, float smooth, float bump = 1)
        {
            var m = Keep(name + ".mat", () => new Material(Shader.Find("Universal Render Pipeline/Lit")));
            m.SetTexture("_BaseMap", colour);
            m.SetColor("_BaseColor", tint);
            m.SetTexture("_BumpMap", normal);
            m.SetFloat("_BumpScale", bump);
            if (normal != null) m.EnableKeyword("_NORMALMAP"); else m.DisableKeyword("_NORMALMAP");
            m.SetFloat("_Smoothness", smooth);
            EditorUtility.SetDirty(m);
            return m;
        }

        public static void ShowBothSides(Material m)
        {
            m.SetFloat("_Cull", 0);
            m.doubleSidedGI = true;
        }

        /// <summary>The model wears a modern water pack with a drinking tube, which did not exist in 1984.</summary>
        private static void RemovePack(SkinnedMeshRenderer skin)
        {
            var mesh = Object.Instantiate(skin.sharedMesh);
            var toWorld = skin.transform.localToWorldMatrix;
            var points = mesh.vertices;
            var normals = mesh.normals;
            var uvs = mesh.uv;
            var moved = new bool[points.Length];
            for (var i = 0; i < points.Length; i++)
            {
                var p = toWorld.MultiplyPoint3x4(points[i]);
                if (p.y < 0.92f || p.y > 1.50f || Mathf.Abs(p.x) > 0.21f || p.z > -0.12f) continue;
                p.z = -0.12f - (-0.12f - p.z) * 0.22f;
                moved[i] = true;
                points[i] = toWorld.inverse.MultiplyPoint3x4(p);
                var back = new Vector3(p.x * 2.2f, 0, -1).normalized;
                normals[i] = Vector3.Slerp(normals[i], toWorld.inverse.MultiplyVector(back).normalized, 0.8f);
            }
            mesh.vertices = points;
            mesh.normals = normals;
            // The picture on the pack shows its seams and straps, so that part gets plain cloth.
            var plain = new List<int>();
            var parts = mesh.subMeshCount;
            for (var part = 0; part < parts; part++)
            {
                var all = mesh.GetTriangles(part);
                // The tube has a narrow strip of the texture to itself.
                bool Tube(int i) => uvs[i].x > 0.695f && uvs[i].x < 0.725f && uvs[i].y > 0.65f && uvs[i].y < 0.965f
                                    && toWorld.MultiplyPoint3x4(points[i]).x > 0 && toWorld.MultiplyPoint3x4(points[i]).y > 1.31f;
                var kept = new List<int>();
                for (var t = 0; t < all.Length; t += 3)
                {
                    var corners = new[] { all[t], all[t + 1], all[t + 2] };
                    if (corners.All(Tube)) continue;
                    (corners.All(i => moved[i]) ? plain : kept).AddRange(corners);
                }
                mesh.SetTriangles(kept, part);
            }
            mesh.subMeshCount = parts + 1;
            mesh.SetTriangles(plain, parts);
            skin.sharedMaterials = skin.sharedMaterials.Append(Surface("nimal plain cloth", null, null, new Color32(74, 80, 50, 255), 0.15f)).ToArray();
            skin.sharedMesh = KeepMesh(mesh, "nimal body.asset");
        }

        private static void Character(string name, AnimatorController controller, string? cloth = null, bool saree = false)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "People/" + name + ".fbx");
            var person = (GameObject)PrefabUtility.InstantiatePrefab(model);
            PrefabUtility.UnpackPrefabInstance(person, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            person.name = name;
            var skin = person.GetComponentInChildren<SkinnedMeshRenderer>();
            skin.sharedMaterials = skin.sharedMaterials.Select(m =>
            {
                var part = m.name.EndsWith("opacity") ? "hair" : m.name.EndsWith("head") ? "head" : "body";
                if (part != "hair")
                    return Surface(name + " " + part, Texture($"People/{name}_{part}.jpg"), Texture($"People/{name}_{part}_normal.png"), Color.white, part == "head" ? 0.32f : 0.15f);
                var hair = Surface(name + " hair", Texture($"People/{name}_hair.png"), null, Color.white, 0.12f);
                hair.SetFloat("_AlphaClip", 1);
                hair.SetFloat("_Cutoff", 0.35f);
                hair.EnableKeyword("_ALPHATEST_ON");
                hair.renderQueue = 2450;
                ShowBothSides(hair);
                return hair;
            }).ToArray();
            skin.updateWhenOffscreen = true;

            if (name == "nimal") RemovePack(skin);
            if (cloth != null)
            {
                var material = Surface(cloth, Texture($"Surfaces/{cloth}.jpg"), null, Color.white, 0.12f);
                ShowBothSides(material);
                Dress.Wear(person, skin, material, saree);
            }

            var animator = person.GetComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            // Steps are heard from the movement of the feet, also when the person is behind the camera.
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            person.AddComponent<Person>();
            PrefabUtility.SaveAsPrefabAsset(person, Made + name + ".prefab");
            Object.DestroyImmediate(person);
        }
    }
}
