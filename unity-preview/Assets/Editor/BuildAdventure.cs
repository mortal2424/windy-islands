using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace WindyIslands.Preview
{
    public static partial class BuildPreview
    {
        const string WorldFolder = "Assets/AdventureData";
        const string AdventureGenerated = "Assets/GeneratedAdventure";
        const string AdventureScene = AdventureGenerated + "/Adventure.unity";

        [MenuItem("Приключения/Создать игровую сцену Unity")]
        public static void CreateAdventure() => CreateScene(true);

        [MenuItem("Приключения/Собрать игровой APK Unity")]
        public static void BuildAdventureAndroid() => BuildApk(AdventureScene, true);

        static void SetAdventureAndroidIcon()
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/AdventureBranding/game-icon.png");
            if (!texture)
                throw new InvalidOperationException("The Android game icon could not be imported.");
            var target = NamedBuildTarget.Android;
            foreach (PlatformIconKind kind in PlayerSettings.GetSupportedIconKinds(target))
            {
                PlatformIcon[] slots = PlayerSettings.GetPlatformIcons(target, kind);
                foreach (PlatformIcon slot in slots)
                    slot.SetTextures(Array.ConvertAll(new int[Math.Max(1, slot.minLayerCount)], _ => texture));
                PlayerSettings.SetPlatformIcons(target, kind, slots);
            }
        }

        static void ConfigureAdventure(PreviewData document, List<Transform> groups, Mesh[] meshes, Camera camera)
        {
            var colliders = new GameObject("Village collision").transform;
            foreach (ColliderData source in document.colliders)
            {
                var body = new GameObject("World solid");
                body.transform.SetParent(colliders, false);
                body.transform.SetPositionAndRotation(Vector(source.position), Rotation(source.rotation));
                Vector3 size = Vector(source.size);
                if (source.kind == 3)
                {
                    body.transform.localScale = size;
                    body.AddComponent<MeshCollider>().sharedMesh = meshes[source.mesh];
                }
                else if (source.kind == 1)
                    body.AddComponent<SphereCollider>().radius = size.x * 0.5f;
                else if (source.kind == 2)
                {
                    var capsule = body.AddComponent<CapsuleCollider>();
                    capsule.radius = Mathf.Min(size.x, size.z) * 0.5f;
                    capsule.height = size.y;
                }
                else
                    body.AddComponent<BoxCollider>().size = size;
            }

            foreach (SignData sign in document.signs)
            {
                var text = new GameObject("Sign " + sign.label).AddComponent<TextMesh>();
                text.transform.SetPositionAndRotation(Vector(sign.position), Rotation(sign.rotation));
                text.text = sign.label;
                text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                text.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
                text.fontSize = 44;
                text.characterSize = sign.size * 5f;
                text.color = Tone(sign.color);
                text.anchor = TextAnchor.MiddleCenter;
                text.alignment = TextAlignment.Center;
            }

            var tokens = new List<Transform>();
            var rack = new Transform[6];
            Transform glider = null;
            Transform mill = null;
            for (int i = 3; i < groups.Count; i++)
            {
                Transform group = groups[i];
                if (group.name == "Glider") glider = group;
                else if (group.name == "Windmill") mill = group;
                else if (group.name.StartsWith("Outfit ", StringComparison.Ordinal))
                {
                    string[] index = group.name.Split(' ');
                    int species = int.Parse(index[1]);
                    int style = int.Parse(index[2]);
                    group.SetParent(groups[species + 1], true);
                    rack[species * 3 + style] = group;
                }
                else tokens.Add(group);
            }
            if (!glider || !mill || tokens.Count != 18 || Array.Exists(rack, item => !item) || document.colliders.Length == 0)
                throw new InvalidOperationException("The export must include the original windmill, glider, collision, 18 collectibles and six outfit sets.");

            var actors = new[] { groups[1], groups[2] };
            var gliders = new Transform[2];
            gliders[0] = glider;
            glider.SetParent(actors[0], true);
            gliders[1] = UnityEngine.Object.Instantiate(glider, actors[1], false);
            gliders[1].name = "Glider";
            foreach (Transform wing in gliders)
                wing.gameObject.SetActive(false);

            var beacon = new GameObject("Lighthouse beacon").AddComponent<Light>();
            beacon.type = LightType.Point;
            beacon.transform.position = new Vector3(0, 6.8f, 30.3f);
            beacon.color = new Color(1f, 0.72f, 0.25f);
            beacon.range = 12f;
            beacon.intensity = 3f;
            beacon.enabled = false;

            Physics.SyncTransforms();
            foreach (Vector3 checkpoint in new[] { Vector(document.spawn), new Vector3(-28, 0.3f, -3),
                new Vector3(28, 0.3f, -3), new Vector3(0, 0.3f, -28), new Vector3(0, 0.35f, 28) })
            {
                if (!Physics.Raycast(checkpoint + Vector3.up * 0.42f, Vector3.down, out RaycastHit floor, 1.1f)
                    || floor.normal.y < 0.65f)
                    throw new InvalidOperationException($"No walkable collision at checkpoint {checkpoint}.");
            }

            var player = new GameObject("Adventure");
            var music = player.AddComponent<AudioSource>();
            music.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/AdventureAudio/village.ogg");
            music.loop = true;
            music.playOnAwake = true;
            var reward = player.AddComponent<AudioSource>();
            reward.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/AdventureAudio/chime.ogg");
            reward.playOnAwake = false;
            camera.gameObject.AddComponent<AudioListener>();
            player.AddComponent<VillageAdventure>().Configure(actors, gliders, tokens.ToArray(), rack, mill,
                beacon, music, reward, camera, Vector(document.spawn));
        }
    }
}
