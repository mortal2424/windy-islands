using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace WindyIslands.Preview
{
    public static partial class BuildPreview
    {
        static partial class CoverOutfits
        {
            const string WovenGrain = "aviator-woven-grain";
            const string LeatherGrain = "aviator-leather-grain";

            public static Transform[] Build(Transform raccoon, Transform capybara, out Transform aviatorPack)
            {
                var gold = Fabric("cover-scarf", new Color32(244, 184, 50, 255), smoothness: .12f, grain: WovenGrain, repeats: 3);
                var deepGold = Fabric("cover-scarf-fold", new Color32(197, 133, 36, 255), smoothness: .12f, grain: WovenGrain, repeats: 3);
                var rainYellow = Fabric("cover-rain-yellow", new Color32(250, 186, 47, 255), smoothness: .39f, grain: LeatherGrain, repeats: 3);
                var rainEdge = Fabric("cover-rain-edge", new Color32(219, 143, 28, 255), smoothness: .34f);
                var leather = Fabric("cover-leather", new Color32(139, 80, 51, 255), smoothness: .29f);
                var brass = Fabric("cover-brass", new Color32(203, 130, 54, 255), metal: .56f, smoothness: .48f);
                var lens = Fabric("cover-blue-lens", new Color32(34, 67, 91, 255), metal: .25f, smoothness: .76f);
                var lensGlint = Fabric("cover-lens-highlight", new Color32(176, 220, 231, 255), smoothness: .7f);
                var whisker = Fabric("muzzle-whiskers", new Color32(178, 157, 131, 255), smoothness: .25f);
                AddWhiskers(raccoon, whisker, .20f);
                AddWhiskers(capybara, whisker, .16f);
                return new[] {
                    Aviator(raccoon, gold, deepGold, leather, brass, lens, lensGlint, out aviatorPack),
                    Raincoat(capybara, rainYellow, rainEdge, leather)
                };
            }

            static void AddWhiskers(Transform actor, Material material, float length)
            {
                BodySurface surface = BoundSurface(actor);
                float height = 0;
                foreach (Vector3 point in surface.Points) height = Mathf.Max(height, point.y);
                Vector3 nose = new Vector3(0, 0, float.NegativeInfinity);
                foreach (Vector3 point in surface.Points)
                    if (point.y > height * .66f && point.y < height * .92f && Mathf.Abs(point.x) < .07f && point.z > nose.z)
                        nose = point;
                if (float.IsNegativeInfinity(nose.z))
                    throw new System.InvalidOperationException("Cannot fit whiskers to " + actor.name);

                var points = new List<Vector3>();
                var faces = new List<int>();
                for (int side = -1; side <= 1; side += 2)
                for (int hair = 0; hair < 4; hair++)
                {
                    float x = (.045f + hair * .009f) * side;
                    float y = nose.y - .018f + hair * .006f;
                    Vector3 root = new Vector3(x, y, surface.Front(x, y, nose.z) - .002f);
                    int first = points.Count;
                    for (int row = 0; row < 6; row++)
                    {
                        float t = row / 5f;
                        Vector3 center = root + new Vector3(side * length * t,
                            (.055f - .025f * hair) * t - .025f * t * t, (.09f - .021f * hair) * t - .14f * t * t);
                        float radius = Mathf.Lerp(.0036f, .00065f, t);
                        for (int edge = 0; edge < 4; edge++)
                        {
                            float angle = edge * Mathf.PI / 2;
                            points.Add(center + new Vector3(0, Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
                            if (row == 5) continue;
                            int a = first + row * 4 + edge, b = first + row * 4 + (edge + 1) % 4;
                            if (side < 0) (a,b) = (b,a);
                            faces.AddRange(new[] {a,b,a+4,b,b+4,a+4});
                        }
                    }
                }
                var head = actor.GetComponent<UprightAnimal>().HeadJoint;
                AddMesh(actor, head, "Muzzle whiskers", MeshOf(points.ToArray(), new Vector2[points.Count], faces.ToArray()), material);
            }

            public static GliderPack AddGliderPack(Transform actor, Transform wing, Transform stowed, float mountY)
            {
                var root = Child(actor, $"{actor.name} glider equipment");
                var pack = Anchor(root, actor.GetComponent<UprightAnimal>().TorsoJoint, "Glider backpack");
                BodySurface surface = BoundSurface(actor);
                Vector3 back = surface.Project(new Vector3(0, mountY, -2), Vector3.forward, 0,
                    new Vector3(0, mountY, -.18f));
                var mouth = back + new Vector3(0, .102f, -.057f);
                var body = back + Vector3.back * .044f;
                var canvas = Fabric("glider-rucksack-canvas", new Color32(87, 65, 42, 255),
                    smoothness: .24f, grain: WovenGrain, repeats: 2);
                var straps = Fabric("glider-rucksack-leather", new Color32(114, 67, 40, 255),
                    smoothness: .31f, grain: LeatherGrain, repeats: 2);
                var fasteners = Fabric("glider-rucksack-brass", new Color32(192, 130, 64, 255),
                    metal: .42f, smoothness: .44f);

                LeatherPouch(root, pack, "Glider canvas backpack", body,
                    new Vector3(.284f, .263f, .142f), Quaternion.identity, canvas);
                LeatherPouch(root, pack, "Glider backpack lower leather", body + new Vector3(0, -.074f, -.011f),
                    new Vector3(.277f, .101f, .146f), Quaternion.identity, straps);
                LeatherPouch(root, pack, "Glider backpack opening", mouth,
                    new Vector3(.229f, .039f, .114f), Quaternion.identity, straps);
                foreach (float x in new[] { -.083f, .083f })
                {
                    LeatherPouch(root, pack, "Glider pack webbing", body + new Vector3(x, 0, -.068f),
                        new Vector3(.030f, .207f, .021f), Quaternion.identity, straps);
                    Solid(root, pack, "Glider pack buckle", PrimitiveType.Cube,
                        body + new Vector3(x, -.040f, -.081f), new Vector3(.035f, .025f, .009f),
                        Quaternion.identity, fasteners);
                }

                var flap = Child(root, "Glider backpack hinged lid");
                flap.localPosition = mouth + Vector3.forward * .041f;
                flap.SetParent(pack, true);
                LeatherPouch(root, flap, "Glider backpack flap", mouth + new Vector3(0, .017f, -.013f),
                    new Vector3(.255f, .042f, .145f), Quaternion.identity, straps);

                var deploy = Child(root, "Wing unfolding from pack");
                deploy.localPosition = mouth;
                deploy.SetParent(pack, true);
                wing.SetParent(deploy, true);
                var wingBounds = new Bounds(mouth, Vector3.zero);
                bool first = true;
                foreach (var renderer in wing.GetComponentsInChildren<MeshRenderer>())
                {
                    Bounds bounds = renderer.bounds;
                    // The exported wing used two hanging bars. The backpack now provides a single telescoping spar.
                    if (bounds.size.y > 2f * Mathf.Max(bounds.size.x, bounds.size.z))
                    {
                        UnityEngine.Object.DestroyImmediate(renderer.gameObject);
                        continue;
                    }
                    var local = root.InverseTransformPoint(bounds.center);
                    if (first) wingBounds = new Bounds(local, Vector3.zero);
                    first = false;
                    wingBounds.Encapsulate(local - bounds.extents);
                    wingBounds.Encapsulate(local + bounds.extents);
                }
                if (first) throw new System.InvalidOperationException("Glider canopy geometry is missing.");
                Vector3 socket = new Vector3(wingBounds.center.x, wingBounds.min.y, wingBounds.center.z);
                Vector3 mastTip = mouth + new Vector3(0, .53f, -.055f);
                wing.position += root.TransformVector(mastTip - socket);
                Vector3 mast = mastTip - mouth;
                Solid(root, deploy, "Telescoping wing spar", PrimitiveType.Cylinder, mouth + mast * .5f,
                    new Vector3(.024f, mast.magnitude * .5f, .024f),
                    Quaternion.FromToRotation(Vector3.up, mast), straps);

                var animation = root.gameObject.AddComponent<GliderPack>();
                animation.Configure(pack, flap, deploy, stowed);
                return animation;
            }

            static Transform Aviator(Transform actor, Material gold, Material edge, Material leather,
                Material brass, Material lens, Material glint, out Transform aviatorPack)
            {
                var outfit = Child(actor, "Авиатор");
                BodySurface surface = RestSurface(actor);
                float height = 0;
                foreach (Vector3 point in surface.Points) height = Mathf.Max(height, point.y);
                // Imported skin vertices are sampled for proportions. The accessories are sized
                // independently of the source armature's unit conversion.
                const float nominalHeight = 1.54f;
                const float gameHeight = 1.29f;
                outfit.localScale = Vector3.one * (gameHeight / nominalHeight);
                surface.Rescale(nominalHeight / height);
                Vector3[] points = surface.Points;
                var rig = actor.GetComponent<UprightAnimal>();
                Bounds neck = Slice(points, .97f, 1.16f, .32f);
                Bounds chest = Slice(points, .58f, 1.02f, .29f);
                Transform torso = RotationAnchor(outfit, rig.TorsoJoint, rig.ModelRoot,
                    new Vector3(0, .82f, chest.center.z), "Scarf and backpack attachment");
                var darkLeather = Fabric("aviator-dark-leather", new Color32(88, 52, 35, 255), smoothness: .31f, grain: LeatherGrain, repeats: 2);
                var bagLeather = Fabric("aviator-satchel-leather", new Color32(138, 82, 49, 255),
                    smoothness: .30f, grain: LeatherGrain, repeats: 2);
                var piping = Fabric("aviator-leather-piping", new Color32(169, 108, 62, 255));
                var bedroll = Fabric("aviator-bedroll", new Color32(119, 91, 59, 255));
                BodySurface headSurface = BoundSurface(actor);
                float fittedHeight = 0;
                foreach (Vector3 point in headSurface.Points) fittedHeight = Mathf.Max(fittedHeight, point.y);
                headSurface.Rescale(nominalHeight / fittedHeight);
                Transform goggles = Child(outfit, "Goggles fitted to head");
                goggles.localScale = Vector3.one * (fittedHeight / gameHeight);
                Transform head = Anchor(goggles, rig.HeadJoint, "Goggles attachment");
                AddGoggles(goggles, head, headSurface, darkLeather, brass, lens, glint);

                var vestLeather = Fabric("aviator-vest", new Color32(77, 49, 36, 255), smoothness: .28f,
                    grain: LeatherGrain, repeats: 3);
                AddFittedVest(actor, outfit, surface.Points, chest, vestLeather);
                for (int side = -1; side <= 1; side += 2)
                {
                    var opening = new Vector2[16];
                    for (int i = 0; i < opening.Length; i++)
                    {
                        float t = i / (float)(opening.Length - 1);
                        opening[i] = new Vector2(side * Mathf.Lerp(.079f, .032f, t),
                            Mathf.Lerp(.984f, .603f, t));
                    }
                    AddMesh(outfit, torso, "Bound vest opening",
                        FrontRibbon(surface, opening, .013f, .016f, chest.max.z), leather);
                }

                AddMesh(outfit, torso, "Scarf folded against chest", Band(surface, neck.center.z,
                    front => 1.015f - .089f * front, front => 1.073f - .066f * front, .016f,
                    wave: .020f, ribs: true), edge);
                AddMesh(outfit, torso, "Scarf outer wrap", Band(surface, neck.center.z,
                    front => 1.044f - .074f * front, front => 1.097f - .044f * front, .020f,
                    wave: .015f, ribs: true), gold);
                AddMesh(outfit, torso, "Scarf hem", Band(surface, neck.center.z,
                    front => 1.044f - .074f * front, front => 1.048f - .074f * front, .024f,
                    wave: .015f), edge);
                var knotPivot = new Vector3(0, 1.066f, neck.center.z);
                var knot = surface.Project(knotPivot + Vector3.right * 2, Vector3.left, .021f,
                    knotPivot + Vector3.right * .18f);
                Solid(outfit, torso, "Scarf knot", PrimitiveType.Sphere, knot,
                    new Vector3(.066f, .042f, .081f), Quaternion.Euler(14, -20, -28), gold);
                AddScarfTail(outfit, torso, gold, edge, knot, .44f, .074f, .151f);
                AddScarfTail(outfit, torso, gold, edge, knot + new Vector3(0, -.022f, .025f), .32f, .033f, .110f);

                var crossbody = new Vector2[23];
                for (int i = 0; i < crossbody.Length; i++)
                {
                    float t = i / (float)(crossbody.Length - 1);
                    crossbody[i] = new Vector2(Mathf.Lerp(-.128f, .197f, t), Mathf.Lerp(.968f, .663f, t));
                }
                AddMesh(outfit, torso, "Crossbody leather strap",
                    FrontRibbon(surface, crossbody, .060f, .025f, chest.max.z), darkLeather);
                for (int side = -1; side <= 1; side += 2)
                {
                    var binding = new Vector2[crossbody.Length];
                    for (int i = 0; i < binding.Length; i++)
                        binding[i] = crossbody[i] + Vector2.right * (side * .023f);
                    AddMesh(outfit, torso, "Strap stitching",
                        FrontRibbon(surface, binding, .004f, .029f, chest.max.z), piping);
                }
                var buckle = new Vector3(.049f, .806f, surface.Front(.049f, .806f, chest.max.z) + .036f);
                AddBuckle(outfit, torso, brass, buckle, Quaternion.Euler(0, 0, 40));

                aviatorPack = Child(torso, "Stowed aviator pack");
                float packZ = surface.Project(new Vector3(0, .80f, -2), Vector3.forward, 0,
                    new Vector3(0, .80f, chest.min.z)).z - .044f;
                Solid(outfit, aviatorPack, "Leather rucksack", PrimitiveType.Sphere, new Vector3(0, .763f, packZ),
                    new Vector3(.323f, .324f, .174f), Quaternion.identity, darkLeather);
                Solid(outfit, aviatorPack, "Rucksack flap", PrimitiveType.Sphere, new Vector3(0, .817f, packZ - .051f),
                    new Vector3(.302f, .163f, .107f), Quaternion.identity, leather);
                var roll = new Vector3(0, .922f, packZ - .040f);
                Solid(outfit, aviatorPack, "Canvas bedroll", PrimitiveType.Cylinder, roll,
                    new Vector3(.130f, .198f, .130f), Quaternion.Euler(0, 0, 90), bedroll);
                foreach (float x in new[] { -.191f, .191f })
                {
                    Solid(outfit, aviatorPack, "Bedroll leather loop", PrimitiveType.Cylinder, roll + Vector3.right * x * .68f,
                        new Vector3(.137f, .014f, .137f), Quaternion.Euler(0, 0, 90), darkLeather);
                    for (int turn = 1; turn <= 3; turn++)
                    {
                        var radius = Vector2.one * (.015f * turn);
                        Mesh coil = Ring(Vector3.zero, radius, .0028f, true);
                        Vector3[] vertices = coil.vertices;
                        for (int i = 0; i < vertices.Length; i++)
                            vertices[i] = roll + Vector3.right * x + Quaternion.Euler(0, 90, 0) * vertices[i];
                        coil.vertices = vertices;
                        coil.RecalculateNormals();
                        AddMesh(outfit, aviatorPack, "Rolled canvas edge", coil, piping);
                    }
                }
                var hip = new Vector3(0, .646f, chest.center.z + .061f);
                Vector3 outward = new Vector3(.91f, 0, .41f).normalized;
                Vector3 flank = surface.Project(hip + outward * 2, -outward, 0, hip + outward * .19f);
                var satchel = flank + outward * .011f;
                var satchelRotation = Quaternion.LookRotation(outward) * Quaternion.Euler(0, 0, -13);
                LeatherPouch(outfit, torso, "Satchel body", satchel,
                    new Vector3(.152f, .173f, .063f), satchelRotation, darkLeather);
                LeatherPouch(outfit, torso, "Satchel bound flap",
                    satchel + satchelRotation * new Vector3(0, .041f, .030f),
                    new Vector3(.157f, .092f, .028f), satchelRotation, piping);
                LeatherPouch(outfit, torso, "Satchel leather flap",
                    satchel + satchelRotation * new Vector3(0, .045f, .034f),
                    new Vector3(.147f, .082f, .028f), satchelRotation, bagLeather);
                foreach (float x in new[] { -.039f, .038f })
                {
                    var tab = satchel + satchelRotation * new Vector3(x, .004f, .046f);
                    LeatherPouch(outfit, torso, "Satchel closure", tab,
                        new Vector3(.021f, .062f, .012f), satchelRotation, bagLeather);
                    Solid(outfit, torso, "Satchel brass stud", PrimitiveType.Sphere,
                        tab + satchelRotation * new Vector3(0, -.014f, .008f),
                        Vector3.one * .013f, satchelRotation, brass);
                }
                return outfit;
            }

            static void AddGoggles(Transform outfit, Transform head, BodySurface surface,
                Material strap, Material brass, Material lens, Material glint)
            {
                AddMesh(outfit, head, "Fitted goggle strap", GoggleStrap(surface), strap);
                const int segments = 48;
                var radii = new Vector2(.052f, .034f);
                var bridge = new Vector2[2];
                for (int side = -1; side <= 1; side += 2)
                {
                    var brow = new Vector2(side * .066f, 1.416f + side * .004f);
                    var turn = Quaternion.Euler(0, 0, 7);
                    Vector2 At(float angle, Vector2 ellipse)
                    {
                        return brow + (Vector2)(turn * new Vector3(
                            ellipse.x * Mathf.Cos(angle), ellipse.y * Mathf.Sin(angle), 0));
                    }

                    // Project both edges of the frame and every ring of the lens onto the same head surface.
                    // A rigid lens plane leaves its outer edge suspended above the rounded temple.
                    AddMesh(outfit, head, "Leather goggle seating", ForeheadRing(surface, segments,
                        angle => At(angle, radii + Vector2.one * .002f),
                        angle => At(angle, radii - Vector2.one * .007f), .003f, .005f), strap);
                    AddMesh(outfit, head, "Brass goggle rim", ForeheadRing(surface, segments,
                        angle => At(angle, radii),
                        angle => At(angle, radii - Vector2.one * .005f), .005f, .009f), brass);

                    const int rings = 7;
                    var vertices = new Vector3[(rings + 1) * (segments + 1)];
                    var uv = new Vector2[vertices.Length];
                    var faces = new List<int>();
                    for (int radial = 0; radial <= rings; radial++)
                    {
                        float r = radial / (float)rings;
                        for (int i = 0; i <= segments; i++)
                        {
                            float angle = i * 2 * Mathf.PI / segments;
                            int index = radial * (segments + 1) + i;
                            vertices[index] = OnForehead(surface, At(angle, (radii - Vector2.one * .004f) * r),
                                Mathf.Lerp(.012f, .007f, r * r));
                            uv[index] = Vector2.one * .5f + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (r * .5f);
                            if (i == segments || radial == rings) continue;
                            int next = index + segments + 1;
                            faces.Add(index); faces.Add(next); faces.Add(index + 1);
                            faces.Add(index + 1); faces.Add(next); faces.Add(next + 1);
                        }
                    }
                    AddMesh(outfit, head, "Fitted blue lens", MeshOf(vertices, uv, faces.ToArray()), lens);
                    AddMesh(outfit, head, "Lens glint", ForeheadRing(surface, 16,
                        angle => brow + new Vector2(-.015f + .010f * Mathf.Cos(angle), .015f + .003f * Mathf.Sin(angle)),
                        _ => brow + new Vector2(-.015f, .015f), .013f, .014f), glint);

                    bridge[(side + 1) / 2] = At(side == 1 ? Mathf.PI : 0, radii);
                }
                var bridgePoints = new Vector3[18];
                for (int i = 0; i < bridgePoints.Length / 2; i++)
                {
                    float t = i / (float)(bridgePoints.Length / 2 - 1);
                    Vector2 center = Vector2.Lerp(bridge[0], bridge[1], t) + Vector2.up * (.003f * Mathf.Sin(t * Mathf.PI));
                    bridgePoints[2 * i] = OnForehead(surface, center - Vector2.up * .004f, .008f);
                    bridgePoints[2 * i + 1] = OnForehead(surface, center + Vector2.up * .004f, .008f);
                }
                AddMesh(outfit, head, "Goggle bridge", RibbonEdges(bridgePoints), brass);
            }

            static Mesh GoggleStrap(BodySurface surface)
            {
                const int segments = 96;
                var edges = new Vector3[2 * (segments + 1)];
                var miss = new Vector3(float.NaN, float.NaN, float.NaN);
                for (int i = 0; i <= segments; i++)
                {
                    float angle = i * 2 * Mathf.PI / segments;
                    var radial = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                    float centerY = 1.370f + .039f * Mathf.Max(0f, radial.z);
                    for (int edge = 0; edge < 2; edge++)
                    {
                        float y = centerY + (edge - .5f) * .016f;
                        float front = surface.Front(0, y, float.NaN);
                        float rear = surface.Project(new Vector3(0, y, -2), Vector3.forward, 0, miss).z;
                        // Cast outward from inside the skull so a separate ear cannot define the strap contour.
                        var pivot = new Vector3(0, y, (front + rear) * .5f);
                        Vector3 point = surface.Project(pivot, radial, -.0025f, miss);
                        if (float.IsNaN(point.z))
                            throw new System.InvalidOperationException($"Goggle strap missed the head at angle {angle:F2}.");
                        edges[2 * i + 1 - edge] = point;
                    }
                }
                return RibbonEdges(edges);
            }

            static Mesh ForeheadRing(BodySurface surface, int segments, System.Func<float, Vector2> outer,
                System.Func<float, Vector2> inner, float outerLift, float innerLift)
            {
                var edges = new Vector3[(segments + 1) * 2];
                for (int i = 0; i <= segments; i++)
                {
                    float angle = i * 2 * Mathf.PI / segments;
                    edges[2 * i] = OnForehead(surface, outer(angle), outerLift);
                    edges[2 * i + 1] = OnForehead(surface, inner(angle), innerLift);
                }
                Mesh ring = RibbonEdges(edges);
                int[] faces = ring.triangles;
                System.Array.Reverse(faces);
                ring.triangles = faces;
                ring.RecalculateNormals();
                return ring;
            }

            static Vector3 OnForehead(BodySurface surface, Vector2 point, float lift)
            {
                float z = surface.Front(point.x, point.y, float.NaN);
                if (float.IsNaN(z))
                    throw new System.InvalidOperationException($"Goggle point {point} is outside the forehead.");
                return new Vector3(point.x, point.y, z + lift);
            }

            static void AddFittedVest(Transform actor, Transform outfit, Vector3[] fit, Bounds torso, Material leather)
            {
                AddClippedGarment(actor, outfit, fit, VestCut, .008f, "Skinned leather vest",
                    "Cover-aviator-vest.asset", leather);

                float VestCut(Vector3 point)
                {
                    float x = Mathf.Abs(point.x);
                    float hem = .597f + .029f * Mathf.SmoothStep(0, 1, x / .20f);
                    float armhole = Mathf.Lerp(.233f, .154f, Mathf.SmoothStep(0, 1,
                        Mathf.InverseLerp(.723f, .94f, point.y)));
                    float opening = Mathf.Lerp(.028f, .080f, Mathf.InverseLerp(.82f, 1.005f, point.y));
                    float frontOpening = Mathf.Max(x - opening, torso.center.z + .032f - point.z);
                    return Mathf.Min(point.y - hem, 1.014f - point.y, armhole - x, point.z + .245f, frontOpening);
                }
            }

            static void AddClippedGarment(Transform actor, Transform outfit, Vector3[] fit,
                System.Func<Vector3, float> cutAt, float padding, string name, string meshName, Material material,
                System.Func<int, float> limbCut = null)
            {
                var body = actor.GetComponentInChildren<SkinnedMeshRenderer>();
                var shell = UnityEngine.Object.Instantiate(body.sharedMesh);
                var faces = shell.triangles;
                var vertices = new List<Vector3>(shell.vertices);
                var normals = new List<Vector3>(shell.normals);
                var weights = new List<BoneWeight>(shell.boneWeights);
                var uv = new List<Vector2>(shell.uv);
                var cut = new float[fit.Length];
                float thickness = shell.bounds.size.y * padding;
                // UV islands and hard shading edges can duplicate a vertex with different normals.
                // Use one extrusion direction at each seam so adjacent pieces stay sewn together.
                var seamNormals = new Dictionary<Vector3, Vector3>();
                for (int i = 0; i < vertices.Count; i++)
                {
                    Vector3 position = vertices[i];
                    seamNormals.TryGetValue(position, out Vector3 sum);
                    seamNormals[position] = sum + normals[i];
                }
                for (int i = 0; i < fit.Length; i++)
                {
                    vertices[i] += seamNormals[vertices[i]].normalized * thickness;
                    cut[i] = Mathf.Min(cutAt(fit[i]), limbCut?.Invoke(i) ?? float.PositiveInfinity);
                }

                var garmentFaces = new List<int>();
                var edgeVertices = new Dictionary<(int, int), int>();
                var panel = new List<int>(4);
                for (int i = 0; i < faces.Length; i += 3)
                {
                    panel.Clear();
                    for (int side = 0; side < 3; side++)
                    {
                        int from = faces[i + side], to = faces[i + (side + 1) % 3];
                        bool fromInside = cut[from] >= 0, toInside = cut[to] >= 0;
                        if (fromInside) panel.Add(from);
                        if (fromInside == toInside) continue;
                        var key = (Mathf.Min(from, to), Mathf.Max(from, to));
                        if (!edgeVertices.TryGetValue(key, out int edge))
                        {
                            float t = cut[from] / (cut[from] - cut[to]);
                            edge = vertices.Count;
                            edgeVertices.Add(key, edge);
                            vertices.Add(Vector3.Lerp(vertices[from], vertices[to], t));
                            normals.Add(Vector3.Lerp(normals[from], normals[to], t).normalized);
                            uv.Add(Vector2.Lerp(uv[from], uv[to], t));
                            weights.Add(BlendGarmentWeights(weights[from], weights[to], t));
                        }
                        panel.Add(edge);
                    }
                    for (int corner = 1; corner + 1 < panel.Count; corner++)
                    {
                        garmentFaces.Add(panel[0]);
                        garmentFaces.Add(panel[corner]);
                        garmentFaces.Add(panel[corner + 1]);
                    }
                }
                var bindPoses = shell.bindposes;
                shell.Clear();
                // The body is much larger than a vest. Keep only vertices touched by the cut.
                var remap = new int[vertices.Count];
                var used = new List<int>();
                for (int i = 0; i < garmentFaces.Count; i++)
                {
                    int source = garmentFaces[i];
                    if (remap[source] == 0)
                    {
                        used.Add(source);
                        remap[source] = used.Count;
                    }
                    garmentFaces[i] = remap[source] - 1;
                }
                shell.SetVertices(used.ConvertAll(index => vertices[index]));
                shell.SetNormals(used.ConvertAll(index => normals[index]));
                shell.SetUVs(0, used.ConvertAll(index => uv[index]));
                shell.bindposes = bindPoses;
                shell.boneWeights = used.ConvertAll(index => weights[index]).ToArray();
                shell.SetTriangles(garmentFaces, 0);
                shell.RecalculateTangents();

                // Use the same bind poses, bone weights and world transform as the underlying fur.
                Transform clothing = Child(body.transform.parent, name);
                clothing.SetLocalPositionAndRotation(body.transform.localPosition, body.transform.localRotation);
                clothing.localScale = body.transform.localScale;
                clothing.SetParent(outfit, true);
                var renderer = clothing.gameObject.AddComponent<SkinnedMeshRenderer>();
                renderer.bones = body.bones;
                renderer.rootBone = body.rootBone;
                renderer.localBounds = body.localBounds;
                renderer.sharedMesh = SaveAsset(shell, meshName);
                EditorUtility.SetDirty(renderer.sharedMesh);
                renderer.sharedMaterial = material;
            }

            static BoneWeight BlendGarmentWeights(BoneWeight a, BoneWeight b, float t)
            {
                var joints = new Dictionary<int, float>();
                Accumulate(a, 1 - t);
                Accumulate(b, t);
                var ranked = new List<KeyValuePair<int, float>>(joints);
                ranked.Sort((left, right) => right.Value.CompareTo(left.Value));
                while (ranked.Count < 4) ranked.Add(default);
                float total = ranked[0].Value + ranked[1].Value + ranked[2].Value + ranked[3].Value;
                return new BoneWeight {
                    boneIndex0 = ranked[0].Key, weight0 = ranked[0].Value / total,
                    boneIndex1 = ranked[1].Key, weight1 = ranked[1].Value / total,
                    boneIndex2 = ranked[2].Key, weight2 = ranked[2].Value / total,
                    boneIndex3 = ranked[3].Key, weight3 = ranked[3].Value / total
                };

                void Accumulate(BoneWeight weights, float scale)
                {
                    Add(weights.boneIndex0, weights.weight0 * scale);
                    Add(weights.boneIndex1, weights.weight1 * scale);
                    Add(weights.boneIndex2, weights.weight2 * scale);
                    Add(weights.boneIndex3, weights.weight3 * scale);
                }

                void Add(int bone, float weight)
                {
                    if (weight <= 0) return;
                    joints.TryGetValue(bone, out float existing);
                    joints[bone] = existing + weight;
                }
            }

            static void LeatherPouch(Transform outfit, Transform torso, string name, Vector3 center,
                Vector3 size, Quaternion turn, Material leather)
            {
                const int rings = 16, segments = 24;
                var vertices = new Vector3[(rings + 1) * (segments + 1)];
                var uv = new Vector2[vertices.Length];
                var triangles = new List<int>();
                for (int row = 0; row <= rings; row++)
                {
                    float latitude = Mathf.PI * row / rings;
                    for (int column = 0; column <= segments; column++)
                    {
                        float angle = 2 * Mathf.PI * column / segments;
                        var sphere = new Vector3(Mathf.Sin(latitude) * Mathf.Cos(angle), Mathf.Cos(latitude),
                            Mathf.Sin(latitude) * Mathf.Sin(angle));
                        var rounded = new Vector3(SoftCorner(sphere.x), SoftCorner(sphere.y), SoftCorner(sphere.z));
                        int i = row * (segments + 1) + column;
                        vertices[i] = center + turn * Vector3.Scale(rounded, size * .5f);
                        uv[i] = new Vector2(column / (float)segments, row / (float)rings);
                        if (row == rings || column == segments) continue;
                        int next = i + segments + 1;
                        triangles.Add(i); triangles.Add(i + 1); triangles.Add(next);
                        triangles.Add(i + 1); triangles.Add(next + 1); triangles.Add(next);
                    }
                }
                AddMesh(outfit, torso, name, MeshOf(vertices, uv, triangles.ToArray()), leather);
            }

            static float SoftCorner(float component) =>
                Mathf.Sign(component) * Mathf.Pow(Mathf.Abs(component), .48f);

            static Transform Raincoat(Transform actor, Material gold, Material edge, Material leather)
            {
                var outfit = Child(actor, "Жёлтый дождевик");
                Transform torso = Anchor(outfit, actor.GetComponent<UprightAnimal>().TorsoJoint, "Hood attachment");
                BodySurface surface = BoundSurface(actor);
                Bounds neck = Slice(surface.Points, .86f, .99f, .32f);
                AddClippedGarment(actor, outfit, surface.Points, RaincoatCut, .007f,
                    "Skinned fitted raincoat", "Cover-raincoat.asset", gold);
                AddClippedGarment(actor, outfit, surface.Points, point =>
                    Mathf.Min(RaincoatCut(point), CoatHem(point.x) + .015f - point.y),
                    .010f, "Skinned raincoat hem and cuffs", "Cover-raincoat-hem.asset", edge);
                AddMesh(outfit, torso, "Folded hood extending over shoulders",
                    RainHood(surface, neck.center.z, 0f, 1f), gold);
                AddMesh(outfit, torso, "Folded hood rolled outer edge",
                    RainHood(surface, neck.center.z, .86f, 1f, .004f), edge);

                var placket = new Vector2[22];
                for (int i = 0; i < placket.Length; i++)
                    placket[i] = new Vector2(.009f, Mathf.Lerp(.438f, .817f, i / (float)(placket.Length - 1)));
                AddMesh(outfit, torso, "Raincoat stitched front placket",
                    FrontRibbon(surface, placket, .020f, .013f, neck.max.z), edge);

                foreach (float y in new[] { .57f, .686f, .796f })
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = side * .045f;
                        float front = surface.Front(x, y, neck.max.z) + .012f;
                        Solid(outfit, torso, "Toggle loop", PrimitiveType.Sphere, new Vector3(x, y, front),
                            new Vector3(.052f, .023f, .018f), Quaternion.identity, leather);
                    }
                    float center = surface.Front(0, y, neck.max.z) + .023f;
                    Solid(outfit, torso, "Wooden toggle", PrimitiveType.Sphere, new Vector3(0, y, center),
                        new Vector3(.072f, .019f, .020f), Quaternion.Euler(0, 0, 8), leather);
                }
                return outfit;
            }

            static float RaincoatCut(Vector3 point)
            {
                float x = Mathf.Abs(point.x);
                float neckline = .875f + .079f * Mathf.SmoothStep(0, 1, x / .28f);
                return Mathf.Min(point.y - CoatHem(x), neckline - point.y);
            }

            static float CoatHem(float x) => Mathf.Lerp(.414f, .443f, Mathf.SmoothStep(0, 1,
                Mathf.InverseLerp(.245f, .36f, Mathf.Abs(x))));

            static Mesh RainHood(BodySurface surface, float centerZ, float fromFold, float toFold, float piping = 0f)
            {
                const int columns = 64, rows = 10;
                var vertices = new Vector3[(columns + 1) * (rows + 1)];
                var uv = new Vector2[vertices.Length];
                var faces = new List<int>();
                for (int column = 0; column <= columns; column++)
                {
                    float t = column / (float)columns;
                    float angle = Mathf.Lerp(.68f, 2 * Mathf.PI - .68f, t);
                    var radial = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                    float side = Mathf.Abs(radial.x);
                    float sweep = Mathf.Sin(t * Mathf.PI);
                    float lower = .826f - .073f * sweep + .035f * side;
                    float upper = .873f + .112f * side + .073f * sweep;
                    for (int row = 0; row <= rows; row++)
                    {
                        float u = Mathf.Lerp(fromFold, toFold, row / (float)rows);
                        float y = Mathf.Lerp(lower, upper, u);
                        var pivot = new Vector3(0, y, centerZ);
                        float lift = .010f + Mathf.Sin(u * Mathf.PI * .86f) * (.020f + .026f * side * sweep);
                        lift += Mathf.Sin(angle * 5 + u * 4) * .004f * Mathf.Sin(u * Mathf.PI);
                        Vector3 onBody = surface.Project(pivot + radial * 2, -radial, 0, pivot + radial * .22f);
                        int index = column * (rows + 1) + row;
                        vertices[index] = onBody + radial * (lift + piping);
                        uv[index] = new Vector2(t, u);
                        if (column == columns || row == rows) continue;
                        int next = index + rows + 1;
                        faces.Add(index); faces.Add(next); faces.Add(index + 1);
                        faces.Add(index + 1); faces.Add(next); faces.Add(next + 1);
                    }
                }
                return MeshOf(vertices, uv, faces.ToArray());
            }

            static Material Fabric(string name, Color color, float metal = 0, float smoothness = .22f,
                string grain = null, float repeats = 1)
            {
                var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.SetColor("_BaseColor", color);
                material.SetFloat("_Metallic", metal);
                material.SetFloat("_Smoothness", smoothness);
                material.SetFloat("_Cull", (float)CullMode.Off);
                if (grain != null)
                {
                    var texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/AdventureAnimals/{grain}.png");
                    if (!texture) throw new System.InvalidOperationException($"Missing costume texture: {grain}.");
                    material.SetTexture("_BaseMap", texture);
                    material.SetTextureScale("_BaseMap", Vector2.one * repeats);
                }
                var saved = SaveAsset(material, name + ".mat");
                EditorUtility.SetDirty(saved);
                return saved;
            }

            static Transform Child(Transform parent, string name)
            {
                var child = new GameObject(name).transform;
                child.SetParent(parent, false);
                return child;
            }

            static Transform Anchor(Transform outfit, Transform bone, string name)
            {
                Transform anchor = Child(outfit, name);
                anchor.SetPositionAndRotation(bone.position, bone.rotation);
                anchor.gameObject.AddComponent<AnimalCostumeAttachment>().SetBone(bone);
                return anchor;
            }

            static Transform RotationAnchor(Transform outfit, Transform joint, Transform model,
                Vector3 position, string name)
            {
                Transform anchor = Child(outfit, name);
                anchor.localPosition = position;
                anchor.gameObject.AddComponent<AnimalCostumeAttachment>().SetRotationDriver(joint, model);
                return anchor;
            }

            static void Solid(Transform outfit, Transform anchor, string name, PrimitiveType shape, Vector3 position,
                Vector3 size, Quaternion rotation, Material material)
            {
                var visual = GameObject.CreatePrimitive(shape);
                visual.name = name;
                UnityEngine.Object.DestroyImmediate(visual.GetComponent<Collider>());
                visual.transform.SetParent(outfit, false);
                visual.transform.SetLocalPositionAndRotation(position, rotation);
                visual.transform.localScale = size;
                visual.transform.SetParent(anchor, true);
                visual.GetComponent<MeshRenderer>().sharedMaterial = material;
            }

            static void AddMesh(Transform outfit, Transform anchor, string name, Mesh mesh, Material material)
            {
                Transform visual = Child(outfit, name);
                visual.SetParent(anchor, true);
                visual.gameObject.AddComponent<MeshFilter>().sharedMesh =
                    SaveAsset(mesh, $"{outfit.name}-{name}-{anchor.childCount}.asset");
                EditorUtility.SetDirty(visual.GetComponent<MeshFilter>().sharedMesh);
                visual.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
            }

            static Mesh Ring(Vector3 center, Vector2 radius, float thickness, bool vertical, float height = 1, float backRise = 0)
            {
                const int rows = 32, sides = 10;
                var vertices = new Vector3[(rows + 1) * (sides + 1)];
                var uv = new Vector2[vertices.Length];
                var triangles = new int[rows * sides * 6];
                for (int row = 0; row <= rows; row++)
                {
                    float around = row * Mathf.PI * 2 / rows;
                    for (int side = 0; side <= sides; side++)
                    {
                        float tube = side * Mathf.PI * 2 / sides;
                        float x = Mathf.Cos(around) * (radius.x + thickness * Mathf.Cos(tube));
                        float y = Mathf.Sin(around) * (radius.y + thickness * Mathf.Cos(tube));
                        float z = thickness * Mathf.Sin(tube);
                        int index = row * (sides + 1) + side;
                        vertices[index] = center + (vertical ? new Vector3(x, y, z) :
                            new Vector3(x, z * height + Mathf.Max(0, -Mathf.Sin(around)) * backRise, y));
                        uv[index] = new Vector2((float)row / rows, (float)side / sides);
                        if (row == rows || side == sides) continue;
                        int next = index + sides + 1;
                        int pair = (row * sides + side) * 6;
                        triangles[pair] = index; triangles[pair + 1] = next; triangles[pair + 2] = index + 1;
                        triangles[pair + 3] = index + 1; triangles[pair + 4] = next; triangles[pair + 5] = next + 1;
                    }
                }
                if (!vertical) System.Array.Reverse(triangles);
                return MeshOf(vertices, uv, triangles);
            }

            static Mesh Ribbon(Vector3[] path, Vector3 width)
            {
                var points = new Vector3[path.Length * 2];
                var uv = new Vector2[points.Length];
                var triangles = new int[(path.Length - 1) * 6];
                for (int i = 0; i < path.Length; i++)
                {
                    int p = i * 2;
                    points[p] = path[i] - width * .5f;
                    points[p + 1] = path[i] + width * .5f;
                    uv[p] = new Vector2(0, i * .35f);
                    uv[p + 1] = new Vector2(1, i * .35f);
                    if (i == path.Length - 1) break;
                    int t = i * 6;
                    triangles[t] = p; triangles[t + 1] = p + 1; triangles[t + 2] = p + 2;
                    triangles[t + 3] = p + 1; triangles[t + 4] = p + 3; triangles[t + 5] = p + 2;
                }
                return MeshOf(points, uv, triangles);
            }

            static Mesh MeshOf(Vector3[] points, Vector2[] uv, int[] indices)
            {
                var mesh = new Mesh { vertices = points, uv = uv, triangles = indices };
                mesh.RecalculateNormals();
                return mesh;
            }

            static Mesh Band(BodySurface surface, float centerZ, System.Func<float, float> bottom,
                System.Func<float, float> top, float lift, float wave = 0, bool ribs = false)
            {
                const int segments = 72;
                int rows = ribs ? 9 : 4;
                var vertices = new Vector3[(segments + 1) * rows];
                var uv = new Vector2[vertices.Length];
                var triangles = new List<int>();
                for (int i = 0; i <= segments; i++)
                {
                    float angle = 2 * Mathf.PI * i / segments;
                    Vector3 radial = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                    float front = Mathf.Max(0, radial.z);
                    for (int row = 0; row < rows; row++)
                    {
                        float t = row / (float)(rows - 1);
                        float y = Mathf.Lerp(bottom(front), top(front), t) + wave * Mathf.Sin(angle - .4f);
                        float rib = ribs ? .0018f * Mathf.Cos(angle * 24f) + .003f * Mathf.Sin(t * 3 * Mathf.PI) : 0;
                        Vector3 pivot = new Vector3(0, y, centerZ);
                        int vertex = i * rows + row;
                        vertices[vertex] = surface.Project(pivot + radial * 2, -radial,
                            lift + rib + Mathf.Sin(t * Mathf.PI) * .007f, pivot + radial * .19f);
                        uv[vertex] = new Vector2(i / (float)segments, t);
                        if (i == segments || row == rows - 1) continue;
                        int next = vertex + rows;
                        triangles.Add(vertex); triangles.Add(next); triangles.Add(vertex + 1);
                        triangles.Add(vertex + 1); triangles.Add(next); triangles.Add(next + 1);
                    }
                }
                return MeshOf(vertices, uv, triangles.ToArray());
            }

            static Mesh FrontRibbon(BodySurface surface, Vector2[] path, float width, float lift, float fallback)
            {
                var vertices = new Vector3[path.Length * 2];
                for (int i = 0; i < path.Length; i++)
                    for (int edge = 0; edge < 2; edge++)
                    {
                        float x = path[i].x + (edge - .5f) * width;
                        vertices[i * 2 + edge] = new Vector3(x, path[i].y, surface.Front(x, path[i].y, fallback) + lift);
                    }
                return RibbonEdges(vertices);
            }

            static void AddBuckle(Transform outfit, Transform anchor, Material brass, Vector3 center, Quaternion turn)
            {
                foreach (float x in new[] { -.028f, .028f })
                    Solid(outfit, anchor, "Buckle side", PrimitiveType.Cube, center + turn * new Vector3(x, 0, 0),
                        new Vector3(.008f, .057f, .011f), turn, brass);
                foreach (float y in new[] { -.026f, .026f })
                    Solid(outfit, anchor, "Buckle bar", PrimitiveType.Cube, center + turn * new Vector3(0, y, 0),
                        new Vector3(.060f, .008f, .011f), turn, brass);
                Solid(outfit, anchor, "Buckle pin", PrimitiveType.Cube, center + turn * new Vector3(0, 0, .006f),
                    new Vector3(.055f, .005f, .008f), turn, brass);
            }

            static void AddScarfTail(Transform outfit, Transform torso, Material cloth, Material thread,
                Vector3 root, float length, float rise, float width)
            {
                const int rows = 29, columns = 17;
                var vertices = new Vector3[rows * columns];
                var uv = new Vector2[vertices.Length];
                var triangles = new List<int>();
                for (int row = 0; row < rows; row++)
                {
                    float t = row / (float)(rows - 1);
                    for (int column = 0; column < columns; column++)
                    {
                        float across = column / (float)(columns - 1) - .5f;
                        int i = row * columns + column;
                        vertices[i] = ScarfTailPoint(root, length, rise, width, t, across);
                        uv[i] = new Vector2(t, across + .5f);
                        if (row == rows - 1 || column == columns - 1) continue;
                        triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + columns);
                        triangles.Add(i + 1); triangles.Add(i + columns + 1); triangles.Add(i + columns);
                    }
                }
                AddMesh(outfit, torso, "Woven scarf tail", MeshOf(vertices, uv, triangles.ToArray()), cloth);
                for (int i = 0; i < 10; i++)
                {
                    float across = Mathf.Lerp(-.45f, .45f, i / 9f);
                    Vector3 start = ScarfTailPoint(root, length, rise, width, .991f, across);
                    float tip = .030f + Mathf.Sin(i * 1.9f) * .006f;
                    AddMesh(outfit, torso, "Scarf tassel", Ribbon(new[] {
                        start, start + new Vector3(tip * .56f, across * .018f - .006f, -.005f),
                        start + new Vector3(tip, across * .032f - .017f, -.012f)
                    }, Vector3.up * .0045f), i % 3 == 0 ? thread : cloth);
                }
            }

            static Vector3 ScarfTailPoint(Vector3 root, float length, float rise, float width, float t, float across)
            {
                float fan = width * Mathf.Lerp(.24f, 1f, Mathf.SmoothStep(0, 1, t * 1.28f));
                float wave = Mathf.Sin(t * 5.4f - .7f);
                return root + new Vector3(length * t + across * .030f * t + Mathf.Cos(across * 10f) * .009f * t * t,
                    t * rise + wave * .033f * t + across * fan,
                    -.123f * t + across * fan * wave * .32f +
                    Mathf.Cos(across * 8f + t * 2f) * .004f * Mathf.Sin(t * Mathf.PI * .78f));
            }

            static Mesh RibbonEdges(Vector3[] vertices)
            {
                var uv = new Vector2[vertices.Length];
                var triangles = new List<int>();
                for (int i = 0; i < vertices.Length; i += 2)
                {
                    uv[i] = new Vector2(0, i * .17f);
                    uv[i + 1] = new Vector2(1, i * .17f);
                    if (i == vertices.Length - 2) break;
                    triangles.Add(i); triangles.Add(i + 1); triangles.Add(i + 2);
                    triangles.Add(i + 1); triangles.Add(i + 3); triangles.Add(i + 2);
                }
                return MeshOf(vertices, uv, triangles.ToArray());
            }

            sealed class BodySurface
            {
                public Vector3[] Points { get; }
                readonly int[] triangles;

                public BodySurface(Vector3[] points, int[] triangles)
                {
                    Points = points;
                    this.triangles = triangles;
                }

                public void Rescale(float scale)
                {
                    for (int i = 0; i < Points.Length; i++) Points[i] *= scale;
                }

                public float Front(float x, float y, float fallback) =>
                    Project(new Vector3(x, y, 2), Vector3.back, 0, new Vector3(x, y, fallback)).z;

                public Vector3 Project(Vector3 origin, Vector3 direction, float lift, Vector3 fallback)
                {
                    float closest = float.PositiveInfinity;
                    for (int i = 0; i < triangles.Length; i += 3)
                    {
                        Vector3 a = Points[triangles[i]], b = Points[triangles[i + 1]], c = Points[triangles[i + 2]];
                        if (origin.y < Mathf.Min(a.y, Mathf.Min(b.y, c.y))
                            || origin.y > Mathf.Max(a.y, Mathf.Max(b.y, c.y))) continue;
                        Vector3 first = b - a, second = c - a;
                        Vector3 perpendicular = Vector3.Cross(direction, second);
                        float determinant = Vector3.Dot(first, perpendicular);
                        if (Mathf.Abs(determinant) < .0000001f) continue;
                        float inverse = 1 / determinant;
                        Vector3 offset = origin - a;
                        float u = Vector3.Dot(offset, perpendicular) * inverse;
                        if (u < 0 || u > 1) continue;
                        Vector3 edge = Vector3.Cross(offset, first);
                        float v = Vector3.Dot(direction, edge) * inverse;
                        if (v < 0 || u + v > 1) continue;
                        float distance = Vector3.Dot(second, edge) * inverse;
                        if (distance > 0 && distance < closest) closest = distance;
                    }
                    return float.IsPositiveInfinity(closest) ? fallback - direction * lift :
                        origin + direction * (closest - lift);
                }
            }

            static BodySurface BoundSurface(Transform actor)
            {
                var skin = actor.GetComponentInChildren<SkinnedMeshRenderer>();
                var mesh = skin.sharedMesh;
                Matrix4x4[] bindPoses = mesh.bindposes;
                Transform[] bones = skin.bones;
                var toActor = new Matrix4x4[bones.Length];
                for (int i = 0; i < bones.Length; i++)
                    toActor[i] = actor.worldToLocalMatrix * bones[i].localToWorldMatrix * bindPoses[i];

                var vertices = mesh.vertices;
                var weights = mesh.boneWeights;
                for (int i = 0; i < vertices.Length; i++)
                {
                    BoneWeight weight = weights[i];
                    Vector3 point = vertices[i];
                    vertices[i] = toActor[weight.boneIndex0].MultiplyPoint3x4(point) * weight.weight0 +
                        toActor[weight.boneIndex1].MultiplyPoint3x4(point) * weight.weight1 +
                        toActor[weight.boneIndex2].MultiplyPoint3x4(point) * weight.weight2 +
                        toActor[weight.boneIndex3].MultiplyPoint3x4(point) * weight.weight3;
                }
                return new BodySurface(vertices, mesh.triangles);
            }

            static BodySurface RestSurface(Transform actor)
            {
                var skin = actor.GetComponentInChildren<SkinnedMeshRenderer>();
                var baked = new Mesh();
                skin.BakeMesh(baked);
                var points = System.Array.ConvertAll(baked.vertices,
                    point => actor.InverseTransformPoint(skin.transform.TransformPoint(point)));
                var surface = new BodySurface(points, baked.triangles);
                UnityEngine.Object.DestroyImmediate(baked);
                return surface;
            }

            static Bounds Slice(Vector3[] points, float lower, float upper, float halfWidth)
            {
                var bounds = new Bounds();
                bool first = true;
                foreach (Vector3 point in points)
                {
                    if (point.y < lower || point.y > upper || Mathf.Abs(point.x) > halfWidth || point.z < -.26f) continue;
                    if (first) bounds = new Bounds(point, Vector3.zero);
                    else bounds.Encapsulate(point);
                    first = false;
                }
                if (first) throw new System.InvalidOperationException($"No character surface in outfit slice {lower:F2}–{upper:F2}.");
                return bounds;
            }
        }
    }
}
