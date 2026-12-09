using System;
using UnityEditor;
using UnityEngine;

namespace WindyIslands.Preview
{
    public static partial class BuildPreview
    {
        static class NativeAnimals
        {
            public static void Build(Transform raccoon, Transform capybara)
            {
                AddGentleman(raccoon);
                AddSketchfabCapybara(capybara);
            }

            // Extract fine relief from the original markings, suppressing large colour boundaries.
            static void AddFurRelief(Material material, Texture2D albedo, string species)
            {
                var source = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                source.LoadImage(System.IO.File.ReadAllBytes(AssetDatabase.GetAssetPath(albedo)));
                int w = source.width, h = source.height;
                Color32[] pixels = source.GetPixels32();
                var height = new byte[pixels.Length];
                for (int i = 0; i < pixels.Length; i++)
                    height[i] = (byte)((54 * pixels[i].r + 183 * pixels[i].g + 19 * pixels[i].b) >> 8);
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    float dx = height[y * w + Mathf.Max(0, x - 1)] - height[y * w + Mathf.Min(w - 1, x + 1)];
                    float dy = height[Mathf.Max(0, y - 1) * w + x] - height[Mathf.Min(h - 1, y + 1) * w + x];
                    Vector3 n = new Vector3(Mathf.Clamp(dx / 48f, -.7f, .7f), Mathf.Clamp(dy / 48f, -.7f, .7f), 1f).normalized;
                    pixels[i] = new Color(.5f + .5f * n.x, .5f + .5f * n.y, .5f + .5f * n.z);
                }
                source.SetPixels32(pixels);
                source.Apply();
                string path = generated + "/Fur relief " + species + ".png";
                System.IO.File.WriteAllBytes(path, source.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(source);
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.NormalMap;
                importer.maxTextureSize = 1024;
                importer.mipmapEnabled = true;
                importer.SaveAndReimport();
                material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(path));
                material.SetFloat("_BumpScale", .78f);
                material.EnableKeyword("_NORMALMAP");
            }

            static void AddGentleman(Transform actor)
            {
                const string path = "Assets/AdventureAnimals/raccoon-natural.glb";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!prefab)
                    throw new InvalidOperationException($"Could not import {path}.");

                var model = UnityEngine.Object.Instantiate(prefab, actor, false);
                model.name = "Raccoon";
                var skin = model.GetComponentInChildren<SkinnedMeshRenderer>();
                if (!skin)
                    throw new InvalidOperationException("The raccoon prefab has no skinned mesh.");
                foreach (Animator animator in model.GetComponentsInChildren<Animator>(true))
                    animator.enabled = false;
                foreach (Animation animation in model.GetComponentsInChildren<Animation>(true))
                    animation.enabled = false;

                var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/AdventureAnimals/raccoon-natural-coat.jpg");
                if (!albedo)
                    throw new InvalidOperationException("The raccoon material has no base-color texture.");
                var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.SetTexture("_BaseMap", albedo);
                material.SetFloat("_Smoothness", .26f);
                AddFurRelief(material, albedo, "raccoon");
                skin.sharedMaterial = SaveAsset(material, "Animal-raccoon-fur.mat");
                var bareBody = UnityEngine.Object.Instantiate(skin.sharedMesh);
                bareBody.RecalculateTangents();
                skin.sharedMesh = SaveAsset(bareBody, "Animal-raccoon-fur.asset");

                Transform Bone(string name) => Array.Find(skin.bones, joint => joint && joint.name == name)
                    ?? throw new InvalidOperationException($"The raccoon rig is missing bone {name}.");
                var foot = Bone("LeftFoot");
                Vector3 toeDirection = Bone("LeftToeBase").position - foot.position;
                if (Vector3.Dot(toeDirection, actor.forward) < 0)
                    model.transform.localRotation = Quaternion.Euler(0, 180, 0);

                float scale = 1.54f / skin.bounds.size.y;
                model.transform.localScale *= scale;

