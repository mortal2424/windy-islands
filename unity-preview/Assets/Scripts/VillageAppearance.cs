using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace WindyIslands.Preview
{
    public sealed partial class VillageAdventure
    {
        static readonly string[] CostumeNames = { "Авиатор", "Дождевик", "Космонавт" };
        static readonly string[] Joints = { "ArmL", "ArmR", "FootL", "FootR", "Face", "Tail" };
        readonly Transform[,] rig = new Transform[2, 6];
        readonly int[] costume = new int[2];
        int dressing;
        float companionPace;
        float cameraSpeed;
        bool wardrobeOpen;
        bool checkingUpdate;
        string updateLabel = "Обновления";
        const string Distribution = "https://raw.githubusercontent.com/mortal2424/windy-islands/refs/heads/codex/apk-unity-preview/";
        const string ApkFilename = "windy-islands-unity-preview.apk";

        [System.Serializable]
        sealed class PublishedVersion
        {
            public int version_code;
            public string version;
        }

        PublishedVersion update;

        IEnumerator CheckUnityUpdate()
        {
            checkingUpdate = true;
            updateLabel = "Проверяю…";
            using var request = UnityWebRequest.Get(Distribution + "latest.json");
            request.timeout = 8;
            yield return request.SendWebRequest();
            update = null;
            updateLabel = "Проверить снова";
            if (request.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    var current = JsonUtility.FromJson<PublishedVersion>(request.downloadHandler.text);
                    if (current != null && current.version_code > 2 &&
                        System.Version.TryParse(current.version, out _))
                    {
                        update = current;
                        updateLabel = "Скачать " + current.version;
                    }
                    else updateLabel = "Обновлений нет";
                }
                catch (System.ArgumentException)
                {
                    updateLabel = "Ошибка проверки";
                }
            }
            checkingUpdate = false;
        }

        void LoadAppearanceAndSettings()
        {
            for (int species = 0; species < animals.Length; species++)
            {
                for (int joint = 0; joint < Joints.Length; joint++)
                    rig[species, joint] = animals[species].Find(Joints[joint]);
                SelectOutfit(species, Mathf.Clamp(PlayerPrefs.GetInt(SavePrefix + "Costume" + species, species), 0, 2));
            }
            music.volume = PlayerPrefs.GetFloat(SavePrefix + "Music", 0.65f);
            reward.volume = PlayerPrefs.GetFloat(SavePrefix + "Effects", 0.75f);
            cameraSpeed = PlayerPrefs.GetFloat(SavePrefix + "Camera", 1f);
            ApplyShadows(PlayerPrefs.GetInt(SavePrefix + "Shadows", 1) != 0);
        }

        void SelectOutfit(int species, int style)
        {
            costume[species] = style;
            for (int index = 0; index < CostumeNames.Length; index++)
                outfits[species * CostumeNames.Length + index].gameObject.SetActive(index == style);
        }

        void AnimateAnimals()
        {
            float leaderPace = new Vector2(velocity.x, velocity.z).magnitude;
            Pose(leader, travelTime, leaderPace, gliding);
            Pose(1 - leader, travelTime - 0.46f, companionPace, delayedStep.Gliding);
        }

        void Pose(int species, float time, float pace, bool flying)
        {
            float speed = Mathf.Clamp01(pace / 4.7f);
            float stride = Mathf.Sin(time * 11.5f) * speed;
            rig[species, 0].localRotation = Quaternion.Euler(flying ? -58 : -stride * 26, 0, 0);
            rig[species, 1].localRotation = Quaternion.Euler(flying ? -58 : stride * 26, 0, 0);
            rig[species, 2].localRotation = Quaternion.Euler(flying ? -13 : stride * 36, 0, 0);
            rig[species, 3].localRotation = Quaternion.Euler(flying ? -13 : -stride * 36, 0, 0);
            rig[species, 4].localRotation = Quaternion.Euler(Mathf.Sin(time * 0.89f) * 1.8f, Mathf.Sin(time * 1.7f) * 3.8f, 0);
            if (rig[species, 5])
                rig[species, 5].localRotation = Quaternion.Euler(0, Mathf.Sin(time * (2.8f + speed * 1.8f)) * (6f + 9f * speed), 0);
        }

        void SetPaused(bool value)
        {
            paused = value;
            if (!paused)
                wardrobeOpen = false;
            stick = Vector2.zero;
            moveFinger = lookFinger = -1;
            if (!paused)
                PlaceCamera(1f);
        }

        void FrameOutfit()
        {
            Transform animal = animals[dressing];
            Vector3 pivot = animal.position + Vector3.up * 0.7f;
            Vector3 offset = animal.rotation * new Vector3(0.7f, 0.54f, 2.6f);
            followCamera.transform.position = Vector3.Lerp(followCamera.transform.position, pivot + offset, Time.deltaTime * 9f);
            followCamera.transform.LookAt(pivot);
        }

        void DrawPause(float width)
        {
            float x = wardrobeOpen ? 30f : width / 2 - 185f;
            var window = new Rect(x, 105, 370, 492);
            GUILayout.BeginArea(window, GUI.skin.box);
            if (wardrobeOpen)
            {
                GUILayout.Label("Гардероб", hud);
                if (GUILayout.Button(dressing == 0 ? "Енот" : "Капибара", button, GUILayout.Height(52)))
                    dressing = 1 - dressing;
                for (int style = 0; style < CostumeNames.Length; style++)
                {
                    if (!GUILayout.Button((costume[dressing] == style ? "✓  " : "") + CostumeNames[style],
                        button, GUILayout.Height(52)))
                        continue;
                    SelectOutfit(dressing, style);
                    PlayerPrefs.SetInt(SavePrefix + "Costume" + dressing, style);
                    PlayerPrefs.Save();
                }
                if (GUILayout.Button("Назад", button, GUILayout.Height(52)))
                    wardrobeOpen = false;
            }
            else
            {
                GUILayout.Label("Пауза", hud);
                music.volume = Setting("Музыка", "Music", music.volume, 0f, 1f);
                reward.volume = Setting("Эффекты", "Effects", reward.volume, 0f, 1f);
                cameraSpeed = Setting("Камера", "Camera", cameraSpeed, 0.4f, 1.8f);
                bool shadows = PlayerPrefs.GetInt(SavePrefix + "Shadows", 1) != 0;
                bool requested = GUILayout.Toggle(shadows, "Тени", button, GUILayout.Height(40));
                if (requested != shadows)
                {
                    ApplyShadows(requested);
                    PlayerPrefs.SetInt(SavePrefix + "Shadows", requested ? 1 : 0);
                    PlayerPrefs.Save();
                }
                if (GUILayout.Button("Гардероб", button, GUILayout.Height(50)))
                {
                    dressing = leader;
                    wardrobeOpen = true;
                }
                if (GUILayout.Button(updateLabel, button, GUILayout.Height(42)) && !checkingUpdate)
                {
                    if (update != null) Application.OpenURL(Distribution + ApkFilename);
                    else StartCoroutine(CheckUnityUpdate());
                }
                if (GUILayout.Button("Продолжить", button, GUILayout.Height(50)))
                    SetPaused(false);
            }
            GUILayout.EndArea();
        }

        float Setting(string label, string key, float value, float min, float max)
        {
            GUILayout.Label(label, hud);
            float next = GUILayout.HorizontalSlider(value, min, max, GUILayout.Height(24));
            if (Mathf.Abs(value - next) > 0.002f)
            {
                PlayerPrefs.SetFloat(SavePrefix + key, next);
                PlayerPrefs.Save();
            }
            return next;
        }

        static void ApplyShadows(bool enabled)
        {
            if (RenderSettings.sun)
                RenderSettings.sun.shadows = enabled ? LightShadows.Soft : LightShadows.None;
        }
    }
}
