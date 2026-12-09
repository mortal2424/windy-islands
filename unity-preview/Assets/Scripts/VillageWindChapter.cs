using UnityEngine;

namespace WindyIslands.Preview
{
    public sealed partial class VillageAdventure
    {
        // The three stops follow the walk from the village entrance to the lighthouse.
        static readonly Vector3[] KnotSites = {
            new Vector3(0, 1.3f, -6), new Vector3(12, 2f, 8), new Vector3(1, 1.7f, 22)
        };
        static readonly string[] KnotHints = {
            "Вход в деревню", "Поток у мельницы", "Мост к маяку"
        };
        Transform squall, windKnot, pulseWave, squallWave;
        float warningTime;
        bool gustHit;
        Transform[] ravenWings = new Transform[2];
        Transform[] flightHoops = new Transform[3];
        int knotsFreed, hoopMask;
        float pulseAt = -10f;
        static readonly Color Storm = new Color32(50, 48, 85, 255);
        static readonly Color Amber = new Color32(255, 183, 61, 255);
        static readonly Color Breeze = new Color32(91, 224, 221, 255);

        static Transform WindShape(Transform parent, string name, PrimitiveType type, Vector3 at, Vector3 size, Color color)
        {
            var piece = GameObject.CreatePrimitive(type);
            var collider = piece.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            piece.name = name;
            piece.transform.SetParent(parent, false);
            piece.transform.localPosition = at;
            piece.transform.localScale = size;
            var props = new MaterialPropertyBlock();
            props.SetColor("_Color", color);
            props.SetColor("_BaseColor", color);
            piece.GetComponent<Renderer>().SetPropertyBlock(props);
            return piece.transform;
        }

        static Transform WindRing(string name, float radius, Color color)
        {
            var root = WindShape(null, name, PrimitiveType.Cube, Vector3.zero, Vector3.one, color);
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
            filter.sharedMesh = mesh;
            return root;
        }

        void CreateWindChapter()
        {
            knotsFreed = Mathf.Clamp(PlayerPrefs.GetInt(SavePrefix + "WindKnots"), 0, KnotSites.Length);
            hoopMask = PlayerPrefs.GetInt(SavePrefix + "FlightHoops") & 7;
            windKnot = WindRing("Узел шквала", .64f, Breeze);
            squall = new GameObject("Шквал · хранитель ветров").transform;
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
                WindShape(joint, "Крыло", PrimitiveType.Sphere, Vector3.right * side * .34f, new Vector3(.88f,.13f,.52f), Storm);
            }
            pulseWave = WindRing("Порыв", 1, Breeze);
            pulseWave.rotation = Quaternion.Euler(90, 0, 0);
            pulseWave.gameObject.SetActive(false);
            for (int i = 0; i < flightHoops.Length; i++)
            {
                flightHoops[i] = WindRing("Воздушная почта " + (i + 1), 1.15f, Amber);
                flightHoops[i].position = new Vector3(-2 + i * 2, 2.6f + i * .65f, -9 + i * 4);
                flightHoops[i].gameObject.SetActive((hoopMask & (1 << i)) == 0);
            }
            squallWave = WindRing("Вихрь Шквала", 1, Amber);
            squallWave.rotation = Quaternion.Euler(90, 0, 0);
            PositionKnot();
        }

        void PositionKnot()
        {
            bool active = knotsFreed < KnotSites.Length;
            warningTime = 0;
            squallWave.gameObject.SetActive(false);
            squall.gameObject.SetActive(active);
            windKnot.gameObject.SetActive(active);
            if (!active) return;
            windKnot.position = KnotSites[knotsFreed];
            squall.position = windKnot.position + Vector3.up;
        }

        string ChapterGoal(string lighthouseGoal)
        {
            if (knotsFreed >= KnotSites.Length) return lighthouseGoal;
            int meters = Mathf.RoundToInt(Vector3.Distance(Leader.position, windKnot.position));
            return $"{KnotHints[knotsFreed]} · {meters} м · узел {knotsFreed + 1}/3";
        }

