using System.Collections.Generic;
using UnityEngine;

namespace WindyIslands.Preview
{
    public sealed partial class VillageAdventure
    {
        static readonly Color Cream = new Color32(255, 241, 215, 255);
        static readonly Color Gold = new Color32(255, 209, 122, 255);
        static readonly Color BlueText = new Color32(184, 214, 223, 255);
        static readonly Color Edge = new Color32(216, 223, 199, 168);
        readonly List<Texture2D> interfaceTextures = new List<Texture2D>();
        readonly Texture2D[] portraits = new Texture2D[2];
        Texture2D cover, panel, progressPanel, portraitFrame, activePortrait, pad, grip, action, activeAction;
        GUIStyle standardButton, orangeButton, header, label, subtitle, caption;
        bool settingsOpen;
        bool played;

        static Vector2 JumpPosition(float width) => new Vector2(width - 74, 645);
        static Vector2 GlidePosition(float width) => new Vector2(width - 181, 645);

        void OnGUI()
        {
            if (header == null) CreateInterface();
            float scale = Screen.height / 720f;
            float width = Screen.width / scale;
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            if (wardrobeOpen) DrawWardrobe(width);
            else if (paused) DrawMainMenu(width);
            else DrawVillageHud(width, scale);
            GUI.matrix = previous;
        }

        void DrawMainMenu(float width)
        {
            if (cover) GUI.DrawTexture(new Rect(0, 0, width, 720), cover, ScaleMode.ScaleAndCrop);
            Color previous = GUI.color;
            GUI.color = new Color32(13, 36, 54, 90);
            GUI.DrawTexture(new Rect(0, 0, width, 720), Texture2D.whiteTexture);
            GUI.color = previous;
            DrawPanel(new Rect(37, 139, 320, 442), panel, 24);
            GUILayout.BeginArea(new Rect(52, 154, 290, 414));
            if (settingsOpen)
            {
                GUILayout.Label("Настройки", header);
                music.volume = Slider("Громкость музыки", "Music", music.volume, 0, 1);
                reward.volume = Slider("Громкость эффектов", "Effects", reward.volume, 0, 1);
                cameraSpeed = Slider("Скорость камеры", "Camera", cameraSpeed, 0.5f, 1.5f);
                bool shadows = PlayerPrefs.GetInt(SavePrefix + "Shadows", 1) != 0;
                bool next = GUILayout.Toggle(shadows, "Мягкие тени", GUILayout.Height(43));
                if (shadows != next)
                {
                    ApplyShadows(next);
                    PlayerPrefs.SetInt(SavePrefix + "Shadows", next ? 1 : 0);
                    PlayerPrefs.Save();
                }
                if (MenuButton("Назад")) settingsOpen = false;
            }
            else
            {
                GUILayout.Label("Приключения енота\nи капибары", header);
                GUILayout.Label("Деревня ветров", subtitle);
                GUILayout.Space(12);
                if (MenuButton(played ? "Продолжить" : "Играть", true))
                {
                    played = true;
                    SetPaused(false);
                }
                if (MenuButton("Настройки")) settingsOpen = true;
                if (MenuButton(updateLabel) && !checkingUpdate)
                {
                    if (update != null) Application.OpenURL(Distribution + ApkFilename);
                    else StartCoroutine(CheckUnityUpdate());
                }
                GUILayout.Label("START · меню во время игры", label);
            }
            GUILayout.EndArea();
        }

