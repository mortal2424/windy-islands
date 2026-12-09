using UnityEngine;

namespace WindyIslands.Preview
{
    public static partial class BuildPreview
    {
        static Material ChapterMaterial(string name, Color32 tint)
        {
            var surface = new Material(Shader.Find("Windy Islands/Preview Surface"));
            surface.SetColor("_BaseColor", tint);
            return SaveAsset(surface, "Chapter " + name + ".mat");
        }

        static void BuildChapterArt(VillageAdventure adventure)
        {
            var Storm = ChapterMaterial("storm", new Color32(50,48,85,255));
            var Amber = ChapterMaterial("amber", new Color32(255,183,61,255));
            var Breeze = ChapterMaterial("breeze", new Color32(91,224,221,255));
            var ravenWings = new Transform[2];
            var flightHoops = new Transform[3];
            var windKnot = WindShape(null, "Узел шквала", PrimitiveType.Cube, Vector3.zero, Vector3.one, Breeze);
            // Two tapering ribbons twist around the trapped current beneath the raven.
            const int steps = 28;
            var vertices = new Vector3[(steps + 1) * 4];
            var faces = new int[steps * 12];
            for (int strand = 0; strand < 2; strand++)
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float angle = 2.5f * Mathf.PI * t + strand * Mathf.PI;
                float envelope = Mathf.Sin(Mathf.PI * t);
                var radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                Vector3 center = radial * (.08f + .30f * envelope) + Vector3.up * (t - .5f);
                int v = 2 * (strand * (steps + 1) + i);
                vertices[v] = center;
                vertices[v + 1] = center + Vector3.up * (.015f + .115f * envelope);
                if (i == steps) continue;
                int k = 6 * (strand * steps + i);
                faces[k] = v; faces[k + 1] = v + 1; faces[k + 2] = v + 2;
                faces[k + 3] = v + 1; faces[k + 4] = v + 3; faces[k + 5] = v + 2;
            }
            var current = new Mesh { name = "Ленты ветра", vertices = vertices, triangles = faces };
            current.RecalculateNormals();
            windKnot.GetComponent<MeshFilter>().sharedMesh = SaveAsset(current, "Chapter ribbons.asset");
            var squall = new GameObject("Шквал · хранитель ветров").transform;
            WindShape(squall, "Перья", PrimitiveType.Sphere, Vector3.zero, new Vector3(.64f,.67f,.95f), Storm);
            WindShape(squall, "Голова", PrimitiveType.Sphere, new Vector3(0,.35f,.28f), Vector3.one * .54f, Storm);
            WindShape(squall, "Клюв", PrimitiveType.Sphere, new Vector3(0,.29f,.56f), new Vector3(.21f,.15f,.35f), Amber);
            for (int i = 0; i < 2; i++)
            {
                int side = 2 * i - 1;
                WindShape(squall, "Глаз", PrimitiveType.Sphere, new Vector3(side * .18f,.41f,.44f), Vector3.one * .095f, Amber);
                var joint = new GameObject("Плечо").transform;
                joint.SetParent(squall, false);
                joint.localPosition = Vector3.right * side * .24f;
                ravenWings[i] = joint;
                for (int feather = 0; feather < 3; feather++)
                {
                    var tip = WindShape(joint, "Маховое перо", PrimitiveType.Sphere,
                        new Vector3(side * (.61f + .035f * feather), -.018f, -.20f + .12f * feather),
                        new Vector3(.44f, .067f, .15f), Storm);
                    tip.localRotation = Quaternion.Euler(0, side * (22 - 8 * feather), 0);
                }
                WindShape(joint, "Крыло", PrimitiveType.Sphere, Vector3.right * side * .34f, new Vector3(.88f,.13f,.52f), Storm);
            }
            var pulseWave = WindRing("Порыв", 1, Breeze);
            pulseWave.rotation = Quaternion.Euler(90, 0, 0);
            pulseWave.gameObject.SetActive(false);
            for (int i = 0; i < flightHoops.Length; i++)
            {
                flightHoops[i] = WindRing("Воздушная почта " + (i + 1), 1.15f, Amber);
                flightHoops[i].position = new Vector3(-12f, 2.6f + i * .65f, -3f + i * 4f);

            }
            var squallWave = WindRing("Вихрь Шквала", 1, Amber);
            squallWave.rotation = Quaternion.Euler(90, 0, 0);
            adventure.BindChapterArt(squall, windKnot, pulseWave, squallWave, ravenWings, flightHoops);
        }

        static Transform WindShape(Transform parent, string name, PrimitiveType type, Vector3 at, Vector3 size, Material material)
        {
            var piece = GameObject.CreatePrimitive(type);
            var collider = piece.GetComponent<Collider>();
            Object.DestroyImmediate(collider);
            piece.name = name;
            piece.transform.SetParent(parent, false);
            piece.transform.localPosition = at;
            piece.transform.localScale = size;
            piece.GetComponent<Renderer>().sharedMaterial = material;
            return piece.transform;
        }

        static Transform WindRing(string name, float radius, Material material)
        {
            var root = WindShape(null, name, PrimitiveType.Cube, Vector3.zero, Vector3.one, material);
            var filter = root.GetComponent<MeshFilter>();
            const int sides = 28;
            var pieces = new CombineInstance[sides];
            for (int i = 0; i < sides; i++)
            {
                float angle = i * 2f * Mathf.PI / sides;
                Vector3 at = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * radius;
                Vector3 size = new Vector3(.085f, 2f * radius * Mathf.Tan(Mathf.PI / sides), .085f);
                pieces[i].mesh = filter.sharedMesh;
                pieces[i].transform = Matrix4x4.TRS(at, Quaternion.Euler(0, 0, angle * Mathf.Rad2Deg), size);
            }
            var mesh = new Mesh { name = name };
            mesh.CombineMeshes(pieces);
            filter.sharedMesh = SaveAsset(mesh, "Chapter " + name + ".asset");
            return root;
        }

    }
}