        void UpdateRavenGust()
        {
            Vector3 away = Vector3.ProjectOnPlane(Leader.position - windKnot.position, Vector3.up);
            if (away.sqrMagnitude > 36f)
            {
                warningTime = 0;
                squallWave.gameObject.SetActive(false);
                return;
            }
            warningTime = Mathf.Repeat(warningTime + Mathf.Min(Time.deltaTime, .05f), 3.8f);
            if (warningTime < 1.8f)
            {
                gustHit = false;
                squallWave.gameObject.SetActive(false);
                return;
            }
            float radius = Mathf.Lerp(.4f, 4.8f, (warningTime - 1.8f) / 2f);
            squallWave.gameObject.SetActive(true);
            squallWave.position = new Vector3(windKnot.position.x, windKnot.position.y - .95f, windKnot.position.z);
            squallWave.localScale = new Vector3(radius, radius, 1);
            if (!gustHit && Mathf.Abs(away.magnitude - radius) < .4f &&
                Mathf.Abs(Leader.position.y - squallWave.position.y) < .8f)
            {
                gustHit = true;
                controller.Move(away.normalized * .8f);
                Leader.position = transform.position;
                ShowNotice("Перепрыгни золотую волну Шквала!");
            }
        }

        void UpdateWindChapter()
        {
            if (squall.gameObject.activeSelf)
            {
                UpdateRavenGust();
                windKnot.Rotate(0, 65f * Time.deltaTime, 0, Space.World);
                squall.position = windKnot.position + Vector3.up * (1.15f + .18f * Mathf.Sin(travelTime * 3));
                var toward = Vector3.ProjectOnPlane(Leader.position - squall.position, Vector3.up);
                if (toward.sqrMagnitude > .01f) squall.rotation = Quaternion.LookRotation(toward);
                for (int i = 0; i < 2; i++)
                    ravenWings[i].localRotation = Quaternion.Euler(0, 0, (2 * i - 1) * 24f * Mathf.Sin(travelTime * 8));
            }
            if (pulseRequested && travelTime - pulseAt >= .65f)
            {
                pulseAt = travelTime;
                pulseWave.position = Leader.position + Vector3.up * .75f;
                pulseWave.gameObject.SetActive(true);
                if (windKnot.gameObject.activeSelf && Vector3.Distance(windKnot.position, pulseWave.position) <= 3.2f)
                {
                    knotsFreed++;
                    PlayerPrefs.SetInt(SavePrefix + "WindKnots", knotsFreed);
                    PlayerPrefs.Save();
                    PositionKnot();
                    if (reward) reward.Play();
                    ShowNotice(knotsFreed == 3 ? "Шквал отпустил ветер к маяку!" : "Узел распался! Следом за Шквалом!");
                }
            }
            pulseRequested = false;
            float age = (travelTime - pulseAt) / .38f;
            if (pulseWave.gameObject.activeSelf)
            {
                if (age >= 1) pulseWave.gameObject.SetActive(false);
                else pulseWave.localScale = Vector3.one * Mathf.Lerp(.2f, 3.2f, age);
            }
            if (!gliding) return;
            for (int i = 0; i < flightHoops.Length; i++)
            {
                Transform hoop = flightHoops[i];
                if (!hoop.gameObject.activeSelf) continue;
                Vector3 local = hoop.InverseTransformPoint(Leader.position + Vector3.up * .75f);
                if (Mathf.Abs(local.z) > .35f || local.x * local.x + local.y * local.y > 1.15f * 1.15f) continue;
                hoop.gameObject.SetActive(false);
                hoopMask |= 1 << i;
                PlayerPrefs.SetInt(SavePrefix + "FlightHoops", hoopMask);
                PlayerPrefs.Save();
                if (reward) reward.Play();
                ShowNotice(hoopMask == 7 ? "Воздушная почта доставлена!" : "Письмо подхвачено!");
            }
        }
    }
}