        void DrawVillageHud(float width, float scale)
        {
            DrawPanel(new Rect(18, 12, 388, 64), progressPanel, 17);
            string goal = beaconLit ? "Маяк зажжён!" : feathers >= RequiredFeathers ? "Зажги маяк за мостом" :
                $"Перья для маяка   {feathers} / {RequiredFeathers}";
            string status = Time.time < noticeUntil ? notice : compass && bells == 6 ? "Компас найден · Все 6 колокольчиков" :
                compass ? $"Компас найден · Колокольчики {bells} / 6" :
                bells > 0 ? $"Колокольчики {bells} / 6 · Тайник у водопада" : "Найди 6 колокольчиков · RB / Tab — смена героя";
            GUI.Label(new Rect(32, 18, 365, 28), goal, label);
            GUI.Label(new Rect(32, 45, 365, 21), status, subtitle);

            for (int species = 0; species < portraits.Length; species++)
            {
                var tile = new Rect(width - 333 + species * 65, 12, 58, 57);
                DrawPanel(tile, species == leader ? activePortrait : portraitFrame, 9);
                if (portraits[species])
                    GUI.DrawTexture(new Rect(tile.x + 5, tile.y + 5, 48, 47), portraits[species], ScaleMode.ScaleAndCrop);
                if (GUI.Button(tile, new GUIContent("", species == 0 ? "Енот" : "Капибара"), GUIStyle.none) && species != leader)
                    Swap();
            }
            if (GUI.Button(new Rect(width - 203, 18, 90, 43), "Герои", orangeButton))
            {
                SetPaused(true);
                wardrobeOpen = true;
                dressing = leader;
                FrameOutfit();
            }
            if (GUI.Button(new Rect(width - 104, 18, 86, 43), "Меню", standardButton)) SetPaused(true);

            Vector2 origin = moveFinger < 0 ? new Vector2(87, 637) : new Vector2(stickOrigin.x / scale, 720 - stickOrigin.y / scale);
            DrawDisk(origin, 52, pad);
            DrawDisk(origin + new Vector2(stick.x, -stick.y) * 28, 23, grip);
            DrawAction(JumpPosition(width), false, action, "Прыжок");
            DrawAction(GlidePosition(width), true, gliding ? activeAction : action, "Планер");
        }

        void DrawWardrobe(float width)
        {
            DrawPanel(new Rect(width - 326, 230, 308, 260), panel, 24);
            GUILayout.BeginArea(new Rect(width - 311, 242, 278, 229));
            GUILayout.Label("Гардероб", header);
            GUILayout.Label("Герой", label);
            int selected = CycleRow(dressing == 0 ? "Енот" : "Капибара", dressing, 2);
            if (selected != dressing)
            {
                dressing = selected;
                if (leader != dressing) Swap();
            }
            GUILayout.Label("Костюм", label);
            int outfit = CycleRow(CostumeNames[costume[dressing]], costume[dressing], CostumeNames.Length);
            if (outfit != costume[dressing])
            {
                SelectOutfit(dressing, outfit);
                PlayerPrefs.SetInt(SavePrefix + "Costume" + dressing, outfit);
                PlayerPrefs.Save();
            }
            if (MenuButton("В игру", true)) SetPaused(false);
            GUILayout.EndArea();
        }