                Transform armA = Bone("LeftArm"), armB = Bone("RightArm");
                Transform forearmA = Bone("LeftForeArm"), forearmB = Bone("RightForeArm");
                RelaxArm(armA, forearmA);
                RelaxArm(armB, forearmB);
                Transform legA = Bone("LeftUpLeg"), legB = Bone("RightUpLeg");
                bool armAIsLeft = actor.InverseTransformPoint(armA.position).x < 0;
                bool legAIsLeft = actor.InverseTransformPoint(legA.position).x < 0;
                var motion = actor.gameObject.AddComponent<UprightAnimal>();
                motion.Configure(Bone("Spine"), Bone("Head"), armAIsLeft ? armA : armB, armAIsLeft ? armB : armA,
                    legAIsLeft ? legA : legB, legAIsLeft ? legB : legA, null, relaxedArmRoll: 0);
                AlignFeet(actor, model.transform, skin, motion, Bone("LeftFoot"), Bone("RightFoot"),
                    actor.InverseTransformPoint(Bone("LeftToeBase").position),
                    actor.InverseTransformPoint(Bone("RightToeBase").position));

                void RelaxArm(Transform arm, Transform elbow)
                {
                    float side = Mathf.Sign(actor.InverseTransformPoint(elbow.position).x);
                    Vector3 restingDirection = actor.TransformDirection(new Vector3(side * .065f, -1, .025f));
                    arm.rotation = Quaternion.FromToRotation(elbow.position - arm.position, restingDirection) * arm.rotation;
                }
            }

            static void AddSketchfabCapybara(Transform actor)
            {
                const string folder = "Assets/AdventureAnimals";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{folder}/capybara-upright.obj");
                var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/capybara-upright-color.png");
                var filter = prefab ? prefab.GetComponentInChildren<MeshFilter>() : null;
                if (!filter || !albedo)
                    throw new InvalidOperationException("Could not import the capybara model and texture.");

                var model = new GameObject("Mr Supreme capybara").transform;
                model.SetParent(actor, false);
                Transform torso = Joint(model, "Torso", new Vector3(0, .54f, 0));
                Transform head = Joint(torso, "Head", new Vector3(0, .96f, .03f));
                Transform armL = Joint(torso, "Left shoulder", new Vector3(-.25f, .85f, 0));
                Transform armR = Joint(torso, "Right shoulder", new Vector3(.25f, .85f, 0));
                Transform legL = Joint(model, "Left hip", new Vector3(-.20f, .40f, 0));
                Transform legR = Joint(model, "Right hip", new Vector3(.20f, .40f, 0));
                var bones = new[] { torso, head, armL, armR, legL, legR };

                var mesh = UnityEngine.Object.Instantiate(filter.sharedMesh);
                var points = mesh.vertices;
                var weights = new BoneWeight[points.Length];
                for (int index = 0; index < points.Length; index++)
                {
                    Vector3 point = points[index];
                    float headWeight = Blend(.86f, 1.04f, point.y);
                    float armWeight = Blend(.245f, .365f, Mathf.Abs(point.x)) *
                        Blend(.26f, .45f, point.y) * (1 - Blend(.78f, .99f, point.y));
                    float legWeight = 1 - Blend(.22f, .49f, point.y);
                    float torsoWeight = Mathf.Max(0, 1 - headWeight - armWeight - legWeight);
                    var first = (bone: 0, weight: torsoWeight);
                    var second = (bone: 1, weight: headWeight);
                    var third = (bone: point.x < 0 ? 2 : 3, weight: armWeight);
                    var fourth = (bone: point.x < 0 ? 4 : 5, weight: legWeight);
                    Order(ref first, ref second);
                    Order(ref third, ref fourth);
                    Order(ref first, ref third);
                    Order(ref second, ref fourth);
                    Order(ref second, ref third);
                    float sum = torsoWeight + headWeight + armWeight + legWeight;
                    weights[index] = new BoneWeight {
                        boneIndex0 = first.bone, weight0 = first.weight / sum,
                        boneIndex1 = second.bone, weight1 = second.weight / sum,
                        boneIndex2 = third.bone, weight2 = third.weight / sum,
                        boneIndex3 = fourth.bone, weight3 = fourth.weight / sum
                    };
                }
                mesh.bindposes = Array.ConvertAll(bones, bone => bone.worldToLocalMatrix * model.localToWorldMatrix);
                mesh.boneWeights = weights;
                mesh.RecalculateTangents();
                var skin = model.gameObject.AddComponent<SkinnedMeshRenderer>();
                skin.bones = bones;
                skin.rootBone = model;
                skin.sharedMesh = SaveAsset(mesh, "Animal-Sketchfab-capybara.asset");
                EditorUtility.SetDirty(skin.sharedMesh);
                skin.localBounds = new Bounds(new Vector3(0, .69f, 0), new Vector3(1.4f, 1.6f, 1.35f));

                var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.SetTexture("_BaseMap", albedo);
                material.SetFloat("_Smoothness", .23f);
                AddFurRelief(material, albedo, "capybara");
                skin.sharedMaterial = SaveAsset(material, "Animal-Sketchfab-capybara.mat");
                var motion = actor.gameObject.AddComponent<UprightAnimal>();
                motion.Configure(torso, head, armL, armR, legL, legR, null, relaxedArmRoll: -7);
                AlignFeet(actor, model, skin, motion, legL, legR,
                    new Vector3(-.24f, 0, .09f), new Vector3(.24f, 0, .09f));

                Transform Joint(Transform parent, string name, Vector3 position)
                {
                    var joint = new GameObject(name).transform;
                    joint.SetParent(parent, false);
                    joint.position = model.TransformPoint(position);
                    return joint;
                }
            }

