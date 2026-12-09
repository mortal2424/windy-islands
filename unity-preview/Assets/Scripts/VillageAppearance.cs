using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace WindyIslands.Preview
{
    public sealed partial class VillageAdventure
    {
        public const string ReleaseVersion = "1.1.1";
        public const int BuildVersionCode = 25;
        static readonly string[] CoverCostumeNames = { "Авиатор", "Жёлтый дождевик" };
        readonly int[] costume = new int[2];
        int dressing;
        const string CameraZoomKey = "CameraZoom";
        float cameraSpeed;
        float cameraZoom;
        bool wardrobeOpen;
        Light portraitLight;
        TextMesh[] venueSigns;
        float playFieldOfView;
        bool checkingUpdate;
        string updateLabel = "Обновления";
        const string UpdateFeed = "https://raw.githubusercontent.com/mortal2424/windy-islands/main/updates/android.json";
        const string Releases = "https://github.com/mortal2424/windy-islands/releases/download/";
        string updateDownloadUrl;

        [System.Serializable]
        sealed class PublishedVersion
        {
            public int version_code;
            public string version;
        }

        IEnumerator CheckUnityUpdate()
        {
            checkingUpdate = true;
            updateLabel = "Проверяю…";
            using var request = UnityWebRequest.Get(UpdateFeed);
            request.SetRequestHeader("Cache-Control", "no-cache");
            request.timeout = 12;
            yield return request.SendWebRequest();

            checkingUpdate = false;
            updateDownloadUrl = null;
            if (request.result != UnityWebRequest.Result.Success)
            {
                updateLabel = "Проверить снова";
                Debug.Log($"Vetryata update: unable to read feed ({request.responseCode}, {request.error}).");
                yield break;
            }

            PublishedVersion current;
            try
            {
                current = JsonUtility.FromJson<PublishedVersion>(request.downloadHandler.text);
            }
            catch (System.ArgumentException)
            {
                current = null;
            }
            if (current == null || current.version_code <= 0 ||
                !System.Version.TryParse(current.version, out var version) || version.Build < 0 ||
                version.Revision >= 0 || current.version != version.ToString(3))
            {
                updateLabel = "Проверить снова";
                Debug.LogWarning("Vetryata update: invalid version in release feed.");
                yield break;
            }

            if (current.version_code > BuildVersionCode)
            {
                updateDownloadUrl = $"{Releases}v{current.version}/vetryata.apk";
                updateLabel = "Скачать " + current.version;
            }
            else updateLabel = "Обновлений нет";
            Debug.Log($"Vetryata update: installed {BuildVersionCode}, available {current.version_code} ({current.version}).");
        }

        void LoadAppearanceAndSettings()
        {
            if (HasCostumes)
                for (int species = 0; species < animals.Length; species++)
                    SelectOutfit(species, Mathf.Clamp(PlayerPrefs.GetInt(SavePrefix + "CoverCostume" + species, 0), 0, 1));
            music.volume = PlayerPrefs.GetFloat(SavePrefix + "Music", 0.65f);
            reward.volume = PlayerPrefs.GetFloat(SavePrefix + "Effects", 0.75f);
            playFieldOfView = followCamera.fieldOfView;
            venueSigns = FindObjectsByType<TextMesh>(FindObjectsSortMode.None);
            portraitLight = new GameObject("Wardrobe soft light").AddComponent<Light>();
            portraitLight.type = LightType.Point;
            portraitLight.color = new Color(1f, 0.88f, 0.73f);
            portraitLight.intensity = 1.48f;
            portraitLight.range = 4.5f;
            portraitLight.enabled = false;
            cameraSpeed = PlayerPrefs.GetFloat(SavePrefix + "Camera", 1f);
            cameraZoom = Mathf.Clamp01(PlayerPrefs.GetFloat(SavePrefix + CameraZoomKey, 0f));
            ApplyShadows(PlayerPrefs.GetInt(SavePrefix + "Shadows", 1) != 0);
        }

        bool HasCostumes => outfits.Length > 0;

        void SelectOutfit(int species, int style)
        {
            costume[species] = style;
            outfits[species].gameObject.SetActive(style == 0);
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
            foreach (GliderPack wing in wings) wing.SetPreviewHidden(false);
            foreach (Transform animal in animals)
                animal.gameObject.SetActive(true);
            foreach (TextMesh sign in venueSigns)
                sign.gameObject.SetActive(true);
            followCamera.fieldOfView = playFieldOfView;
            ResetTouch();
            jumpRequested = glideRequested = pulseRequested = false;
            if (!paused)
                PlaceCamera(1f);
        }

        void FrameOutfit()
        {
            for (int i = 0; i < animals.Length; i++)
            {
                wings[i].SetPreviewHidden(true);
                animals[i].gameObject.SetActive(i == dressing);
            }
            foreach (TextMesh sign in venueSigns)
                sign.gameObject.SetActive(false);
            uprightAnimals[dressing].Animate(Time.unscaledDeltaTime, 0, false, false);
            uprightAnimals[dressing].PlaceFeet(Time.unscaledDeltaTime, true);
            Transform animal = animals[dressing];
            Vector3 pivot = animal.position + Vector3.up * 0.68f;
            Vector3 offset = animal.rotation * new Vector3(1.26f, 0.33f, 2.56f) * Mathf.Lerp(1f, .79f, cameraZoom);
            followCamera.fieldOfView = 43f;
            followCamera.transform.position = pivot + offset;
            Vector3 right = Vector3.Cross(Vector3.up, -offset).normalized;
            followCamera.transform.LookAt(pivot + right * 0.16f);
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
