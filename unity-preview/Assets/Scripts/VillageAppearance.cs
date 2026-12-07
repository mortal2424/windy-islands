using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace WindyIslands.Preview
{
    public sealed partial class VillageAdventure
    {
        const int CostumesPerAnimal = 3;
        static readonly string[] CostumeNames = { "Авиатор", "Дождевик", "Космонавт", "Без костюма" };
        static readonly string[] Joints = { "ArmL", "ArmR", "FootL", "FootR", "Face", "Tail" };
        readonly Transform[,] rig = new Transform[2, 6];
        readonly int[] costume = new int[2];
        int dressing;
        float companionPace;
        float cameraSpeed;
        bool wardrobeOpen;
        Light portraitLight;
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
                    if (current != null && current.version_code > 3 &&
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
                SelectOutfit(species, Mathf.Clamp(PlayerPrefs.GetInt(SavePrefix + "Costume" + species, species == 1 ? 3 : 0), 0, CostumeNames.Length - 1));
            }
            music.volume = PlayerPrefs.GetFloat(SavePrefix + "Music", 0.65f);
            reward.volume = PlayerPrefs.GetFloat(SavePrefix + "Effects", 0.75f);
            portraitLight = new GameObject("Wardrobe soft light").AddComponent<Light>();
            portraitLight.type = LightType.Point;
            portraitLight.color = new Color(1f, 0.88f, 0.73f);
            portraitLight.intensity = 2.4f;
            portraitLight.range = 4.5f;
            portraitLight.enabled = false;
            cameraSpeed = PlayerPrefs.GetFloat(SavePrefix + "Camera", 1f);
            ApplyShadows(PlayerPrefs.GetInt(SavePrefix + "Shadows", 1) != 0);
        }

        void SelectOutfit(int species, int style)
        {
            costume[species] = style;
            for (int index = 0; index < CostumesPerAnimal; index++)
                outfits[species * CostumesPerAnimal + index].gameObject.SetActive(index == style);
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
            settingsOpen = false;
            menuSlot = 0;
            priorDirection = Vector2Int.zero;
            if (!paused)
                wardrobeOpen = false;
            portraitLight.enabled = false;
            stick = Vector2.zero;
            moveFinger = lookFinger = -1;
            if (!paused)
                PlaceCamera(1f);
        }

        void FrameOutfit()
        {
            Transform animal = animals[dressing];
            Vector3 pivot = animal.position + Vector3.up * 0.7f;
            Vector3 offset = animal.rotation * new Vector3(0.84f, 0.34f, 2.35f);
            followCamera.transform.position = Vector3.Lerp(followCamera.transform.position, pivot + offset, Time.deltaTime * 9f);
            followCamera.transform.LookAt(pivot);
            portraitLight.transform.position = pivot + animal.rotation * new Vector3(-0.55f, 0.9f, 1.7f);
            portraitLight.enabled = true;
        }

        void OnDisable()
        {
            if (portraitLight) Destroy(portraitLight.gameObject);
        }

        static void ApplyShadows(bool enabled)
        {
            if (RenderSettings.sun)
                RenderSettings.sun.shadows = enabled ? LightShadows.Soft : LightShadows.None;
        }
    }
}
