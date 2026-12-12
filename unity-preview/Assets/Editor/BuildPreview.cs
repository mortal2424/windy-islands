using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace WindyIslands.Preview
{
    public static partial class BuildPreview
    {
        const string PreviewFolder = "Assets/PreviewData";
        const string PreviewGenerated = "Assets/GeneratedPreview";
        const string ScenePath = PreviewGenerated + "/Village.unity";
        static string dataFolder = PreviewFolder;
        static string generated = PreviewGenerated;

        [Serializable] sealed class PreviewData
        {
            public int format;
            public string sky;
            public float[] raccoon, capybara, spawn;
            public ColliderData[] colliders;
            public TargetData[] targets;
            public SignData[] signs;
            public MeshData[] meshes;
            public MaterialData[] materials;
            public ObjectData[] objects;
        }

        [Serializable] sealed class ColliderData { public int kind, mesh; public float[] size, position, rotation; }
        [Serializable] sealed class TargetData { public string label; public int group; public float[] position; }
        [Serializable] sealed class SignData { public string label; public float[] position, rotation, color; public float size; }
        [Serializable] sealed class MeshData { public Surface[] surfaces; }
        [Serializable] sealed class Surface { public int offset, vertices, indices; }
        [Serializable] sealed class MaterialData
        {
            public int kind, face = -1;
            public float[] tint, cheek, mask;
            public string main, detail;
            public float frequency, roughness, metal, emission;
            public bool strands, tail, belly, ear;
        }
        [Serializable] sealed class ObjectData
        {
            public string label;
            public int group, mesh;
            public int[] materials;
            public float[] position, rotation, scale;
        }

        [MenuItem("Приключения/Создать сцену сравнения")]
        public static void Create() => CreateScene(false);

        static void CreateScene(bool adventure)
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            dataFolder = adventure ? WorldFolder : PreviewFolder;
            generated = adventure ? AdventureGenerated : PreviewGenerated;
            string scenePath = adventure ? AdventureScene : ScenePath;
            var document = JsonUtility.FromJson<PreviewData>(File.ReadAllText(dataFolder + "/scene.json"));
            if (document == null || document.format != (adventure ? 2 : 1))
                throw new InvalidDataException("Unsupported village data format.");
            Directory.CreateDirectory(generated);
            AssetDatabase.Refresh();
            ConfigurePipeline();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var groups = new List<Transform> {
                new GameObject("Village scenery").transform,
                new GameObject("Raccoon").transform,
                new GameObject("Capybara").transform
            };
            if (adventure)
            {
                groups[1].position = Vector(document.raccoon);
                groups[2].position = Vector(document.capybara);
                foreach (var target in document.targets)
                {
                    var root = new GameObject(target.label).transform;
                    root.position = Vector(target.position);
                    groups.Add(root);
                }
            }

            var meshAssets = new Mesh[document.meshes.Length];
            using (var reader = new BinaryReader(File.OpenRead(dataFolder + "/scene-meshes.bytes")))
            {
                for (var i = 0; i < meshAssets.Length; i++)
                    meshAssets[i] = DecodeMesh(reader, document.meshes[i]);
            }

            var materials = new Material[document.materials.Length];
            var shader = Shader.Find("Windy Islands/Preview Surface");
            if (shader == null)
                throw new InvalidOperationException("The URP village shader did not import.");
            for (var i = 0; i < materials.Length; i++)
                materials[i] = SaveAsset(BuildMaterial(shader, document.materials[i]), $"surface-{i:0000}.mat");

            var dynamicMeshes = new HashSet<int>();
            foreach (var item in document.objects)
                if (item.group != 0) dynamicMeshes.Add(item.mesh);
            if (adventure)
                foreach (var collision in document.colliders)
                    if (collision.kind == 3) dynamicMeshes.Add(collision.mesh);
            foreach (var index in dynamicMeshes)
                meshAssets[index] = SaveAsset(meshAssets[index], $"dynamic-mesh-{index:0000}.asset");

            if (adventure)
            {
                ClearBridgeDecks(document, meshAssets);
                ClearSquareSignSightline(document);
            }
            AddScenery(document.objects, meshAssets, materials, groups[0], adventure ? document.materials : null);
            foreach (var item in document.objects)
            {
                if (item.group == 0) continue;
                var visual = new GameObject(item.label);
                var group = groups[item.group];

                visual.transform.SetParent(group, false);
                visual.transform.localPosition = Vector(item.position) - group.position;
                visual.transform.localRotation = Rotation(item.rotation);
                visual.transform.localScale = Vector(item.scale);
                visual.AddComponent<MeshFilter>().sharedMesh = meshAssets[item.mesh];
                var renderer = visual.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = Array.ConvertAll(item.materials, index => materials[index]);
                if (Array.Exists(item.materials, index => document.materials[index].strands))
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            for (var i = 0; i < meshAssets.Length; i++)
                if (!dynamicMeshes.Contains(i)) UnityEngine.Object.DestroyImmediate(meshAssets[i]);

            MakeLighting(document, adventure);
            var camera = new GameObject(adventure ? "Adventure camera" : "Comparison camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.fieldOfView = adventure ? 61f : 46f;
            camera.nearClipPlane = 0.08f;
            camera.farClipPlane = adventure ? 160f : 120f;
            if (adventure)
            {
                NativeAnimals.Build(groups[1], groups[2]);
                ConfigureAdventure(document, groups, meshAssets, camera);
            }
            else
            {
                var director = camera.gameObject.AddComponent<PreviewCamera>();
                director.Configure(Vector(document.raccoon), Vector(document.capybara));
                director.Place(0, 0, 1);
            }
            EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log($"Created {scenePath} with {meshAssets.Length} meshes and {document.objects.Length} renderers.");
        }

        [MenuItem("Приключения/Собрать пробный APK")]
        public static void BuildAndroid() => BuildApk(ScenePath, false);

        static void BuildApk(string scenePath, bool adventure)
        {
            if (!File.Exists(scenePath))
                throw new InvalidOperationException("Create the comparison scene first.");
            Directory.CreateDirectory("Builds");
            PlayerSettings.productName = adventure ? "Ветрята" : "Деревня ветров · сцена сравнения";
            PlayerSettings.bundleVersion = adventure ? VillageAdventure.ReleaseVersion : "1.0";
            PlayerSettings.Android.bundleVersionCode = adventure ? VillageAdventure.BuildVersionCode : 1;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.windyislands.unitypreview");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.Android.forceInternetPermission = adventure;
            if (adventure) ConfigureAndroidSigning();
            if (adventure) SetAdventureAndroidIcon();
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            EditorUserBuildSettings.buildAppBundle = false;
            var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { scenePath },
                target = BuildTarget.Android,
                locationPathName = adventure ? "Builds/vetryata.apk" : "Builds/windy-islands-unity-preview.apk",
                options = adventure ? BuildOptions.None : BuildOptions.Development
            });
            if (result.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"Android build ended with {result.summary.result}.");
        }

        static void ConfigureAndroidSigning()
        {
            string path = System.Environment.GetEnvironmentVariable("VETRYATA_ANDROID_KEYSTORE");
            if (string.IsNullOrEmpty(path)) return;

            string alias = RequiredSigningVariable("VETRYATA_ANDROID_KEY_ALIAS");
            string storePassword = RequiredSigningVariable("VETRYATA_ANDROID_KEYSTORE_PASSWORD");
            string keyPassword = RequiredSigningVariable("VETRYATA_ANDROID_KEY_PASSWORD");
            if (!File.Exists(path)) throw new FileNotFoundException("Android signing keystore is missing.", path);
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = Path.GetFullPath(path);
            PlayerSettings.Android.keyaliasName = alias;
            PlayerSettings.Android.keystorePass = storePassword;
            PlayerSettings.Android.keyaliasPass = keyPassword;
        }

        static string RequiredSigningVariable(string name)
        {
            string value = System.Environment.GetEnvironmentVariable(name);
            if (string.IsNullOrEmpty(value)) throw new InvalidOperationException($"Missing signing variable {name}.");
            return value;
        }

        static void AddScenery(ObjectData[] objects, Mesh[] meshes, Material[] materials, Transform parent, MaterialData[] solidSources)
        {
            var batches = new Dictionary<(Vector2Int cell, int material, bool shadows), List<CombineInstance>>();
            foreach (var item in objects)
            {
                if (item.group != 0) continue;
                var position = Vector(item.position);
                var cell = new Vector2Int(Mathf.FloorToInt(position.x / 10), Mathf.FloorToInt(position.z / 10));
                var instance = Matrix4x4.TRS(position, Rotation(item.rotation), Vector(item.scale));
                for (var i = 0; i < item.materials.Length; i++)
                {
                    var key = (cell, item.materials[i], item.label != "MeadowGrass");
                    if (!batches.TryGetValue(key, out var parts))
                        batches[key] = parts = new List<CombineInstance>();
                    parts.Add(new CombineInstance { mesh = meshes[item.mesh], subMeshIndex = i, transform = instance });
                }
            }

            foreach (var batch in batches)
            {
                var key = batch.Key;
                var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(batch.Value.ToArray(), true, true);
                var name = $"Terrain {key.cell.x} {key.cell.y} {key.material} {(key.shadows ? 1 : 0)}";
                var scenery = new GameObject(name);
                scenery.transform.SetParent(parent, false);
                mesh = SaveAsset(mesh, name + ".asset");
                scenery.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = scenery.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = materials[key.material];
                if (solidSources != null && solidSources[key.material].main is
                    "oak.png" or "tiles.png" or "clay.png" or "plaster.png" or "limestone.png")
                    scenery.AddComponent<MeshCollider>().sharedMesh = mesh;
                renderer.shadowCastingMode = key.shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }
        }

        static void ConfigurePipeline()
        {
            var renderer = SaveAsset(ScriptableObject.CreateInstance<UniversalRendererData>(), "Forward Renderer.asset");
            var pipeline = UniversalRenderPipelineAsset.Create(renderer);
            var serialized = new SerializedObject(pipeline);
            serialized.FindProperty("m_SoftShadowsSupported").boolValue = true;
            SetInt(serialized, "m_MainLightShadowmapResolution", 2048);
            SetInt(serialized, "m_AdditionalLightsRenderingMode", 1);
            SetInt(serialized, "m_AdditionalLightsPerObjectLimit", 4);
            SetInt(serialized, "m_MSAA", 2);
            var distance = serialized.FindProperty("m_ShadowDistance");
            if (distance != null) distance.floatValue = 24;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var pipelineAsset = SaveAsset(pipeline, "Mobile Preview URP.asset");
            GraphicsSettings.defaultRenderPipeline = pipelineAsset;
            QualitySettings.renderPipeline = pipelineAsset;
            PlayerSettings.colorSpace = ColorSpace.Linear;
        }

        static void SetInt(SerializedObject value, string key, int number)
        {
            var property = value.FindProperty(key);
            if (property != null) property.intValue = number;
        }

        static Mesh DecodeMesh(BinaryReader reader, MeshData data)
        {
            var count = 0;
            foreach (var surface in data.surfaces)
                count += surface.vertices;
            var vertices = new Vector3[count];
            var normals = new Vector3[count];
            var uv = new Vector2[count];
            var colors = new Color[count];
            var triangles = new int[data.surfaces.Length][];
            var firstVertex = 0;
            for (var i = 0; i < data.surfaces.Length; i++)
            {
                var surface = data.surfaces[i];
                reader.BaseStream.Position = surface.offset;
                for (var k = 0; k < surface.vertices; k++)
                {
                    var at = firstVertex + k;
                    vertices[at] = new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                    normals[at] = new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                    uv[at] = new Vector2(reader.ReadSingle(),reader.ReadSingle());
                    colors[at] = new Color(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                }
                triangles[i] = new int[surface.indices];
                for (var k = 0; k < surface.indices; k++)
                    triangles[i][k] = firstVertex + reader.ReadInt32();
                firstVertex += surface.vertices;
            }
            var mesh = new Mesh { indexFormat = count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uv;
            mesh.colors = colors;
            mesh.subMeshCount = triangles.Length;
            for (var i = 0; i < triangles.Length; i++)
                mesh.SetTriangles(triangles[i], i, false);
            mesh.RecalculateBounds();
            return mesh;
        }

        static Material BuildMaterial(Shader shader, MaterialData info)
        {
            var material = new Material(shader);
            material.SetColor("_BaseColor", Tone(info.tint));
            material.SetColor("_Cheek", Tone(info.cheek));
            material.SetColor("_Mask", Tone(info.mask));
            AssignTexture(material, "_BaseMap", info.main);
            AssignTexture(material, "_Detail", info.detail);
            material.SetFloat("_Kind", info.kind);
            material.SetFloat("_Face", info.face);
            material.SetFloat("_Frequency", info.frequency);
            material.SetFloat("_Roughness", info.roughness);
            material.SetFloat("_Metal", info.metal);
            material.SetFloat("_Glow", info.emission);
            material.SetVector("_Features", new Vector4(info.strands ? 1 : 0, info.tail ? 1 : 0, info.belly ? 1 : 0, info.ear ? 1 : 0));
            if (info.kind == 5)
            {
                material.renderQueue = (int)RenderQueue.AlphaTest;
                material.EnableKeyword("_ALPHATEST_ON");
                material.SetFloat("_Cutoff", 0.48f);
                material.SetFloat("_AlphaClip", 1);
            }
            return material;
        }

        static void MakeLighting(PreviewData document, bool adventure)
        {
            var skyShader = Shader.Find("Skybox/Panoramic");
            if (skyShader != null)
            {
                var sky = new Material(skyShader);
                AssignTexture(sky, "_MainTex", document.sky);
                sky.SetFloat("_Exposure", 0.95f);
                RenderSettings.skybox = SaveAsset(sky, "Village sky.mat");
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.53f,0.62f,0.73f);
            RenderSettings.ambientEquatorColor = new Color(0.39f,0.42f,0.43f);
            RenderSettings.ambientGroundColor = new Color(0.29f,0.27f,0.19f);
            RenderSettings.ambientIntensity = 0.62f;

            var sun = new GameObject("Late afternoon sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(48,-32,0);
            sun.color = new Color(1f,0.91f,0.77f);
            sun.intensity = 1.09f;
            sun.shadows = LightShadows.Soft;
            RenderSettings.sun = sun;

            if (adventure)
            {
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogStartDistance = 35f;
                RenderSettings.fogEndDistance = 120f;
                RenderSettings.fogColor = new Color(0.60f, 0.72f, 0.83f);
                return;
            }

            var rim = new GameObject("Portrait soft fill").AddComponent<Light>();
            rim.type = LightType.Point;
            rim.transform.position = new Vector3(0.35f,2.01f,-5.95f);
            rim.color = new Color(0.82f,0.90f,1.0f);
            rim.intensity = 1.0f;
            rim.range = 5.0f;
        }

        static T SaveAsset<T>(T data, string name) where T : UnityEngine.Object
        {
            var path = generated + "/" + name;
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(data, path);
                return data;
            }
            // A regenerated mesh can have a new vertex layout under the same asset GUID.
            // Release the old layout before copying it so the editor also refreshes its GPU data.
            if (existing is Mesh previousMesh) previousMesh.Clear(false);
            EditorUtility.CopySerialized(data, existing);
            if (existing is Mesh refreshedMesh) refreshedMesh.UploadMeshData(false);
            UnityEngine.Object.DestroyImmediate(data);
            return existing;
        }

        static void AssignTexture(Material material, string field, string name)
        {
            if (!string.IsNullOrEmpty(name))
                material.SetTexture(field, AssetDatabase.LoadAssetAtPath<Texture>(dataFolder + "/Textures/" + name));
        }

        static Quaternion Rotation(float[] parts) => new Quaternion(parts[0],parts[1],parts[2],parts[3]);
        static Vector3 Vector(float[] parts) => new Vector3(parts[0],parts[1],parts[2]);
        static Color Tone(float[] parts) => parts == null || parts.Length < 4 ? Color.white : new Color(parts[0],parts[1],parts[2],parts[3]);
    }
}
