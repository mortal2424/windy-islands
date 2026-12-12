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

        const float BridgeDeckTop = .11f;

        static void ClearBridgeDecks(PreviewData document, Mesh[] meshes)
        {
            foreach (ColliderData deck in document.colliders)
            {
                Vector3 size = Vector(deck.size);
                if (deck.kind != 0 || Mathf.Abs(size.y - .24f) > .01f ||
                    size.x < 2.9f || size.x > 3.2f || size.z < 7f) continue;

                Vector3 center = Vector(deck.position);
                Quaternion toLocal = Quaternion.Inverse(Rotation(deck.rotation));
                var boards = new List<(ObjectData item, float along)>();
                foreach (ObjectData item in document.objects)
                {
                    if (item.group != 0 || item.materials.Length != 1 || document.materials[item.materials[0]].main != "oak.png")
                        continue;
                    Vector3 local = toLocal * (Vector(item.position) - center);
                    Vector3 dimensions = Vector3.Scale(meshes[item.mesh].bounds.size, Vector(item.scale));
                    if (Mathf.Abs(local.x) > .025f || Mathf.Abs(local.z) > size.z * .5f ||
                        dimensions.x < 2.9f || dimensions.x > 3.3f || dimensions.z > .85f) continue;
                    boards.Add((item, local.z));
                }
                if (boards.Count < 2) continue;
                boards.Sort((a, b) => a.along.CompareTo(b.along));
                for (int i = 0; i < boards.Count; i++)
                {
                    ObjectData item = boards[i].item;
                    Bounds bounds = meshes[item.mesh].bounds;
                    int neighbor = i + 1 < boards.Count ? i + 1 : i - 1;
                    float spacing = Mathf.Abs(boards[neighbor].along - boards[i].along);
                    item.position[1] = BridgeDeckTop - bounds.max.y * item.scale[1];
                    item.scale[2] = Mathf.Max(item.scale[2], (spacing + .004f) / bounds.size.z);
                }
                deck.position[1] = BridgeDeckTop - size.y * .5f;
                Debug.Log($"Raised {boards.Count} bridge boards and their collision at {center}.");
            }
        }

        static void ClearSquareSignSightline(PreviewData document)
        {
            // The old square sign and the street lamp line up on the approach from the post office.
            foreach (SignData sign in document.signs)
            {
                if (sign.label != "Площадь") continue;
                Vector3 center = Vector(sign.position) + Vector3.forward * .081f;
                foreach (ObjectData item in document.objects)
                    if (item.group == 0 && Mathf.Abs(item.position[0]-center.x) < .01f &&
                        Mathf.Abs(item.position[2]-center.z) < .01f)
                        item.position[0] -= 1.6f;
                sign.position[0] -= 1.6f;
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
                Quaternion rotation = Rotation(sign.rotation);
                Vector3 center = Vector(sign.position) + rotation * Vector3.forward * .081f;
                LetterSign(colliders,sign.label,center,rotation,2.22f,.45f);
            }

            VillageResident[] residents = VillageLiving.Build(out Transform[] ducklings, out Transform[] channels);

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

            foreach (Transform outfit in rack)
                outfit.gameObject.SetActive(false);

            var actors = new[] { groups[1], groups[2] };
            var coverOutfits = CoverOutfits.Build(actors[0], actors[1], out Transform aviatorPack);
            glider.SetParent(actors[0], true);
            Transform companionWing = UnityEngine.Object.Instantiate(glider, actors[1], false);
            companionWing.name = "Glider";
            var gliders = new[] {
                CoverOutfits.AddGliderPack(actors[0], glider, aviatorPack, .88f),
                CoverOutfits.AddGliderPack(actors[1], companionWing, null, .79f)
            };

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
            var adventure = player.AddComponent<VillageAdventure>();
            adventure.BindExpeditions(ducklings, channels);
            BuildChapterArt(adventure);
            adventure.BindRewardOutfits(CoverOutfits.BuildRewards(actors));
            tokens.AddRange(BuildHarvestApples());
            adventure.Configure(actors, gliders, tokens.ToArray(), coverOutfits, residents, mill,
                beacon, music, reward, camera, Vector(document.spawn));
        }
    }
}
