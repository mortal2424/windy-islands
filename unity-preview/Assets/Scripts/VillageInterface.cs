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
        GUIStyle standardButton, orangeButton, header, label, subtitle, caption, credits;
        Texture2D jumpGlyph, glideGlyph, hangerGlyph, lockGlyph;
        bool settingsOpen;
        bool played;
        float savedMessageUntil;
        bool menuNavigation;
        int menuSlot;
        Vector2Int priorDirection;

        static Vector2 JumpPosition(float width) => new Vector2(width - 74, 645);
        static Vector2 GlidePosition(float width) => new Vector2(width - 181, 645);

        static Rect PulseRect(float width) => new Rect(width - 120, 505, 92, 56);
        static Rect LiftRect(float width, bool up) => new Rect(width - 250, up ? 436 : 505, 112, 56);

        void OnGUI()
        {
            if (header == null) CreateInterface();
            float scale = Screen.height / 720f;
            float width = Screen.width / scale;
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            if (wardrobeOpen) DrawWardrobe(width);
            else if (paused) DrawMainMenu(width, scale);
            else { DrawVillageHud(width, scale); DrawExpeditions(width, scale); }
            GUI.matrix = previous;
        }

        void DrawModelCredits(float width)
        {
            var bounds = new Rect(width - 448, 694, 430, 21);
            DrawPanel(bounds, progressPanel, 8);
            GUI.Label(bounds, "Капибара · Mr Supreme (Flap), CC BY 4.0   |   Енот · vibeassets, CC0", credits);
        }

        static float MainMenuLeft(float safeLeft, float scale) => Mathf.Max(61f, safeLeft / scale + 18f);

        void DrawMainMenu(float width, float scale)
        {
            if (cover) GUI.DrawTexture(new Rect(0, 0, width, 720), cover, ScaleMode.ScaleAndCrop);
            Color previous = GUI.color;
            GUI.color = new Color32(13, 36, 54, 90);
            GUI.DrawTexture(new Rect(0, 0, width, 720), Texture2D.whiteTexture);
            GUI.color = previous;
            float panelHeight = settingsOpen ? 493 : played ? 498 : 442;
            float left = MainMenuLeft(Screen.safeArea.xMin, scale);
            DrawPanel(new Rect(left, 139, 320, panelHeight), panel, 24);
            GUILayout.BeginArea(new Rect(left + 15f, 154, 290, panelHeight - 28));
            if (settingsOpen)
            {
                GUILayout.Label("Настройки", header);
                music.volume = Slider("Громкость музыки", "Music", music.volume, 0, 1, 0);
                reward.volume = Slider("Громкость эффектов", "Effects", reward.volume, 0, 1, 1);
                cameraSpeed = Slider("Скорость камеры", "Camera", cameraSpeed, 0.5f, 1.5f, 2);
                cameraZoom = Slider("Приближение камеры", CameraZoomKey, cameraZoom, 0f, 1f, 3);
                bool shadows = PlayerPrefs.GetInt(SavePrefix + "Shadows", 1) != 0;
                bool next = GUILayout.Toggle(shadows, "Мягкие тени", GUILayout.Height(43));
                if (shadows != next)
                {
                    ApplyShadows(next);
                    PlayerPrefs.SetInt(SavePrefix + "Shadows", next ? 1 : 0);
                    PlayerPrefs.Save();
                }
                if (MenuButton("Назад", false, 5)) OpenSettings(false);
            }
            else
            {
                GUILayout.Label("Ветрята", header);
                GUILayout.Label("Глава 1 · Три узла Шквала", subtitle);
                GUILayout.Label("Спасая гнездо от бури, ворон Шквал связал ветер. Распутай три узла и верни свет маяку.", label);
                GUILayout.Space(6);
                if (MenuButton(played || canContinue ? "Продолжить" : "Играть", true, 0)) ResumeAdventure();
                if (played && MenuButton(Time.unscaledTime < savedMessageUntil ? "Игра сохранена" : "Сохранить игру", false, 1)) SaveFromMenu();
                if (MenuButton("Настройки", false, played ? 2 : 1)) OpenSettings(true);
                if (MenuButton(updateLabel, false, played ? 3 : 2)) RequestUpdate();
                int letters = (hoopMask & 1) + ((hoopMask >> 1) & 1) + ((hoopMask >> 2) & 1);
                GUILayout.Label($"Воздушная почта · {letters}/3", subtitle);
                GUILayout.Label("Пролети через золотые обручи и собери письма.", label);
            }
            GUILayout.EndArea();
            if (!played && !settingsOpen) DrawModelCredits(width);
        }

        void DrawVillageHud(float width, float scale)
        {
            DrawPanel(new Rect(18, 12, 388, 64), progressPanel, 17);
            string goal = beaconLit ? "Маяк зажжён!" : feathers >= RequiredFeathers ? "Зажги маяк за мостом" :
                $"Перья для маяка   {feathers} / {RequiredFeathers}";
            string status = Time.time < noticeUntil ? notice : compass && bells == 6 ? "Компас найден · Все 6 колокольчиков" :
                compass ? $"Компас найден · Колокольчики {bells} / 6" :
                bells > 0 ? $"Колокольчики {bells} / 6 · Тайник у водопада" : "Найди 6 колокольчиков · RB / Tab — смена героя";
            GUI.Label(new Rect(32, 18, 365, 28), ChapterGoal(goal), label);
            if (Time.time >= noticeUntil && knotsFreed < KnotSites.Length)
                status = "Шквал связал ветер. Подойди и нажми «Порыв».";
            if (Time.time >= noticeUntil && transform.position.z < -25 && apples < AppleGoal)
                status = $"Праздник урожая · собери яблоки {apples}/{AppleGoal}";
            GUI.Label(new Rect(32, 45, 365, 21), status, subtitle);

            for (int species = 0; species < portraits.Length; species++)
            {
                var tile = new Rect(width - 390 + species * 79, 10, 71, 70);
                DrawPanel(tile, species == leader ? activePortrait : portraitFrame, 9);
                if (portraits[species])
                    GUI.DrawTexture(new Rect(tile.x + 5, tile.y + 5, 61, 60), portraits[species], ScaleMode.ScaleAndCrop);
                if (GUI.Button(tile, new GUIContent("", species == 0 ? "Енот" : "Капибара"), GUIStyle.none) && species != leader)
                    Swap();
            }
            var wardrobeButton = new Rect(width - 231, 14, 108, 62);
            if (GUI.Button(wardrobeButton, new GUIContent("", "Гардероб"), orangeButton))
            {
                SetPaused(true);
                wardrobeOpen = true;
                dressing = leader;
                browsingStyle = costume[dressing];
                FrameOutfit();
            }
            GUI.DrawTexture(new Rect(wardrobeButton.center.x - 18, 16, 36, 33), hangerGlyph);
            GUI.Label(new Rect(wardrobeButton.x, 49, wardrobeButton.width, 20), "Гардероб", caption);
            if (GUI.Button(new Rect(width - 114, 14, 102, 62), "Меню", standardButton)) SetPaused(true);
            DrawResidentGreeting();
            if (GUI.Button(PulseRect(width), "Порыв", orangeButton) && !Application.isMobilePlatform) pulseRequested = true;
            if (gliding)
            {
                GUI.Box(LiftRect(width, true), "Выше", altitudeInput > 0 ? orangeButton : standardButton);
                GUI.Box(LiftRect(width, false), "Ниже", altitudeInput < 0 ? orangeButton : standardButton);
            }

            Vector2 origin = moveFinger < 0 ? new Vector2(87, 637) : new Vector2(stickOrigin.x / scale, 720 - stickOrigin.y / scale);
            DrawDisk(origin, 52, pad);
            DrawDisk(origin + new Vector2(stick.x, -stick.y) * 28, 23, grip);
            DrawAction(JumpPosition(width), false, action, "Прыжок");
            DrawAction(GlidePosition(width), true, gliding ? activeAction : action, "Планер");
        }

        void DrawResidentGreeting()
        {
            VillageResident closest = null;
            float distance = 2.05f * 2.05f;
            foreach (VillageResident resident in residents)
            {
                if (!resident.CanTalk) continue;
                float squared = (resident.transform.position - Leader.position).sqrMagnitude;
                if (squared >= distance) continue;
                closest = resident;
                distance = squared;
            }
            if (!closest) return;
            if (GUI.Button(new Rect(18, 80, 205, 41), "Поговорить", standardButton))
            {
                closest.Greet(Leader.position);
                ShowNotice(closest.Greeting);
            }
        }

        void DrawWardrobe(float width)
        {
            float left = width - 442f;
            DrawPanel(new Rect(left, 106, 427, 507), panel, 24);
            GUI.Label(new Rect(left + 18, 118, 390, 44), "Гардероб", header);
            GUILayout.BeginArea(new Rect(left + 18, 168, 391, 48));
            int hero = CycleRow(dressing == 0 ? "Енот" : "Капибара", dressing, 2);
            if (hero != dressing) ChooseHero(hero);
            GUILayout.EndArea();
            for (int style = 0; style < StyleCount; style++)
            {
                var tile = new Rect(left + 17 + style % 3 * 132, 229 + style / 3 * 130, 125, 121);
                DrawPanel(tile, browsingStyle == style ? activePortrait : portraitFrame, 10);
                var icon = wardrobeIcons[dressing, style];
                if (icon)
                    GUI.DrawTexture(new Rect(tile.x + 4, tile.y + 3, 117, 88), icon, ScaleMode.ScaleToFit);
                GUI.Label(new Rect(tile.x + 1, tile.y + 89, 123, 28), CostumeNames[dressing, style], caption);
                if (!Unlocked(style))
                {
                    DrawPanel(new Rect(tile.x + 5, tile.y + 5, 24, 24), progressPanel, 5);
                    GUI.DrawTexture(new Rect(tile.x + 5, tile.y + 5, 24, 24), lockGlyph);
                }
                if (GUI.Button(tile, GUIContent.none, GUIStyle.none)) ChooseCostume(style);
            }
            string detail = Unlocked(browsingStyle) ? "Надето · " + CostumeNames[dressing, costume[dressing]]
                : "Закрыто · " + UnlockHint(browsingStyle);
            GUI.Label(new Rect(left + 19, 484, 390, 27), Collections[browsingStyle], subtitle);
            GUI.Label(new Rect(left + 19, 512, 390, 27), detail, label);
            if (GUI.Button(new Rect(left + 18, 547, 391, 48), "В игру", orangeButton)) ResumeAdventure();
        }

        static readonly string[] Collections = { "Гардероб", "Гардероб", "Ночной обход маяка", "Воздушная почта", "Праздник урожая" };
        readonly Texture2D[,] wardrobeIcons = new Texture2D[2, 5];

        int CycleRow(string value, int index, int count)
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("‹", standardButton, GUILayout.Width(44), GUILayout.Height(43))) index = (index + count - 1) % count;
            if (GUILayout.Button(value, standardButton, GUILayout.Height(43))) index = (index + 1) % count;
            if (GUILayout.Button("›", standardButton, GUILayout.Width(44), GUILayout.Height(43))) index = (index + 1) % count;
            GUILayout.EndHorizontal();
            return index;
        }

        float Slider(string title, string key, float value, float min, float max, int slot)
        {
            GUILayout.Label($"{title} · {Mathf.RoundToInt(value * 100)}%", menuNavigation && slot == menuSlot ? subtitle : label);
            float next = Mathf.Round(GUILayout.HorizontalSlider(value, min, max, GUILayout.Height(23)) * 20f) / 20f;
            if (!Mathf.Approximately(value, next))
            {
                PlayerPrefs.SetFloat(SavePrefix + key, next);
                PlayerPrefs.Save();
            }
            return next;
        }

        bool MenuButton(string text, bool primary = false, int slot = -1) =>
            GUILayout.Button(text, primary || (menuNavigation && slot == menuSlot) ? orangeButton : standardButton,
                GUILayout.Height(43));

        void NavigateMenu()
        {
            Vector2 axis = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            var direction = new Vector2Int(AxisStep(axis.x), AxisStep(axis.y));
            int rows = wardrobeOpen ? (HasCostumes ? 3 : 2) : settingsOpen ? 6 : played ? 4 : 3;
            if (direction.y != 0 && direction.y != priorDirection.y)
            {
                menuNavigation = true;
                menuSlot = (menuSlot - direction.y + rows) % rows;
            }
            int horizontal = direction.x != priorDirection.x ? direction.x : 0;
            priorDirection = direction;
            bool select = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.JoystickButton0);
            if (Input.GetKeyDown(KeyCode.JoystickButton1))
            {
                if (wardrobeOpen) ResumeAdventure();
                else if (settingsOpen) OpenSettings(false);
                else if (played) ResumeAdventure();
                return;
            }
            if (wardrobeOpen)
            {
                int step = horizontal != 0 ? horizontal : select ? 1 : 0;
                if (menuSlot == 0 && step != 0) ChooseHero(1 - dressing);
                if (HasCostumes && menuSlot == 1 && step != 0)
                    ChooseCostume((browsingStyle + step + StyleCount) % StyleCount);
                if (menuSlot == (HasCostumes ? 2 : 1) && select) ResumeAdventure();
                return;
            }
            if (settingsOpen)
            {
                if (horizontal != 0 || select)
                {
                    if (menuSlot == 0) music.volume = AdjustSetting("Music", music.volume, horizontal, 0, 1);
                    if (menuSlot == 1) reward.volume = AdjustSetting("Effects", reward.volume, horizontal, 0, 1);
                    if (menuSlot == 2) cameraSpeed = AdjustSetting("Camera", cameraSpeed, horizontal, 0.5f, 1.5f);
                    if (menuSlot == 3) cameraZoom = AdjustSetting(CameraZoomKey, cameraZoom, horizontal, 0f, 1f);
                    if (menuSlot == 4 && select)
                    {
                        bool enabled = PlayerPrefs.GetInt(SavePrefix + "Shadows", 1) == 0;
                        ApplyShadows(enabled);
                        PlayerPrefs.SetInt(SavePrefix + "Shadows", enabled ? 1 : 0);
                        PlayerPrefs.Save();
                    }
                    if (menuSlot == 5 && select) OpenSettings(false);
                }
                return;
            }
            if (!select) return;
            if (menuSlot == 0) ResumeAdventure();
            else if (played && menuSlot == 1) SaveFromMenu();
            else if (menuSlot == (played ? 2 : 1)) OpenSettings(true);
            else RequestUpdate();
        }

        static int AxisStep(float value) => value > 0.55f ? 1 : value < -0.55f ? -1 : 0;

        float AdjustSetting(string key, float value, int step, float min, float max)
        {
            if (step == 0) return value;
            float next = Mathf.Clamp(Mathf.Round(value * 20f + step) / 20f, min, max);
            PlayerPrefs.SetFloat(SavePrefix + key, next);
            PlayerPrefs.Save();
            return next;
        }

        void SaveFromMenu()
        {
            SaveJourney();
            savedMessageUntil = Time.unscaledTime + 3f;
        }

        void ResumeAdventure()
        {
            played = true;
            SetPaused(false);
            SaveJourney();
        }

        void OpenSettings(bool value)
        {
            settingsOpen = value;
            menuSlot = 0;
        }

        void RequestUpdate()
        {
            if (checkingUpdate) return;
            if (updateDownloadUrl != null) Application.OpenURL(updateDownloadUrl);
            else StartCoroutine(CheckUnityUpdate());
        }

        void ChooseHero(int species)
        {
            if (HasCostumes) ApplyOutfit(dressing, costume[dressing]);
            dressing = species;
            browsingStyle = costume[species];
            if (leader != dressing) Swap();
        }

        void ChooseCostume(int outfit)
        {
            browsingStyle = outfit;
            if (!Unlocked(outfit))
            {
                ApplyOutfit(dressing, outfit);
                return;
            }
            SelectOutfit(dressing, outfit);
            PlayerPrefs.SetInt(SavePrefix + "CoverCostume" + dressing, outfit);
            PlayerPrefs.Save();
        }

        void DrawAction(Vector2 center, bool glide, Texture2D texture, string name)
        {
            DrawDisk(center, 44, texture);
            GUI.DrawTexture(new Rect(center.x - 23, center.y - 25, 46, 44), glide ? glideGlyph : jumpGlyph);
            GUI.Label(new Rect(center.x - 41, center.y + 17, 82, 18), name, caption);
            if (!Application.isMobilePlatform && GUI.Button(new Rect(center.x - 44, center.y - 44, 88, 88), "", GUIStyle.none))
            {
                if (glide) glideRequested = true;
                else jumpRequested = true;
            }
        }

        Texture2D Glyph(params Vector2[] segments)
        {
            const int width = 46;
            const int height = 44;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                var point = new Vector2(x + 0.5f, height - y - 0.5f);
                float coverage = 0;
                for (int segment = 0; segment < segments.Length; segment += 2)
                {
                    Vector2 origin = segments[segment];
                    Vector2 delta = segments[segment + 1] - origin;
                    float along = Mathf.Clamp01(Vector2.Dot(point - origin, delta) / delta.sqrMagnitude);
                    coverage = Mathf.Max(coverage, Mathf.Clamp01(2.5f - Vector2.Distance(point, origin + delta * along)));
                }
                var paint = Cream;
                paint.a = coverage;
                pixels[y * width + x] = paint;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            interfaceTextures.Add(texture);
            return texture;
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
            for (int hero = 0; hero < 2; hero++)
                for (int style = 0; style < StyleCount; style++)
                    wardrobeIcons[hero,style] = Resources.Load<Texture2D>($"WardrobeIcons/{hero}-{style}");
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
            hangerGlyph = Glyph(new Vector2(17,12),new Vector2(21,8),new Vector2(21,8),new Vector2(27,10),
                new Vector2(27,10),new Vector2(24,17),new Vector2(24,17),new Vector2(24,20),
                new Vector2(24,20),new Vector2(4,31),new Vector2(4,31),new Vector2(42,31),new Vector2(42,31),new Vector2(24,20));
            lockGlyph = Glyph(new Vector2(13,20),new Vector2(34,20),new Vector2(34,20),new Vector2(34,35),
                new Vector2(34,35),new Vector2(13,35),new Vector2(13,35),new Vector2(13,20),new Vector2(17,20),new Vector2(17,13),
                new Vector2(17,13),new Vector2(22,9),new Vector2(22,9),new Vector2(29,13),new Vector2(29,13),new Vector2(29,20));
            jumpGlyph = Glyph(new Vector2(11, 23), new Vector2(23, 10),
                new Vector2(23, 10), new Vector2(35, 23), new Vector2(23, 10), new Vector2(23, 36));
            glideGlyph = Glyph(new Vector2(3, 22), new Vector2(23, 8), new Vector2(23, 8), new Vector2(43, 22),
                new Vector2(5, 22), new Vector2(41, 22), new Vector2(5, 22), new Vector2(23, 37),
                new Vector2(41, 22), new Vector2(23, 37));
            header = Text(29, Cream);
            label = Text(17, BlueText);
            subtitle = Text(14, Gold);
            caption = Text(12, Cream);
            caption.alignment = TextAnchor.MiddleCenter;
            credits = Text(12, Cream);
            credits.alignment = TextAnchor.MiddleCenter;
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