            static void AlignFeet(Transform actor, Transform model, SkinnedMeshRenderer skin,
                UprightAnimal motion, Transform leftBone, Transform rightBone, Vector3 leftTarget, Vector3 rightTarget)
            {
                var baked = new Mesh();
                skin.BakeMesh(baked);
                var points = Array.ConvertAll(baked.vertices,
                    point => actor.InverseTransformPoint(skin.transform.TransformPoint(point)));
                UnityEngine.Object.DestroyImmediate(baked);
                float minimum = float.PositiveInfinity;
                foreach (Vector3 point in points) minimum = Mathf.Min(minimum, point.y);
                float midline = (leftTarget.x + rightTarget.x) * .5f;
                Transform left = Sole(leftBone, leftTarget);
                Transform right = Sole(rightBone, rightTarget);
                float floor = Mathf.Min(left.position.y, right.position.y);
                model.position += actor.up * (actor.position.y - floor);
                motion.ConfigureGrounding(model, left, right);

                Transform Sole(Transform bone, Vector3 target)
                {
                    bool leftSide = target.x < midline;
                    float best = float.PositiveInfinity;
                    Vector3 contact = target;
                    foreach (Vector3 point in points)
                    {
                        if ((point.x < midline) != leftSide || point.y > minimum + .15f)
                            continue;
                        float distance = new Vector2(point.x - target.x, point.z - target.z).magnitude;
                        float score = point.y + .55f * distance;
                        if (score >= best) continue;
                        contact = point;
                        best = score;
                    }
                    if (!float.IsFinite(best))
                        throw new InvalidOperationException($"Could not find sole geometry on {actor.name}.");
                    var marker = new GameObject("Sole").transform;
                    marker.SetParent(bone, false);
                    marker.position = actor.TransformPoint(contact);
                    return marker;
                }
            }

            static float Blend(float min, float max, float value) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(min, max, value));

            static void Order(ref (int bone, float weight) a, ref (int bone, float weight) b)
            {
                if (b.weight > a.weight) (a, b) = (b, a);
            }
        }
    }
}
