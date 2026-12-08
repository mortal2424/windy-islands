using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WindyIslands.Preview
{
    public static partial class BuildPreview
    {
        static class NativeAnimals
        {
            readonly struct Section
            {
                public readonly float Z, Center, Width, Height;

                public Section(float z, float center, float width, float height)
                {
                    Z = z;
                    Center = center;
                    Width = width;
                    Height = height;
                }
            }

            static readonly Section[] CapybaraHead = {
                new Section(-0.34f, 0.02f, 0.012f, 0.013f),
                new Section(-0.29f, 0.025f, 0.21f, 0.25f),
                new Section(-0.16f, 0.013f, 0.343f, 0.32f),
                new Section(0.02f, 0.002f, 0.357f, 0.327f),
                new Section(0.18f, -0.019f, 0.340f, 0.298f),
                new Section(0.31f, -0.048f, 0.289f, 0.249f),
                new Section(0.43f, -0.080f, 0.227f, 0.183f),
                new Section(0.53f, -0.083f, 0.177f, 0.139f),
                new Section(0.586f, -0.070f, 0.112f, 0.099f),
                new Section(0.609f, -0.065f, 0.004f, 0.007f)
            };

            static readonly Section[] RaccoonHead = {
                new Section(-0.31f, 0.01f, 0.008f, 0.008f),
                new Section(-0.25f, 0.014f, 0.22f, 0.23f),
                new Section(-0.12f, 0.012f, 0.336f, 0.298f),
                new Section(0.045f, 0, 0.356f, 0.278f),
                new Section(0.19f, -0.028f, 0.30f, 0.229f),
                new Section(0.29f, -0.06f, 0.215f, 0.177f),
                new Section(0.39f, -0.091f, 0.135f, 0.116f),
                new Section(0.47f, -0.088f, 0.09f, 0.074f),
                new Section(0.492f, -0.078f, 0.004f, 0.006f)
            };

            readonly struct Finish
            {
                public readonly Material Coat, Strand, Skin, Wet, Cornea, Tooth;

                public Finish(string species)
                {
                    Coat = MaterialFor(species + "-coat", 8, 0.89f);
                    Strand = MaterialFor(species + "-groom", 9, 0.86f);
                    AssignTexture(Coat, "_BaseMap", "fur-" + species + ".png");
                    AssignTexture(Strand, "_BaseMap", "fur-" + species + ".png");
                    UnityEditor.EditorUtility.SetDirty(Coat);
                    UnityEditor.EditorUtility.SetDirty(Strand);
                    Skin = MaterialFor("Animal skin", 8, 0.77f);
                    Wet = MaterialFor("Animal wet surfaces", 8, 0.36f);
                    Cornea = MaterialFor("Animal cornea", 10, 0.30f);
                    Tooth = MaterialFor("Incisors", 8, 0.56f);
                }
            }

            public static void Build(Transform raccoon, Transform capybara)
            {
                BuildAnimal(raccoon, false);
                BuildAnimal(capybara, true);
            }

            static void BuildAnimal(Transform root, bool capybara)
            {
                string species = capybara ? "capybara" : "raccoon";
                var finish = new Finish(species);
                Color coat = ColorFrom(capybara ? "#B27140" : "#746A5D");
                Color feet = ColorFrom(capybara ? "#54392D" : "#302E2D");
                Color throat = ColorFrom(capybara ? "#CF9764" : "#C2AE96");
                Transform face = Joint(root, "Face", new Vector3(0, capybara ? 1.02f : 0.995f, -0.035f));
                var head = Sweep(capybara ? CapybaraHead : RaccoonHead, 44, ShellColor);
                head = Part(face, species + "-head", head, finish.Coat);
                AddGroom(face, species + "-head-groom", head, finish.Strand,
                    capybara ? 4300 : 3700, capybara ? 0.040f : 0.047f, capybara ? 12 : 34, true);

                var body = Ellipsoid(new Vector3(0, 0.445f, -0.035f),
                    capybara ? new Vector3(0.373f, 0.446f, 0.33f) : new Vector3(0.311f, 0.421f, 0.272f),
                    coat, 1f, point => Color.Lerp(coat, throat, 0.75f * Mathf.SmoothStep(0, 1, point.z)));
                Transform chest = Joint(root, "Chest", Vector3.zero);
                body = Part(chest, species + "-body", body, finish.Coat);
                AddGroom(chest, species + "-body-groom", body, finish.Strand,
                    1550, capybara ? 0.028f : 0.024f, capybara ? 44 : 53, false);

                foreach (float side in new[] { -1f, 1f })
                {
                    string suffix = side < 0 ? "L" : "R";
                    var arm = Joint(root, "Arm" + suffix, new Vector3(side * (capybara ? 0.29f : 0.26f), 0.675f, 0.02f));
                    Part(arm, species + "-arm-" + suffix, Ellipsoid(new Vector3(side * 0.053f, -0.14f, 0.022f),
                        new Vector3(0.104f, 0.237f, 0.109f), coat, 0.91f,
                        point => Color.Lerp(coat, feet, Mathf.SmoothStep(0, 1, Mathf.Clamp01(-point.y * 1.36f - 0.36f)))), finish.Coat);
                    var leg = Joint(root, "Foot" + suffix, new Vector3(side * 0.18f, 0.305f, 0.015f));
                    Part(leg, species + "-leg-" + suffix, Ellipsoid(new Vector3(0, -0.114f, 0.055f),
                        new Vector3(0.128f, 0.174f, 0.166f), coat, 0.90f,
                        point => Color.Lerp(coat, feet, Mathf.SmoothStep(0, 1, -point.y + 0.1f))), finish.Coat);
                    MakeEar(face, side, species, capybara, coat, finish);
                    MakeEye(face, head, side, species, capybara, finish);
                    MakeWhiskers(face, side, species, capybara, finish);
                }
                MakeMuzzle(face, head, species, capybara, finish);
                if (!capybara) MakeTail(root, species, coat, finish);

                Color ShellColor(Vector3 point)
                {
                    float x = Mathf.Abs(point.x);
                    if (capybara)
                    {
                        float snout = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.28f, 0.57f, point.z));
                        float brow = Spot(x, point.y, 0.222f, 0.129f - 0.18f * (x - 0.222f), 0.085f, 0.027f)
                            * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.08f, 0.22f, point.z));
                        var forehead = Color.Lerp(coat, ColorFrom("#D7975E"), Mathf.Clamp01((point.y + 0.12f) * 1.85f));
                        var muzzle = Color.Lerp(forehead, ColorFrom("#927355"), snout * 0.81f);
                        float nose = Spot(x, point.y, 0, -0.061f, 0.125f, 0.092f) * Mathf.InverseLerp(0.47f, 0.58f, point.z);
                        float muzzleSplit = Spot(x, point.y, 0, -0.135f, 0.017f, 0.060f) * snout;
                        Color noseColor = Color.Lerp(ColorFrom("#65504B"), ColorFrom("#866D62"),
                            Mathf.InverseLerp(-0.11f, 0.027f, point.y));
                        var expression = Color.Lerp(muzzle, ColorFrom("#573223"), brow * 0.77f);
                        expression = Color.Lerp(expression, ColorFrom("#6D4A3C"), muzzleSplit * 0.35f);
                        return Color.Lerp(expression, noseColor, nose * 0.96f);
                    }

                    float front = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.025f, 0.225f, point.z));
                    float mask = Spot(x, point.y, 0.206f, 0.058f - 0.33f * (x - 0.208f), 0.196f, 0.105f) * front;
                    float cheeks = Spot(x, point.y, 0.197f, -0.105f, 0.198f, 0.096f) * front;
                    float browLine = Spot(x, point.y, 0.167f, 0.16f - 0.23f * (x - 0.17f), 0.16f, 0.042f) * front;
                    float muzzleWhite = Mathf.InverseLerp(0.223f, 0.444f, point.z) * (1 - Mathf.InverseLerp(0.105f, 0.18f, x));
                    var light = Color.Lerp(coat, ColorFrom("#D6C5AE"), Mathf.Clamp01(cheeks * 0.86f + browLine * 0.81f + muzzleWhite));
                    return Color.Lerp(light, ColorFrom("#2B2826"), mask * 0.95f);
                }
            }

            static void MakeEye(Transform face, Mesh head, float side, string species, bool capybara, Finish finish)
            {
                string suffix = side < 0 ? "L" : "R";
                float x = side * (capybara ? 0.228f : 0.184f);
                float y = capybara ? 0.081f : 0.052f;
                float z = FrontDepth(head, x, y);
                Transform socket = Joint(face, "Eye" + suffix, new Vector3(x, y, z + 0.002f));
                socket.localRotation = Quaternion.Euler(-6, side * (capybara ? 33f : 24f), side * 9f);

                float width = capybara ? 0.054f : 0.050f;
                float height = capybara ? 0.034f : 0.030f;
                Vector3 LidPoint(float radial, float angle)
                {
                    float u = Mathf.Cos(angle);
                    float v = Mathf.Sin(angle);
                    float lidHeight = v * (1 - 0.46f * Mathf.Abs(u));
                    return new Vector3(width * u * radial, height * lidHeight * radial,
                        0.026f * (1 - radial * radial) - 0.009f * u * side * radial);
                }

                Color irisDark = ColorFrom(capybara ? "#3D2417" : "#4C2B14");
                Color irisGold = ColorFrom(capybara ? "#975C37" : "#B27934");
                Color sclera = ColorFrom("#D9C8B4");
                var cornea = Surface(18, 64, (radial, angle) => LidPoint(Mathf.Max(0.001f, radial), angle), position =>
                {
                    var point = new Vector2(position.x + side * 0.004f, position.y + 0.0005f);
                    float radius = point.magnitude;
                    float ray = Mathf.Atan2(point.y, point.x);
                    float noise = 0.5f + Mathf.Sin(ray * 39f + radius * 93f) * 0.22f + Mathf.Sin(ray * 71f) * 0.17f;
                    var iris = Color.Lerp(irisDark, irisGold, Mathf.Clamp01(noise) *
                        Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.030f, 0.014f, radius)));
                    iris = Color.Lerp(iris, ColorFrom("#110D0A"),
                        1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.012f, 0.0157f, radius)));
                    Color color = Color.Lerp(iris, sclera, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.026f, 0.030f, radius)));
                    float corners = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(width * 0.52f, width, Mathf.Abs(position.x)));
                    return Color.Lerp(color, ColorFrom("#A07863"), corners * 0.38f);
                });
                var normals = cornea.normals;
                if (normals[normals.Length / 4].z < 0)
                {
                    var indices = cornea.triangles;
                    for (int i = 0; i < indices.Length; i += 3)
                        (indices[i + 1], indices[i + 2]) = (indices[i + 2], indices[i + 1]);
                    cornea.triangles = indices;
                    cornea.RecalculateNormals();
                }
                Part(socket, species + "-cornea-" + suffix, cornea, finish.Cornea, false);
                for (int lid = 0; lid < 2; lid++)
                {
                    var contour = new Vector3[19];
                    for (int i = 0; i < contour.Length; i++)
                        contour[i] = LidPoint(0.98f, Mathf.PI * (lid + i / 18f)) + Vector3.forward * 0.002f;
                    Color rim = ColorFrom(capybara ? (lid == 0 ? "#4A2B20" : "#683D27") : "#292321");
                    Part(socket, species + "-lid-" + suffix + "-" + lid,
                        Stroke(contour, lid == 0 ? 0.0065f : 0.0042f, rim), finish.Skin, false);
                }
            }

            static void MakeEar(Transform face, float side, string species, bool capybara, Color coat, Finish finish)
            {
                string suffix = side < 0 ? "L" : "R";
                var ear = Joint(face, "Ear" + suffix, new Vector3(side * (capybara ? 0.251f : 0.249f),
                    capybara ? 0.247f : 0.222f, capybara ? -0.13f : -0.099f));
                ear.localRotation = Quaternion.Euler(-9, side * 20f, -side * 20f);
                float height = capybara ? 0.085f : 0.139f;
                Part(ear, species + "-ear-" + suffix, Ellipsoid(Vector3.up * 0.032f,
                    new Vector3(capybara ? 0.066f : 0.084f, height, 0.043f), coat, capybara ? 1 : 0.8f,
                    point => Color.Lerp(ColorFrom(capybara ? "#633A27" : "#3B3029"), coat, Mathf.Clamp01(1 - point.z * 1.1f)),
                    capybara ? 0.1f : 0.48f), finish.Coat);
                Part(ear, species + "-ear-fold-" + suffix, Ellipsoid(new Vector3(0, 0.045f, 0.028f),
                    new Vector3(0.045f, height * 0.72f, 0.012f), ColorFrom(capybara ? "#80503B" : "#5D4538"),
                    capybara ? 1 : 0.84f, null, capybara ? 0.06f : 0.42f), finish.Skin);
            }

            static void MakeMuzzle(Transform face, Mesh head, string species, bool capybara, Finish finish)
            {
                float noseZ = capybara ? 0.559f : 0.474f;
                if (!capybara)
                    Part(face, species + "-nose", Ellipsoid(new Vector3(0, -0.055f, noseZ),
                        new Vector3(0.076f, 0.052f, 0.044f), ColorFrom("#292421"), 0.78f), finish.Wet);
                float lip = capybara ? -0.175f : -0.149f;
                var mouth = new Vector3[9];
                for (int i = 0; i < mouth.Length; i++)
                {
                    float across = (i - 4f) / 4f;
                    float x = across * (capybara ? 0.125f : 0.088f);
                    float y = lip + across * across * (capybara ? 0.010f : 0.016f);
                    mouth[i] = new Vector3(x, y, FrontDepth(head, x, y) + 0.0027f);
                }
                Part(face, species + "-lip", Stroke(mouth, capybara ? 0.0027f : 0.0031f, ColorFrom("#4A3027")), finish.Skin);
                Part(face, species + "-philtrum", Stroke(new[] {
                    new Vector3(0, -0.112f, FrontDepth(head, 0, -0.112f) + 0.003f),
                    new Vector3(0, -0.143f, FrontDepth(head, 0, -0.143f) + 0.003f), mouth[4]
                }, 0.0017f, ColorFrom("#674A3C")), finish.Skin);
                foreach (float side in new[] { -1f, 1f })
                {
                    string suffix = side < 0 ? "L" : "R";
                    float x = side * (capybara ? 0.051f : 0.035f);
                    float y = capybara ? -0.066f : -0.067f;
                    float depth = capybara ? FrontDepth(head, x, y) - 0.002f : noseZ + 0.037f;
                    var nostril = Joint(face, species + "-nostril-pivot-" + suffix, new Vector3(x, y, depth));
                    nostril.localRotation = Quaternion.Euler(0, side * 13f, side * 29f);
                    Part(nostril, species + "-nostril-" + suffix, Ellipsoid(Vector3.zero,
                        new Vector3(capybara ? 0.018f : 0.012f, 0.010f, 0.006f), ColorFrom("#251813"), 0.94f), finish.Skin);
                    if (capybara)
                    {
                        float toothX = side * 0.018f;
                        float toothY = lip - 0.013f;
                        Part(face, species + "-incisor-" + suffix, Ellipsoid(new Vector3(toothX, toothY,
                            FrontDepth(head, toothX, toothY) + 0.003f), new Vector3(0.017f, 0.020f, 0.010f),
                            ColorFrom("#E7CB9F"), 0.63f), finish.Tooth);
                    }
                }
            }

            static float FrontDepth(Mesh mesh, float x, float y)
            {
                var vertices = mesh.vertices;
                var triangles = mesh.triangles;
                float depth = 0;
                for (int t = 0; t < triangles.Length; t += 3)
                {
                    Vector3 a = vertices[triangles[t]], b = vertices[triangles[t + 1]], c = vertices[triangles[t + 2]];
                    Vector3 u = b - a, v = c - a;
                    float divisor = u.x * v.y - u.y * v.x;
                    if (Mathf.Abs(divisor) < 0.000001f) continue;
                    float wa = ((x - a.x) * v.y - (y - a.y) * v.x) / divisor;
                    float wb = (u.x * (y - a.y) - u.y * (x - a.x)) / divisor;
                    if (wa >= 0 && wb >= 0 && wa + wb <= 1)
                        depth = Mathf.Max(depth, a.z + u.z * wa + v.z * wb);
                }
                return depth;
            }

            static void MakeWhiskers(Transform face, float side, string species, bool capybara, Finish finish)
            {
                for (int i = 0; i < 4; i++)
                {
                    float spread = 0.021f * i;
                    float muzzle = capybara ? 0.49f : 0.397f;
                    Vector3 start = new Vector3(side * (0.092f + spread * 0.45f), -0.114f - spread * 0.48f, muzzle - spread * 0.52f);
                    Vector3 middle = start + new Vector3(side * 0.093f, 0.012f - spread * 0.66f, -0.011f);
                    Vector3 end = middle + new Vector3(side * (0.085f - spread * 0.42f), -0.009f - spread * 0.27f, -0.059f);
                    Part(face, species + "-whisker-" + side + "-" + i, Stroke(new[] { start, middle, end },
                        0.0016f, ColorFrom(capybara ? "#BC9470" : "#BCA88E")), finish.Skin, false);
                }
            }

            static void MakeTail(Transform root, string species, Color coat, Finish finish)
            {
                var tail = Joint(root, "Tail", new Vector3(0, 0.326f, -0.235f));
                var mesh = Sweep(new[] {
                    new Section(-0.98f, 0.07f, 0.008f, 0.009f),
                    new Section(-0.93f, 0.123f, 0.10f, 0.105f),
                    new Section(-0.79f, 0.145f, 0.151f, 0.15f),
                    new Section(-0.56f, 0.156f, 0.185f, 0.159f),
                    new Section(-0.32f, 0.113f, 0.159f, 0.144f),
                    new Section(-0.13f, 0.052f, 0.126f, 0.128f),
                    new Section(0.015f, 0, 0.068f, 0.067f)
                }, 28, point => Color.Lerp(coat * 1.35f, ColorFrom("#302826"),
                    Mathf.SmoothStep(0, 1, (Mathf.Sin(point.z * 36.5f + point.x * 2.3f) + 0.38f) * 1.4f)));
                mesh = Part(tail, species + "-tail", mesh, finish.Coat);
                AddGroom(tail, species + "-tail-groom", mesh, finish.Strand, 1900, 0.043f, 66, false);
            }

            static Mesh Sweep(Section[] sections, int sides, Func<Vector3, Color> color)
            {
                const int divisions = 5;
                int rows = (sections.Length - 1) * divisions + 1;
                return Surface(rows, sides, (row, theta) =>
                {
                    float progress = row * (sections.Length - 1);
                    int i = Mathf.Min(Mathf.FloorToInt(progress), sections.Length - 2);
                    float t = progress - i;
                    Section a = sections[Mathf.Max(i - 1, 0)], b = sections[i], c = sections[i + 1],
                        d = sections[Mathf.Min(i + 2, sections.Length - 1)];
                    float x = Mathf.Cos(theta) * Mathf.Max(0.002f, Spline(a.Width, b.Width, c.Width, d.Width, t));
                    float y = Mathf.Sin(theta) * Mathf.Max(0.002f, Spline(a.Height, b.Height, c.Height, d.Height, t));
                    return new Vector3(x, y + Spline(a.Center, b.Center, c.Center, d.Center, t), Mathf.Lerp(b.Z, c.Z, t));
                }, color);
            }

            static Mesh Ellipsoid(Vector3 at, Vector3 radii, Color shade, float exponent,
                Func<Vector3, Color> pigment = null, float taper = 0)
            {
                Vector3 Sample(float row, float theta)
                {
                    float angle = Mathf.Lerp(-Mathf.PI * .4995f, Mathf.PI * .4995f, row);
                    float y = PowSigned(Mathf.Sin(angle), exponent);
                    float ring = Mathf.Pow(Mathf.Cos(angle), exponent);
                    float v = Mathf.Lerp(1, 1 - taper, Mathf.Clamp01((y + 0.23f) * 0.81f));
                    return new Vector3(PowSigned(Mathf.Cos(theta), exponent) * ring * v, y,
                        PowSigned(Mathf.Sin(theta), exponent) * ring);
                }
                return Surface(23, 32, (row, theta) => at + Vector3.Scale(radii, Sample(row, theta)),
                    point => pigment == null ? shade : pigment(Vector3.Scale(point - at,
                        new Vector3(1 / radii.x, 1 / radii.y, 1 / radii.z))));
            }

            static Mesh Surface(int rows, int sides, Func<float, float, Vector3> evaluate, Func<Vector3, Color> paint)
            {
                var vertices = new Vector3[rows * sides];
                var uv = new Vector2[vertices.Length];
                var colors = new Color[vertices.Length];
                var triangles = new List<int>((rows - 1) * sides * 6);
                for (int y = 0; y < rows; y++)
                for (int x = 0; x < sides; x++)
                {
                    int i = y * sides + x;
                    float u = (float)x / sides, v = (float)y / (rows - 1);
                    vertices[i] = evaluate(v, u * Mathf.PI * 2);
                    colors[i] = paint(vertices[i]);
                    uv[i] = new Vector2(u, v);
                    if (y == rows - 1) continue;
                    int j = y * sides + (x + 1) % sides;
                    triangles.Add(i); triangles.Add(j); triangles.Add(i + sides);
                    triangles.Add(j); triangles.Add(j + sides); triangles.Add(i + sides);
                }
                var mesh = CreateMesh(vertices, uv, colors, triangles.ToArray());
                if (Vector3.Dot(mesh.normals[vertices.Length / 2], vertices[vertices.Length / 2] - mesh.bounds.center) < 0)
                {
                    for (int i = 0; i < triangles.Count; i += 3)
                        (triangles[i + 1], triangles[i + 2]) = (triangles[i + 2], triangles[i + 1]);
                    mesh.triangles = triangles.ToArray();
                    mesh.RecalculateNormals();
                }
                return mesh;
            }

            static Mesh Stroke(Vector3[] points, float width, Color pigment)
            {
                return Surface(points.Length, 8, (row, theta) =>
                {
                    int i = Mathf.RoundToInt(row * (points.Length - 1));
                    Vector3 tangent = points[Mathf.Min(i + 1, points.Length - 1)] - points[Mathf.Max(i - 1, 0)];
                    Vector3 across = Vector3.Cross(tangent.normalized, Vector3.forward).normalized;
                    Vector3 normal = Vector3.Cross(tangent.normalized, across);
                    float radius = width * Mathf.Lerp(1, 0.22f, row);
                    return points[i] + (across * Mathf.Cos(theta) + normal * Mathf.Sin(theta)) * radius;
                }, _ => pigment);
            }

            static void AddGroom(Transform root, string name, Mesh source, Material material,
                int density, float length, int seed, bool face)
            {
                var points = source.vertices;
                var indices = source.triangles;
                var normals = source.normals;
                var tint = source.colors;
                var coords = source.uv;
                var random = new System.Random(seed);
                var vertices = new List<Vector3>();
                var hairNormals = new List<Vector3>();
                var uv = new List<Vector2>();
                var colors = new List<Color>();
                var triangles = new List<int>();
                for (int i = 0; i < indices.Length; i += 3)
                {
                    int a = indices[i], b = indices[i + 1], c = indices[i + 2];
                    float area = Vector3.Cross(points[b] - points[a], points[c] - points[a]).magnitude * .5f;
                    float expected = area * density;
                    int count = Mathf.FloorToInt(expected + (float)random.NextDouble());
                    for (int strand = 0; strand < count; strand++)
                    {
                        float u = Mathf.Sqrt((float)random.NextDouble()), v = (float)random.NextDouble();
                        float wa = 1 - u, wb = u * (1 - v), wc = u * v;
                        Vector3 at = points[a] * wa + points[b] * wb + points[c] * wc;
                        if (face && at.z > .28f && (at.y > -.08f || Mathf.Abs(at.x) < .19f)) continue;
                        Vector3 normal = (normals[a] * wa + normals[b] * wb + normals[c] * wc).normalized;
                        var flow = face ? new Vector3(Mathf.Sign(at.x) * .54f, at.y > .235f ? .65f : -.78f, -.40f) :
                            new Vector3(.09f * Mathf.Sign(at.x), -.78f, -.48f);
                        flow = Vector3.ProjectOnPlane(flow, normal).normalized;
                        Vector3 side = Vector3.Cross(normal, flow) * Mathf.Lerp(.0012f, .0029f, (float)random.NextDouble());
                        float distance = length * Mathf.Lerp(.40f, 1.20f, (float)random.NextDouble());
                        var basePoint = at - normal * .002f;
                        var middle = basePoint + (flow * .60f + normal * .32f) * distance;
                        var tip = basePoint + (flow * 1.03f + normal * .40f) * distance;
                        var shade = (tint[a] * wa + tint[b] * wb + tint[c] * wc) * Mathf.Lerp(.68f, 1.22f, (float)random.NextDouble());
                        var tex = coords[a] * wa + coords[b] * wb + coords[c] * wc;
                        int start = vertices.Count;
                        Add(basePoint - side, 0);
                        Add(basePoint + side, 0);
                        Add(middle - side * .52f, .55f);
                        Add(middle + side * .52f, .55f);
                        Add(tip, 1);
                        foreach (int index in new[] { 0, 1, 2, 1, 3, 2, 2, 3, 4 }) triangles.Add(start + index);

                        void Add(Vector3 point, float rootToTip)
                        {
                            vertices.Add(point);
                            uv.Add(tex + Vector2.up * rootToTip * .017f);
                            colors.Add(new Color(shade.r, shade.g, shade.b, rootToTip));
                            hairNormals.Add(normal);
                        }
                    }
                }
                var mesh = CreateMesh(vertices.ToArray(), uv.ToArray(), colors.ToArray(), triangles.ToArray(), hairNormals.ToArray());
                Part(root, name, mesh, material, false);
            }

            static Mesh CreateMesh(Vector3[] points, Vector2[] uv, Color[] tint, int[] indices, Vector3[] normals = null)
            {
                var mesh = new Mesh { indexFormat = points.Length > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.vertices = points;
                mesh.uv = uv;
                mesh.colors = tint;
                mesh.triangles = indices;
                if (normals == null) mesh.RecalculateNormals();
                else mesh.normals = normals;
                mesh.RecalculateBounds();
                return mesh;
            }

            static Mesh Part(Transform parent, string name, Mesh mesh, Material material, bool shadows = true)
            {
                var objectRoot = Joint(parent, name, Vector3.zero).gameObject;
                var saved = SaveAsset(mesh, "Native-" + name + ".asset");
                objectRoot.AddComponent<MeshFilter>().sharedMesh = saved;
                var renderer = objectRoot.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                return saved;
            }

            static Transform Joint(Transform parent, string name, Vector3 position)
            {
                var child = new GameObject(name).transform;
                child.SetParent(parent, false);
                child.localPosition = position;
                return child;
            }

            static Material MaterialFor(string name, int kind, float roughness)
            {
                var material = new Material(Shader.Find("Windy Islands/Preview Surface"));
                material.SetFloat("_Kind", kind);
                material.SetFloat("_Roughness", roughness);
                return SaveAsset(material, "Native-" + name + ".mat");
            }

            static Color ColorFrom(string hex) => ColorUtility.TryParseHtmlString(hex, out Color value) ? value.linear : Color.white;
            static float PowSigned(float v, float power) => Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), power);

            static float Spline(float a, float b, float c, float d, float t) =>
                .5f * (2*b + (-a+c)*t + (2*a-5*b+4*c-d)*t*t + (-a+3*b-3*c+d)*t*t*t);

            static float Spot(float x, float y, float centerX, float centerY, float width, float height)
            {
                float radius = new Vector2((x - centerX) / width, (y - centerY) / height).magnitude;
                return 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.55f, 1.13f, radius));
            }
        }
    }
}
