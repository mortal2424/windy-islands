using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace WindyIslands.Preview
{
    public static partial class BuildPreview
    {
        static partial class VillageLiving
        {
            static readonly Vector3 IslandCenter = new Vector3(60f, 0f, -3f);
            static readonly Vector3 PondCenter = new Vector3(63f, .065f, .6f);

            public static VillageResident[] Build(out Transform[] ducklings, out Transform[] channels)
            {
                var place = new VillageBuilder();
                place.BuildDistrict();
                place.BuildExpeditions();
                ducklings = place.Ducklings;
                channels = place.Channels;
                return place.AddResidents();
            }

            sealed partial class VillageBuilder
            {
                readonly Transform root;
                readonly Transform landmarks;
                readonly Transform actors;
                readonly Dictionary<PrimitiveType, Mesh> primitives = new();
                readonly List<Transform> flags = new();
                readonly List<VillageResident> residents = new();
                readonly Material grass, cliff, wood, stone, paving, clay, cream, peach, teal, water,
                    leaves, leafLight, foliage, sunFoliage, wake, petal, golden, rust, blue, bark, black, white, glass;
                const int ShoreSegments = 48;

                public VillageBuilder()
                {
                    root = new GameObject("Сад фонарей и жители деревни").transform;
                    landmarks = Child(root, "Сад фонарей");
                    actors = Child(root, "Жители и животные");
                    grass = MaterialFor("meadow", 0xB0BB87, "grass", .60f);
                    cliff = MaterialFor("cliff", 0xE3D0BC, "strata", .34f);
                    wood = MaterialFor("oak", 0xB99980, "oak", .74f);
                    stone = MaterialFor("low walls", 0xDAD3BF, "limestone", .75f);
                    paving = MaterialFor("paving", 0xDFDDD2, "paving", .80f);
                    clay = MaterialFor("roof clay", 0xDDA186, "clay", .86f);
                    cream = MaterialFor("cream plaster", 0xF1D9B1, "plaster", .62f);
                    peach = MaterialFor("peach plaster", 0xEDB28E, "plaster", .62f);
                    teal = MaterialFor("teal paint", 0x427C73);
                    water = MaterialFor("pond", 0x4D8586, smoothness: .76f);
                    water.SetFloat("_Kind", 11f);
                    EditorUtility.SetDirty(water);
                    wake = MaterialFor("duck wake", 0x82AEAA, smoothness: .43f);
                    foliage = LeafMaterial("orchard boughs", 0xC3D39D);
                    sunFoliage = LeafMaterial("sunlit orchard boughs", 0xE1D9A1);
                    leaves = MaterialFor("orchard shade", 0x4F734A);
                    leafLight = MaterialFor("orchard sunlit leaves", 0x779351);
                    petal = MaterialFor("pink hollyhock", 0xCF8E9E);
                    golden = MaterialFor("warm yellow", 0xEAC067);
                    rust = MaterialFor("russet coats", 0xAD5F34);
                    blue = MaterialFor("indigo linen", 0x527896);
                    bark = MaterialFor("tree bark", 0x6B513D, "oak", 1.2f);
                    black = MaterialFor("dark details", 0x312921, smoothness: .32f);
                    white = MaterialFor("ivory", 0xF1DDC1);
                    glass = MaterialFor("lantern glass", 0xFFB969, glow: .75f);
                }

                public void BuildDistrict()
                {
                    BuildLand();
                    BuildPostalCorner();
                    Bridge(new Vector3(43.2f, 0, -3), new Vector3(51.9f, 0, -3));
                    var street = Child(landmarks, "Луговая улица");
                    Path(street, 50, -3, 61, -3, 2.42f);
                    Path(street, 61, -3, 68, -3, 2.10f);
                    Path(street, 56, -3, 56, 3.1f, 1.66f);
                    Path(street, 57, -3, 57, -7.5f, 1.8f);
                    Path(street, 56, 3.1f, 62.1f, 4.1f, 1.72f);
                    Path(street, 62.1f, 4.1f, 67.5f, 3f, 1.72f);
                    Path(street, 67.5f, 3f, 68, -3, 1.72f);
                    Path(street, 57, -7.5f, 65.5f, -7.5f, 1.8f);

                    Cottage(new Vector3(59.7f, 0, -9.4f), cream, 2.38f);
                    Cottage(new Vector3(64.3f, 0, -9.3f), peach, 2.55f);
                    Cottage(new Vector3(68, 0, -5.7f), cream, 2.19f);
                    BuildPond();
                    Bench(new Vector3(61.1f, 0, 3.12f), 180);
                    Bench(new Vector3(66.5f, 0, 2.6f), -128);
                    Bench(new Vector3(57.45f, 0, .3f), -90);
                    foreach (var at in new[] { new Vector3(51.8f,0,-4.7f), new Vector3(55,0,-4.5f),
                                 new Vector3(57.8f,0,-4.5f), new Vector3(61.8f,0,-4.5f), new Vector3(66,0,-3.9f),
                                 new Vector3(67.8f,0,1.7f), new Vector3(63,0,4.9f), new Vector3(56,0,4.3f) })
                        Lantern(at);
                    var trees = Child(landmarks, "Сад и цветники");
                    int index = 0;
                    foreach (var at in new[] { new Vector3(53.8f,0,-6.0f), new Vector3(54.6f,0,2.2f),
                                 new Vector3(56.2f,0,5.3f), new Vector3(59.1f,0,4.8f), new Vector3(61.4f,0,5.8f),
                                 new Vector3(67.7f,0,3.9f), new Vector3(69.4f,0,-1.5f), new Vector3(56,0,-9.3f) })
                        Tree(trees, at, index++);
                    Bunting(new Vector3(55.2f, 2.9f, -4.32f), new Vector3(55.2f, 2.9f, -1.62f));
                    Bunting(new Vector3(58.4f, 2.9f, -7.85f), new Vector3(64.1f, 2.9f, -7.85f));
                    TextSign(new Vector3(42.75f, 1.1f, -4.55f), "Сад фонарей →", 0);
                    TextSign(new Vector3(52.25f, 1.1f, -4.55f), "← К деревне", 0);
                    Finish(street);
                    Finish(trees);
                    foreach (var renderer in trees.GetComponentsInChildren<MeshRenderer>())
                        if (renderer.sharedMaterial == foliage || renderer.sharedMaterial == sunFoliage)
                            renderer.shadowCastingMode = ShadowCastingMode.Off;
                    root.gameObject.AddComponent<VillageWind>().Configure(flags.ToArray());
                    Physics.SyncTransforms();
                    for (float x = 43.25f; x < 54f; x += .25f)
                        Ground(x, -3f);
                }

                void BuildPostalCorner()
                {
                    var post = Child(root, "Деревенская почта");
                    post.position = Ground(-2.65f, -8.6f);
                    Box(post, new Vector3(0,.43f,0), new Vector3(.16f,.86f,.17f), wood);
                    Box(post, new Vector3(0,1.05f,0), new Vector3(.59f,.48f,.42f), teal);
                    Box(post, new Vector3(0,1.32f,0), new Vector3(.72f,.09f,.55f), clay, Quaternion.Euler(-9,0,0));
                    Box(post, new Vector3(0,1.18f,-.217f), new Vector3(.37f,.041f,.025f), black);
                    Box(post, new Vector3(0,1.01f,-.22f), new Vector3(.25f,.15f,.026f), cream);
                    foreach (int side in new[] {-1,1})
                        Rod(post, new Vector3(side*.12f,1.075f,-.238f), new Vector3(0,1f,-.238f), .009f, rust);
                    Solid(post, new Vector3(0,.65f,0), new Vector3(.55f,1.3f,.42f));
                    Finish(post);
                    foreach (Vector2 anchor in new[] { new Vector2(-2.8f,-9.5f), new Vector2(3.7f,-10f),
                                 new Vector2(-11.5f,-4.5f), new Vector2(58f,-4.5f), new Vector2(64f,3.7f) })
                    {
                        var bed = Child(root, "Цветник с шалфеем");
                        bed.position = Ground(anchor.x, anchor.y);
                        Box(bed, Vector3.up * .08f, new Vector3(1.26f,.16f,.49f), wood);
                        Box(bed, Vector3.up * .16f, new Vector3(1.13f,.03f,.39f), bark);
                        for (int i = 0; i < 9; i++)
                        {
                            float x = (i - 4) * .123f;
                            float z = .094f * Mathf.Sin(4.3f * i);
                            Vector3 basePoint = new Vector3(x,.17f,z);
                            Vector3 tip = basePoint + new Vector3(.035f * Mathf.Cos(i), .21f + .15f * Mathf.Abs(Mathf.Sin(i)), .018f);
                            Rod(bed, basePoint, tip, .012f, leaves);
                            for (int side = -1; side <= 1; side += 2)
                                Ball(bed, Vector3.Lerp(basePoint,tip,.34f) + Vector3.right * side * .035f,
                                    new Vector3(.048f,.14f,.038f), leafLight, Quaternion.Euler(0,0,-side*38));
                            for (int bud = 0; bud < 3; bud++)
                                Ball(bed, tip + Vector3.up * bud * .034f, Vector3.one * (.073f - bud * .012f),
                                    i % 3 == 0 ? white : petal);
                        }
                        Solid(bed, new Vector3(0,.08f,0), new Vector3(1.26f,.16f,.49f));
                    Finish(bed);
                    }
                }

                void BuildLand()
                {
                    var turf = new List<Vector3> { Vector3.zero };
                    var grassFaces = new List<int>();
                    var rock = new List<Vector3>();
                    var rockFaces = new List<int>();
                    for (int i = 0; i < ShoreSegments; i++)
                    {
                        float angle = 2 * Mathf.PI * i / ShoreSegments;
                        float outline = 1f + .056f * Mathf.Sin(5 * angle + .64f) + .035f * Mathf.Cos(8 * angle);
                        turf.Add(outline * new Vector3(11.35f * Mathf.Cos(angle), 0, 9.55f * Mathf.Sin(angle)));
                        grassFaces.Add(0);
                        grassFaces.Add(1 + (i + 1) % ShoreSegments);
                        grassFaces.Add(i + 1);
                    }
                    var shelf = Child(landmarks, "Луговой остров");
                    shelf.position = IslandCenter;
                    Mesh top = SurfaceMesh("district terrain", turf, grassFaces);
                    AddRenderer(shelf, top, grass);
                    shelf.gameObject.AddComponent<MeshCollider>().sharedMesh = top;
                    for (int i = 0; i < ShoreSegments; i++)
                    {
                        Vector3 a = turf[i + 1], b = turf[1 + (i + 1) % ShoreSegments];
                        for (int ledge = 0; ledge < 3; ledge++)
                        {
                            Vector3 a0 = CliffPoint(a, i, ledge), a1 = CliffPoint(a, i, ledge + 1);
                            Vector3 b0 = CliffPoint(b, (i + 1) % ShoreSegments, ledge);
                            Vector3 b1 = CliffPoint(b, (i + 1) % ShoreSegments, ledge + 1);
                            int start = rock.Count;
                            rock.AddRange(new[] { a0, a1, b0, b1 });
                            rockFaces.AddRange(new[] { start, start + 2, start + 1, start + 2, start + 3, start + 1 });
                        }
                    }
                    AddRenderer(Child(shelf, "Слоистый обрыв"), SurfaceMesh("district cliffs", rock, rockFaces), cliff);
                }

                static Vector3 CliffPoint(Vector3 point, int index, int level)
                {
                    float wave = Mathf.Sin(index * 1.17f);
                    return level switch
                    {
                        0 => point,
                        1 => point * (.91f + .04f * wave) - Vector3.up * (1.15f + .35f * wave),
                        2 => point * (.61f + .08f * wave) - Vector3.up * (3.55f + .86f * wave),
                        _ => point * (.18f + .04f * wave) - Vector3.up * (7.35f + .92f * wave)
                    };
                }

                void Bridge(Vector3 start, Vector3 end)
                {
                    var bridge = Child(landmarks, "Дощатый мост к Саду фонарей");
                    bridge.position = (start + end) / 2;
                    bridge.rotation = Quaternion.LookRotation(end - start);
                    float length = Vector3.Distance(start, end);
                    const float width = 2.98f;
                    var deck = bridge.gameObject.AddComponent<BoxCollider>();
                    deck.center = new Vector3(0, BridgeDeckTop - .095f, 0);
                    deck.size = new Vector3(width, .19f, length);
                    int boards = Mathf.CeilToInt(length / .36f);
                    for (int i = 0; i < boards; i++)
                    {
                        float u = (i + .5f) / boards;
                        float z = Mathf.Lerp(-length / 2, length / 2, u);
                        Box(bridge, new Vector3(0, BridgeDeckTop - .10f, z), new Vector3(width + .08f, .20f, length / boards + .004f), wood);
                    }
                    foreach (int side in new[] { -1, 1 })
                    {
                        float x = side * 1.45f;
                        for (int i = 0; i < 9; i++)
                        {
                            float z = Mathf.Lerp(-length / 2, length / 2, i / 8f);
                            Box(bridge, new Vector3(x, .38f, z), new Vector3(.11f, .87f, .11f), wood);
                        }
                        for (int rail = 0; rail < 2; rail++)
                            Box(bridge, new Vector3(x, .39f + rail * .30f, 0), new Vector3(.105f, .08f, length + .1f), wood);
                        var railCollider = bridge.gameObject.AddComponent<BoxCollider>();
                        railCollider.center = new Vector3(x, .39f, 0);
                        railCollider.size = new Vector3(.13f, .79f, length);
                    }
                    Finish(bridge);
                }

                void Path(Transform parent, float ax, float az, float bx, float bz, float width)
                {
                    var a = new Vector3(ax, .008f, az);
                    var b = new Vector3(bx, .008f, bz);
                    Box(parent, (a + b) * .5f, new Vector3(width, .026f, Vector3.Distance(a, b) + .12f), paving,
                        Quaternion.LookRotation(b - a));
                }

                void Cottage(Vector3 position, Material plaster, float height)
                {
                    var home = Child(landmarks, "Дом с черепичной крышей");
                    home.position = position;
                    Box(home, new Vector3(0, height / 2, 0), new Vector3(3.18f, height, 2.77f), plaster);
                    Box(home, new Vector3(0, .14f, 0), new Vector3(3.32f, .28f, 2.88f), stone);
                    var walls = home.gameObject.AddComponent<BoxCollider>();
                    walls.center = new Vector3(0, height / 2, 0);
                    walls.size = new Vector3(3.18f, height, 2.77f);
                    Gable(home, height, plaster);
                    foreach (int side in new[] { -1, 1 })
                    {
                        var slope = Quaternion.Euler(0, 0, -side * 27f);
                        var eave = new Vector3(side * .855f, height + .44f, 0);
                        var roof = Child(home, "Скат крыши");
                        roof.SetLocalPositionAndRotation(eave, slope);
                        Solid(roof, Vector3.zero, new Vector3(1.93f, .145f, 3.22f));
                        Box(home, eave, new Vector3(1.93f, .145f, 3.22f), clay, slope);
                        for (int tile = 0; tile < 12; tile++)
                            Rod(home, eave + slope * new Vector3(-.95f, .078f, -1.48f + tile * .27f),
                                eave + slope * new Vector3(.95f, .078f, -1.48f + tile * .27f), .042f, clay);
                        Window(home, new Vector3(side * .98f, 1.4f, 1.405f));
                    }
                    Box(home, new Vector3(0, .67f, 1.414f), new Vector3(.73f, 1.25f, .11f), wood);
                    Box(home, new Vector3(0, .70f, 1.477f), new Vector3(.62f, 1.16f, .045f), teal);
                    Ball(home, new Vector3(.21f, .64f, 1.511f), Vector3.one * .073f, golden);
                    Box(home, new Vector3(0, .068f, 1.61f), new Vector3(1.05f, .135f, .44f), stone);
                    Box(home, new Vector3(-.91f, height + .74f, -.72f), new Vector3(.41f, 1.05f, .41f), stone);
                    Box(home, new Vector3(-.91f, height + 1.26f, -.72f), new Vector3(.48f, .12f, .48f), clay);
                    Box(home, new Vector3(0, height + .018f, 1.400f), new Vector3(3.18f, .10f, .11f), wood);
                    Rod(home, new Vector3(0, height + .04f, 1.43f), new Vector3(0, height + .79f, 1.43f), .050f, wood);
                    if (plaster == peach)
                        for (int strip = 0; strip < 7; strip++)
                            Box(home, new Vector3((strip - 3) * .138f, 1.46f, 1.745f),
                                new Vector3(.147f, .047f, .74f), (strip & 1) == 0 ? petal : cream,
                                Quaternion.Euler(12, 0, 0));
                    Finish(home);
                }

                void Gable(Transform parent, float y, Material plaster)
                {
                    var vertices = new List<Vector3>();
                    var faces = new List<int>();
                    foreach (int side in new[] { -1, 1 })
                    {
                        int i = vertices.Count;
                        vertices.Add(new Vector3(-1.59f, y, side * 1.385f));
                        vertices.Add(new Vector3(1.59f, y, side * 1.385f));
                        vertices.Add(new Vector3(0, y + .85f, side * 1.385f));
                        faces.AddRange(side > 0 ? new[] { i, i + 1, i + 2 } : new[] { i, i + 2, i + 1 });
                    }
                    AddRenderer(Child(parent, "Фронтоны"), SurfaceMesh(parent.position.x + " gable", vertices, faces), plaster);
                }

                void Window(Transform home, Vector3 at)
                {
                    Box(home, at, new Vector3(.56f, .70f, .11f), wood);
                    Box(home, at + Vector3.forward * .063f, new Vector3(.44f, .55f, .039f), blue);
                    Box(home, at + Vector3.forward * .087f, new Vector3(.04f, .55f, .022f), white);
                    Box(home, at + Vector3.forward * .087f, new Vector3(.44f, .036f, .022f), white);
                    for (int i = -1; i <= 1; i += 2)
                        Box(home, at + new Vector3(i * .337f, 0, .060f), new Vector3(.145f, .65f, .050f), teal,
                            Quaternion.Euler(0, i * 13, 0));
                    Box(home, at + new Vector3(0, -.32f, .14f), new Vector3(.67f, .14f, .29f), clay);
                    for (int i = 0; i < 4; i++)
                        Flower(home, at + new Vector3(-.23f + .155f * i, -.238f, .20f), i % 2 == 0 ? petal : golden, .75f);
                }

                void BuildPond()
                {
                    var pond = Child(landmarks, "Утиный пруд");
                    pond.position = PondCenter;
                    var surface = new List<Vector3> { Vector3.zero };
                    var tris = new List<int>();
                    for (int i = 0; i < ShoreSegments; i++)
                    {
                        float angle = 2 * Mathf.PI * i / ShoreSegments;
                        float shape = 1 + .055f * Mathf.Sin(angle * 5) + .025f * Mathf.Cos(angle * 7);
                        Vector3 point = new Vector3(Mathf.Cos(angle) * 2.82f, 0, Mathf.Sin(angle) * 2.34f) * shape;
                        surface.Add(point);
                        tris.AddRange(new[] { 0, 1 + (i + 1) % ShoreSegments, i + 1 });
                        Ball(pond, point * 1.025f + Vector3.down * .008f,
                            new Vector3(.43f + .13f * Mathf.Sin(i * 1.79f), .17f, .37f), stone);
                        if (i % 7 == 0)
                            for (int stem = 0; stem < 4; stem++)
                            {
                                Vector3 foot = point * (1.004f + .026f * stem) + new Vector3(.078f * stem, 0, 0);
                                Vector3 top = foot + new Vector3(.075f, .39f + .082f * stem, .025f);
                                Rod(pond, foot, top, .019f, leaves);
                                Ball(pond, top, new Vector3(.06f, .12f, .056f), bark);
                            }
                    }
                    AddRenderer(Child(pond, "Вода"), SurfaceMesh("duck pond surface", surface, tris), water);
                    var lily = MaterialFor("waterlily", 0x658E4C, smoothness: .29f);
                    for (int i = 0; i < 8; i++)
                    {
                        float angle = i * 2.39996f;
                        var at = new Vector3(1.94f * Mathf.Cos(angle), .02f, 1.55f * Mathf.Sin(angle));
                        Ball(pond, at, new Vector3(.35f, .023f, .31f), lily);
                        if (i % 3 == 0) Flower(pond, at, i % 2 == 0 ? petal : white, .55f);
                    }
                    Finish(pond);
                }

                void Tree(Transform group, Vector3 at, int index)
                {
                    float size = .90f + .16f * (index % 3);
                    Solid(group, at + new Vector3(0,.8f,0) * size, new Vector3(.33f,1.6f,.33f) * size);
                    Rod(group, at, at + new Vector3(.15f, 1.6f * size, -.08f), .19f * size, bark);
                    for (int bough = 0; bough < 6; bough++)
                    {
                        float angle = bough * 2.39996f + index;
                        var crown = at + new Vector3(Mathf.Cos(angle) * .85f,
                            1.9f + .49f * Mathf.Sin(bough * 1.52f), Mathf.Sin(angle) * .76f) * size;
                        Rod(group, at + Vector3.up * 1.04f * size, crown, .065f, bark);
                        for (int fan = 0; fan < 6; fan++)
                        {
                            float heading = angle * Mathf.Rad2Deg + fan * 59f;
                            var swivel = Quaternion.Euler(-24f + 19f * fan, heading, 13f * Mathf.Sin(bough + fan));
                            Vector3 offset = swivel * new Vector3(.19f, .21f, .13f) * size;
                            Part(group, PrimitiveType.Quad, crown + offset,
                                new Vector3(1.86f, 1.48f, 1) * size, (fan + index) % 4 == 0 ? sunFoliage : foliage, swivel);
                        }
                        if (bough % 2 == 0)
                            for (int fruit = 0; fruit < 3; fruit++)
                                Ball(group, crown + new Vector3(Mathf.Cos(fruit * 2.13f) * .65f, -.40f,
                                        Mathf.Sin(fruit * 2.13f) * .57f) * size,
                                    Vector3.one * .14f, (index & 1) == 0 ? golden : rust);
                    }
                    for (int i = 0; i < 11; i++)
                    {
                        float a = i * 2.39996f + index;
                        float r = .63f + .043f * i;
                        Flower(group, at + new Vector3(Mathf.Cos(a) * r, .01f, Mathf.Sin(a) * r),
                            (i + index) % 3 == 0 ? golden : petal, .8f + .11f * (i % 4));
                    }
                }

                void Flower(Transform parent, Vector3 at, Material bloom, float size)
                {
                    Rod(parent, at, at + Vector3.up * .195f * size, .015f, leafLight);
                    Ball(parent, at + new Vector3(.044f, .071f, 0) * size, new Vector3(.10f, .036f, .044f) * size, leaves);
                    Ball(parent, at + Vector3.up * .206f * size, new Vector3(.113f, .073f, .100f) * size, bloom);
                }

                void Bench(Vector3 at, float yaw)
                {
                    var seat = Child(landmarks, "Скамья у дорожки");
                    seat.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Box(seat, new Vector3(side * .61f, .22f, 0), new Vector3(.13f, .45f, .40f), stone);
                        Box(seat, new Vector3(side * .61f, .53f, -.185f), new Vector3(.055f, .52f, .080f), wood);
                    }
                    Box(seat, new Vector3(0, .43f, 0), new Vector3(1.58f, .086f, .50f), wood);
                    Box(seat, new Vector3(0, .67f, -.20f), new Vector3(1.58f, .18f, .063f), wood);
                    Solid(seat, new Vector3(0,.25f,0), new Vector3(1.58f,.5f,.50f));
                    Finish(seat);
                }

                void Lantern(Vector3 at)
                {
                    var lamp = Child(landmarks, "Фонарь садовой дорожки");
                    lamp.position = at;
                    Rod(lamp, Vector3.zero, Vector3.up * 1.78f, .060f, wood);
                    Box(lamp, new Vector3(.13f, 1.76f, 0), new Vector3(.36f, .07f, .07f), wood);
                    Box(lamp, new Vector3(.28f, 1.61f, 0), new Vector3(.18f, .21f, .18f), glass);
                    Box(lamp, new Vector3(.28f, 1.73f, 0), new Vector3(.26f, .06f, .26f), teal);
                    Box(lamp, new Vector3(.28f, 1.50f, 0), new Vector3(.21f, .044f, .21f), teal);
                    Solid(lamp, new Vector3(0,.90f,0), new Vector3(.13f,1.8f,.13f));
                    Finish(lamp);
                }

                void Bunting(Vector3 start, Vector3 end)
                {
                    var rope = Child(landmarks, "Гирлянда над улицей");
                    Rod(rope, start - Vector3.up * start.y, start, .055f, wood);
                    Rod(rope, end - Vector3.up * end.y, end, .055f, wood);
                    int count = Mathf.CeilToInt(Vector3.Distance(start, end) * 2.5f);
                    Vector3 previous = start;
                    var palette = new[] { petal, teal, golden, blue, cream };
                    for (int i = 1; i <= count; i++)
                    {
                        float t = i / (float)count;
                        Vector3 next = Vector3.Lerp(start, end, t) - Vector3.up * (.30f * Mathf.Sin(t * Mathf.PI));
                        Rod(rope, previous, next, .012f, wood);
                        if (i != count)
                        {
                            var holder = Child(rope, "Ветреный флажок");
                            holder.position = next;
                            var leaf = Child(holder, "Полотнище");
                            leaf.localRotation = Quaternion.LookRotation(Vector3.Cross(end - start, Vector3.up));
                            var triangle = new List<Vector3> { new(-.117f,0,0), new(.117f,0,0), new(.022f,-.245f,0) };
                            var cap = new List<int> { 0, 2, 1 };
                            AddRenderer(leaf, SurfaceMesh("pennant", triangle, cap), palette[i % palette.Length]);
                            flags.Add(holder);
                        }
                        previous = next;
                    }
                    Finish(rope, false);
                }

                void TextSign(Vector3 at, string caption, float yaw)
                {
                    var sign = Child(landmarks, caption);
                    sign.SetPositionAndRotation(at - Vector3.up * at.y, Quaternion.Euler(0, yaw, 0));
                    Rod(sign, Vector3.zero, Vector3.up * (at.y + .24f), .072f, wood);
                    Box(sign, Vector3.up * at.y, new Vector3(1.88f, .37f, .12f), wood);
                    var label = Child(sign, "Надпись").gameObject.AddComponent<TextMesh>();
                    label.transform.localPosition = new Vector3(0, at.y, -.068f);
                    label.text = caption;
                    label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    label.GetComponent<MeshRenderer>().sharedMaterial = label.font.material;
                    label.anchor = TextAnchor.MiddleCenter;
                    label.alignment = TextAlignment.Center;
                    label.fontSize = 48;
                    label.characterSize = .28f;
                    label.color = new Color32(255, 235, 203, 255);
                }

                public VillageResident[] AddResidents()
                {
                    Person("Мира, садовница", rust, teal, 0, .86f, "Мира: За холмом мой сад. Там утки у пруда.",
                        Route((-1.2f, -7), (-1.12f, -4.2f), (-2.6f, -3), (-1.25f, -1.1f), (-1, -4)));
                    Person("Тиша, почтальон", white, blue, 1, 1.02f, "Тиша: Я иду к рыночному мосту.",
                        Route((-3.5f, -3), (-7.2f, -3), (-11, -3), (-14.5f, -3), (-11, -3), (-7.2f, -3)));
                    Person("Филя, торговец", bark, golden, 2, .76f, "Филя: На рынке сегодня свежие яблоки.",
                        Route((-26.6f, -2.75f), (-31.2f, -2.65f), (-34.8f, -2.55f), (-34.8f, -.6f), (-31.8f, -2.15f)));
                    Person("Лада, смотрительница", rust, blue, 0, .9f, "Лада: Новый мост ведёт в Сад фонарей.",
                        Route((32.2f, -2.48f), (36.2f, -2.55f), (40.2f, -3.08f), (43.7f, -3.62f), (40.4f, -3.65f), (36, -3.52f)));
                    Person("Ника, фонарщица", white, teal, 1, .95f, "Ника: У пруда тихо. Присядь на скамью.",
                        Route((51.8f, -3.3f), (55.8f, -3.25f), (56.05f, -.10f), (56.1f, 3.1f), (57.8f, 3.42f), (55.8f, 2.6f), (54.4f, -.95f)));
                    Person("Орех, гончар", bark, golden, 2, .73f, "Орех: Я поставил фонари вдоль дорожки.",
                        Route((57, -5.5f), (57.1f, -7.45f), (60.8f, -7.48f), (64.7f, -7.3f), (64.7f, -5.6f), (61.1f, -5.2f)));

                    for (int i = 0; i < 4; i++)
                    {
                        float d = .27f * i;
                        Bird("Дворовая курица " + (i + 1), i % 2 == 0 ? white : rust, false, .39f + .027f * i,
                            Route((2.20f + d, -8.35f), (3.18f + d, -7.88f), (2.7f + d, -6.95f), (1.55f + d, -7.40f)));
                    }
                    for (int i = 0; i < 3; i++)
                    {
                        float d = .38f * i;
                        Bird("Курица в Саду фонарей " + (i + 1), i % 2 == 0 ? golden : white, false, .34f + .05f * i,
                            Route((58.2f + d, -5.15f), (59.35f + d, -5.4f), (60.05f + d, -6.2f), (57.95f + d, -6.3f)));
                        Rabbit("Луговой крольчонок " + (i + 1), i % 2 == 0 ? white : bark,
                            Route((54.2f + d, .25f), (54.72f + d, 1.12f), (55.18f + d, .52f), (54.48f + d, -.48f)));
                        Bird("Утка " + (i + 1), i == 1 ? golden : teal, true, .34f + .035f * i, PondRoute(i));
                    }
                    return residents.ToArray();
                }

                static Vector3 Ground(float x, float z)
                {
                    var origin = new Vector3(x, 1.30f, z);
                    if (!Physics.Raycast(origin, Vector3.down, out RaycastHit floor, 2f, 1, QueryTriggerInteraction.Ignore)
                        || floor.normal.y < .65f)
                        throw new InvalidOperationException($"Village route lacks walkable ground at ({x:F2}, {z:F2}).");
                    return floor.point;
                }

                static Vector3[] Route(params (float x, float z)[] stops)
                {
                    var waypoints = new Vector3[stops.Length];
                    for (int i = 0; i < stops.Length; i++)
                    {
                        var a = stops[i];
                        var b = stops[(i + 1) % stops.Length];
                        waypoints[i] = Ground(a.x, a.z);
                        for (int sample = 1; sample < 8; sample++)
                            Ground(Mathf.Lerp(a.x, b.x, sample / 8f), Mathf.Lerp(a.z, b.z, sample / 8f));
                    }
                    return waypoints;
                }

                static Vector3[] PondRoute(int lane)
                {
                    var path = new Vector3[11];
                    for (int i = 0; i < path.Length; i++)
                    {
                        float a = 2 * Mathf.PI * i / path.Length + lane * 2.1f;
                        path[i] = PondCenter + new Vector3((1.35f + lane * .25f) * Mathf.Cos(a),
                            -.016f, (1.02f + lane * .20f) * Mathf.Sin(a));
                    }
                    return path;
                }

                void Person(string name, Material fur, Material clothes, int breed, float speed, string line, Vector3[] route)
                {
                    var person = Child(actors, name);
                    var body = Child(person, "Корпус");
                    var head = Child(body, "Голова");
                    head.localPosition = new Vector3(0, .94f, 0);
                    Ball(body, new Vector3(0, .65f, 0), new Vector3(.49f, .63f, .38f), clothes);
                    Ball(body, new Vector3(0, .58f, .123f), new Vector3(.32f, .45f, .18f), breed == 2 ? cream : clothes);
                    Ball(body, new Vector3(0, .873f, .019f), new Vector3(.38f, .145f, .327f), breed == 1 ? rust : golden);
                    for (int i = 0; i < 3; i++)
                        Ball(body, new Vector3(.017f, .55f + i * .105f, .205f), Vector3.one * .045f, golden);
                    Ball(head, new Vector3(0, .16f, .018f), new Vector3(.447f, .417f, .352f), fur);
                    Ball(head, new Vector3(0, .095f, .174f), new Vector3(.255f, .199f, breed == 0 ? .245f : .183f), white);
                    Ball(head, new Vector3(0, .115f, breed == 0 ? .302f : .255f), new Vector3(.081f, .051f, .068f), black);
                    var limbs = new Transform[4];
                    for (int i = 0; i < 2; i++)
                    {
                        int side = i == 0 ? -1 : 1;
                        float earHeight = breed == 1 ? .335f : breed == 0 ? .205f : .112f;
                        var earAngle = Quaternion.Euler(0, 0, -side * (breed == 1 ? 12f : 28f));
                        Ball(head, new Vector3(side * .141f, .305f + earHeight * .34f, -.016f),
                            new Vector3(breed == 2 ? .146f : .111f, earHeight, .092f), fur, earAngle);
                        Ball(head, new Vector3(side * .148f, .306f + earHeight * .34f, .017f),
                            new Vector3(.064f, earHeight * .72f, .044f), petal, earAngle);
                        Ball(head, new Vector3(side * .104f, .205f, .165f), new Vector3(.101f, .109f, .062f), white);
                        Ball(head, new Vector3(side * .101f, .194f, .191f), new Vector3(.053f, .069f, .039f), black);
                        Ball(head, new Vector3(side * .101f - .010f, .214f, .209f), Vector3.one * .017f, white);
                        var leg = Child(body, "Ботинок");
                        leg.localPosition = new Vector3(side * .125f, .435f, 0);
                        Ball(leg, new Vector3(0, -.178f, 0), new Vector3(.176f, .38f, .183f), bark);
                        Ball(leg, new Vector3(0, -.353f, .068f), new Vector3(.183f, .160f, .263f), black);
                        limbs[i] = leg;
                        var arm = Child(body, "Рукав");
                        arm.localPosition = new Vector3(side * .218f, .785f, 0);
                        Ball(arm, new Vector3(side * .042f, -.107f, .008f), new Vector3(.177f, .271f, .170f), clothes,
                            Quaternion.Euler(0, 0, side * 14f));
                        Ball(arm, new Vector3(side * .062f, -.245f, .015f), new Vector3(.143f, .139f, .143f), fur);
                        limbs[2 + i] = arm;
                    }
                    if (breed == 0)
                    {
                        Ball(body, new Vector3(.095f, .42f, -.294f), new Vector3(.25f, .231f, .56f), fur,
                            Quaternion.Euler(18, -19, 0));
                        Ball(body, new Vector3(.176f, .47f, -.494f), new Vector3(.155f, .183f, .233f), white);
                    }
                    else Ball(body, new Vector3(0, .443f, -.195f), new Vector3(.189f, .195f, .19f), white);
                    Register(person, body, head, limbs, VillageResident.Motion.Walk, speed, route, line);
                }

                void Bird(string name, Material feathers, bool duck, float speed, Vector3[] route)
                {
                    var bird = Child(actors, name);
                    var body = Child(bird, "Оперение");
                    var head = Child(body, "Голова");
                    head.localPosition = new Vector3(0, duck ? .20f : .32f, .15f);
                    Ball(body, Vector3.up * (duck ? .10f : .245f),
                        new Vector3(.252f, duck ? .223f : .333f, .423f), duck ? white : feathers);
                    Ball(body, new Vector3(0, duck ? .12f : .27f, -.186f), new Vector3(.19f, .154f, .202f), feathers,
                        Quaternion.Euler(-27, 0, 0));
                    Ball(head, new Vector3(0, .058f, .031f), new Vector3(.178f, .181f, .184f), feathers);
                    Ball(head, new Vector3(0, .026f, .143f), new Vector3(.113f, .053f, .138f), golden);
                    if (!duck)
                        for (int i = 0; i < 3; i++)
                            Ball(head, new Vector3(0, .151f - .012f * i, .040f - .048f * i),
                                new Vector3(.056f, .088f, .056f), rust);
                    var feet = duck ? Array.Empty<Transform>() : new Transform[2];
                    for (int i = 0; i < 2; i++)
                    {
                        int side = i == 0 ? -1 : 1;
                        Ball(head, new Vector3(side * .069f, .065f, .088f), Vector3.one * .043f, black);
                        Ball(body, new Vector3(side * .106f, duck ? .127f : .25f, -.040f),
                            new Vector3(.077f, .154f, .25f), duck ? blue : white);
                        if (duck) continue;
                        var leg = Child(body, "Лапка");
                        leg.localPosition = new Vector3(side * .066f, .16f, .017f);
                        Rod(leg, Vector3.zero, Vector3.down * .135f, .024f, golden);
                        Ball(leg, new Vector3(0, -.138f, .037f), new Vector3(.076f, .030f, .119f), golden);
                        feet[i] = leg;
                    }
                    if (duck)
                    {
                        for (int i = 0; i < 2; i++)
                        {
                            float z = -.21f - .085f * i;
                            foreach (int side in new[] { -1, 1 })
                                Rod(bird, new Vector3(side * (.12f + .047f * i), .019f, z),
                                    new Vector3(side * (.21f + .052f * i), .019f, z - .115f), .009f, wake);
                        }
                        Finish(bird, false);
                    }
                    Register(bird, body, head, feet, duck ? VillageResident.Motion.Swim : VillageResident.Motion.Peck, speed,
                        route, null);
                }

                void Rabbit(string name, Material fur, Vector3[] route)
                {
                    var rabbit = Child(actors, name);
                    var body = Child(rabbit, "Корпус");
                    var head = Child(body, "Голова");
                    head.localPosition = new Vector3(0, .225f, .142f);
                    Ball(body, new Vector3(0, .153f, -.026f), new Vector3(.242f, .270f, .387f), fur);
                    Ball(body, new Vector3(0, .15f, -.209f), Vector3.one * .112f, white);
                    Ball(head, new Vector3(0, .039f, .028f), new Vector3(.183f, .177f, .189f), fur);
                    Ball(head, new Vector3(0, .02f, .113f), new Vector3(.093f, .059f, .057f), white);
                    Ball(head, new Vector3(0, .029f, .139f), new Vector3(.035f, .031f, .027f), black);
                    var feet = new Transform[2];
                    for (int i = 0; i < 2; i++)
                    {
                        int side = i == 0 ? -1 : 1;
                        var angle = Quaternion.Euler(-12, 0, -side * 13);
                        Ball(head, new Vector3(side * .052f, .179f, .003f), new Vector3(.062f, .219f, .057f), fur, angle);
                        Ball(head, new Vector3(side * .054f, .181f, .028f), new Vector3(.035f, .167f, .025f), petal, angle);
                        Ball(head, new Vector3(side * .074f, .056f, .085f), Vector3.one * .036f, black);
                        var leg = Child(body, "Лапка");
                        leg.localPosition = new Vector3(side * .088f, .103f, -.05f);
                        Ball(leg, new Vector3(0, -.054f, .065f), new Vector3(.097f, .092f, .196f), fur);
                        feet[i] = leg;
                    }
                    Register(rabbit, body, head, feet, VillageResident.Motion.Hop, .64f, route, null);
                }

                void Register(Transform item, Transform body, Transform head, Transform[] limbs,
                    VillageResident.Motion motion, float speed, Vector3[] route, string line)
                {
                    Finish(body);
                    Finish(head);
                    foreach (Transform limb in limbs) Finish(limb);
                    var ai = item.gameObject.AddComponent<VillageResident>();
                    ai.Configure(route, body, head, limbs, motion, speed, residents.Count * .62f, line);
                    residents.Add(ai);
                }

                static Material LeafMaterial(string name, int tint)
                {
                    var material = MaterialFor(name, tint);
                    material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(
                        "Assets/AdventureData/Textures/leaf-bough.png"));
                    material.SetFloat("_Kind", 5f);
                    material.SetFloat("_Cutoff", .49f);
                    EditorUtility.SetDirty(material);
                    return material;
                }

                static Material MaterialFor(string name, int hex, string texture = null, float scale = 1f,
                    float smoothness = .14f, float glow = 0f)
                {
                    var shader = Shader.Find("Windy Islands/Preview Surface");
                    var material = new Material(shader);
                    material.SetColor("_BaseColor", new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255));
                    material.SetFloat("_Roughness", 1f - smoothness);
                    material.SetFloat("_Glow", glow);
                    if (texture != null)
                    {
                        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/AdventureData/Textures/{texture}.png"));
                        material.SetFloat("_Kind", 1);
                        material.SetFloat("_Frequency", scale);
                    }
                    return SaveAsset(material, "Village living " + name + ".mat");
                }

                static Transform Child(Transform parent, string name)
                {
                    var child = new GameObject(name).transform;
                    child.SetParent(parent, false);
                    return child;
                }

                Mesh Primitive(PrimitiveType type)
                {
                    if (primitives.TryGetValue(type, out Mesh mesh)) return mesh;
                    var sample = GameObject.CreatePrimitive(type);
                    mesh = sample.GetComponent<MeshFilter>().sharedMesh;
                    primitives.Add(type, mesh);
                    UnityEngine.Object.DestroyImmediate(sample);
                    return mesh;
                }

                void Part(Transform parent, PrimitiveType type, Vector3 at, Vector3 size, Material material, Quaternion rotation)
                {
                    Transform part = Child(parent, "Деталь");
                    part.SetLocalPositionAndRotation(at, rotation);
                    part.localScale = size;
                    AddRenderer(part, Primitive(type), material);
                }

                void Box(Transform parent, Vector3 at, Vector3 size, Material material, Quaternion? rotation = null) =>
                    Part(parent, PrimitiveType.Cube, at, size, material, rotation ?? Quaternion.identity);

                void Ball(Transform parent, Vector3 at, Vector3 size, Material material, Quaternion? rotation = null) =>
                    Part(parent, PrimitiveType.Sphere, at, size, material, rotation ?? Quaternion.identity);

                void Rod(Transform parent, Vector3 start, Vector3 end, float radius, Material material)
                {
                    Vector3 delta = end - start;
                    Part(parent, PrimitiveType.Cylinder, (start + end) * .5f,
                        new Vector3(radius * 2, delta.magnitude * .5f, radius * 2), material,
                        Quaternion.FromToRotation(Vector3.up, delta));
                }

                int nextMeshId;
                Mesh SurfaceMesh(string name, List<Vector3> points, List<int> faces)
                {
                    var mesh = new Mesh();
                    mesh.SetVertices(points);
                    mesh.SetTriangles(faces, 0);
                    mesh.RecalculateNormals();
                    return SaveAsset(mesh, $"District surface {nextMeshId++} {name}.asset");
                }

                static void AddRenderer(Transform target, Mesh mesh, Material material)
                {
                    target.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                    target.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
                }

                void Finish(Transform parent, bool shadows = true)
                {
                    var parts = new List<Transform>();
                    var batches = new Dictionary<Material, List<CombineInstance>>();
                    foreach (Transform child in parent)
                    {
                        if (!child.TryGetComponent(out MeshFilter filter) || child.name != "Деталь") continue;
                        Material material = child.GetComponent<MeshRenderer>().sharedMaterial;
                        if (!batches.TryGetValue(material, out List<CombineInstance> batch))
                            batches.Add(material, batch = new List<CombineInstance>());
                        batch.Add(new CombineInstance {
                            mesh = filter.sharedMesh,
                            transform = parent.worldToLocalMatrix * child.localToWorldMatrix
                        });
                        parts.Add(child);
                    }
                    foreach (var batch in batches)
                    {
                        var combined = new Mesh { indexFormat = IndexFormat.UInt32 };
                        combined.CombineMeshes(batch.Value.ToArray(), true, true);
                        Transform group = Child(parent, batch.Key.name);
                        AddRenderer(group, SaveAsset(combined, $"District detail {nextMeshId++}.asset"), batch.Key);
                        if (!shadows) group.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                    }
                    foreach (Transform part in parts) UnityEngine.Object.DestroyImmediate(part.gameObject);
                }
            }
        }
    }
}