        int CycleRow(string value, int index, int count)
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("‹", standardButton, GUILayout.Width(44), GUILayout.Height(43))) index = (index + count - 1) % count;
            if (GUILayout.Button(value, standardButton, GUILayout.Height(43))) index = (index + 1) % count;
            if (GUILayout.Button("›", standardButton, GUILayout.Width(44), GUILayout.Height(43))) index = (index + 1) % count;
            GUILayout.EndHorizontal();
            return index;
        }

        float Slider(string title, string key, float value, float min, float max)
        {
            GUILayout.Label($"{title} · {Mathf.RoundToInt(value * 100)}%", label);
            float next = Mathf.Round(GUILayout.HorizontalSlider(value, min, max, GUILayout.Height(23)) * 20f) / 20f;
            if (!Mathf.Approximately(value, next))
            {
                PlayerPrefs.SetFloat(SavePrefix + key, next);
                PlayerPrefs.Save();
            }
            return next;
        }

        bool MenuButton(string text, bool primary = false) =>
            GUILayout.Button(text, primary ? orangeButton : standardButton, GUILayout.Height(43));

        void DrawAction(Vector2 center, bool glide, Texture2D texture, string name)
        {
            DrawDisk(center, 44, texture);
            if (glide)
            {
                Line(center + new Vector2(-20, -4), center + new Vector2(0, -17), 4);
                Line(center + new Vector2(0, -17), center + new Vector2(20, -4), 4);
                Line(center + new Vector2(-19, -4), center + new Vector2(0, 12), 2);
                Line(center + new Vector2(19, -4), center + new Vector2(0, 12), 2);
            }
            else
            {
                Line(center + new Vector2(-12, -2), center + new Vector2(0, -15), 4);
                Line(center + new Vector2(0, -15), center + new Vector2(12, -2), 4);
                Line(center + new Vector2(0, -14), center + new Vector2(0, 11), 4);
            }
            GUI.Label(new Rect(center.x - 41, center.y + 17, 82, 18), name, caption);
            if (!Application.isMobilePlatform && GUI.Button(new Rect(center.x - 44, center.y - 44, 88, 88), "", GUIStyle.none))
            {
                if (glide) glideRequested = true;
                else jumpRequested = true;
            }
        }

        static void Line(Vector2 a, Vector2 b, float thickness)
        {
            Matrix4x4 previous = GUI.matrix;
            Color color = GUI.color;
            Vector2 delta = b - a;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, a);
            GUI.color = Cream;
            GUI.DrawTexture(new Rect(a.x, a.y - thickness / 2, delta.magnitude, thickness), Texture2D.whiteTexture);
            GUI.color = color;
            GUI.matrix = previous;
        }

        static void DrawDisk(Vector2 at, float radius, Texture2D texture) =>
            GUI.DrawTexture(new Rect(at.x - radius, at.y - radius, radius * 2, radius * 2), texture);

        static void DrawPanel(Rect area, Texture2D texture, int border)
        {
            var style = new GUIStyle { border = new RectOffset(border, border, border, border) };
            style.normal.background = texture;
            GUI.Box(area, GUIContent.none, style);
        }

        void CreateInterface()
        {
            cover = Resources.Load<Texture2D>("AdventureUI/cover");
            portraits[0] = Resources.Load<Texture2D>("AdventureUI/portrait-raccoon");
            portraits[1] = Resources.Load<Texture2D>("AdventureUI/portrait-capybara");
            panel = Surface(24, new Color32(16, 44, 67, 239), Edge);
            progressPanel = Surface(17, new Color32(23, 57, 79, 220), Edge);
            portraitFrame = Surface(9, new Color32(35, 70, 95, 255), Edge);
            activePortrait = Surface(9, new Color32(186, 122, 72, 255), Gold);
            pad = Surface(52, new Color32(33, 69, 91, 204), Edge);
            grip = Surface(23, new Color32(92, 130, 153, 223), Edge);
            action = Surface(44, new Color32(36, 71, 96, 222), Edge);
            activeAction = Surface(44, new Color32(222, 120, 71, 242), Edge);
            header = Text(29, Cream);
            label = Text(17, BlueText);
            subtitle = Text(14, Gold);
            caption = Text(12, Cream);
            caption.alignment = TextAnchor.MiddleCenter;
            standardButton = ButtonStyle(new Color32(35, 70, 95, 255));
            orangeButton = ButtonStyle(new Color32(223, 117, 72, 255));
        }

        GUIStyle ButtonStyle(Color fill)
        {
            var style = Text(17, Cream);
            style.alignment = TextAnchor.MiddleCenter;
            style.border = new RectOffset(15, 15, 15, 15);
            style.normal.background = Surface(15, fill, Edge);
            style.hover.background = Surface(15, Color.Lerp(fill, Color.white, 0.12f), Gold);
            style.active.background = Surface(15, Color.Lerp(fill, Color.black, 0.14f), Gold);
            style.focused.background = Surface(15, fill, Gold);
            style.hover.textColor = style.active.textColor = style.focused.textColor = Cream;
            return style;
        }

        static GUIStyle Text(int size, Color tint)
        {
            var style = new GUIStyle(GUI.skin.label) { fontSize = size };
            style.normal.textColor = tint;
            return style;
        }

        Texture2D Surface(int radius, Color fill, Color edge)
        {
            int size = radius * 2 + 2;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 corner = new Vector2(Mathf.Max(radius - Mathf.Min(x, size - x - 1), 0),
                    Mathf.Max(radius - Mathf.Min(y, size - y - 1), 0));
                float distance = corner.magnitude;
                Color color = Color.Lerp(fill, edge, Mathf.Clamp01(distance - radius + 2.5f));
                color.a *= Mathf.Clamp01(radius - distance + 0.5f);
                pixels[y * size + x] = color;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            interfaceTextures.Add(texture);
            return texture;
        }

        void OnDestroy()
        {
            foreach (Texture2D texture in interfaceTextures) Destroy(texture);
        }
    }
}
