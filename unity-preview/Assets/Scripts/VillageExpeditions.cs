using UnityEngine;

namespace WindyIslands.Preview
{
    public sealed partial class VillageAdventure
    {
        public static readonly string[] ExpeditionNames = {
            "Голос кристаллов", "Парусная регата", "Вода для теплицы", "Колокола тумана", "Потерянный выводок"
        };
        public static readonly string[] IslandNames = {
            "Грот Эха", "Верфь облаков", "Сад Шлюзов", "Туманная звонница", "Камышовая заводь"
        };
        static readonly string[][] Instructions = {
            new[] { "Разбуди синий кристалл порывом", "Озвучь второй кристалл порывом", "Ответь третьему кристаллу порывом" },
            new[] { "На планере пройди первые ворота", "Пролети сквозь вторые ворота", "Финишируй под золотым парусом" },
            new[] { "Открой водозабор", "Поверни колесо шлюза", "Наполни поилку в теплице" },
            new[] { "Подпрыгни к малому колоколу", "Дотянись до среднего колокола", "Прыгни к большому колоколу" },
            new[] { "Позови утёнка у камышей", "Найди его сестру у заводи", "Приведи утят к маме" }
        };
        static readonly string[] StationActions = { "Открыть", "Повернуть", "Наполнить" };
        readonly int[] expeditionStages = new int[5];
        [SerializeField] Transform[] ducklings;
        bool boardOpen;
        [SerializeField] Transform[] irrigationChannels;
        public void BindExpeditions(Transform[] flock, Transform[] channels)
        {
            ducklings = flock;
            irrigationChannels = channels;
        }
        void UpdateWater()
        {
            for (int i = 0; i < irrigationChannels.Length; i++)
                irrigationChannels[i].gameObject.SetActive(expeditionStages[2] > i + 1);
        }
        public static Vector3 IslandCenter(int id) => new Vector3((id - 2) * 48f, 0, 125f);
        static Vector3 ExpeditionEntry(int id) => IslandCenter(id) + new Vector3(0,.12f,-8);
        public static Vector3 Station(int id, int step)
        {
            Vector3 offset = step == 0 ? new Vector3(-4,0,-3) :
                step == 1 ? new Vector3(3,0,1) : new Vector3(-2,0,7);
            offset.y = id == 1 ? 2.35f : id == 3 ? 1.75f : .55f;
            return IslandCenter(id) + offset;
        }
        static readonly Vector3 QuestPost = new Vector3(-2.65f, 0, -8.6f);
        bool AtPost => Vector3.Distance(transform.position, QuestPost) < 4.3f;
        int CurrentIsland
        {
            get
            {
                Vector3 p = transform.position;
                if (Mathf.Abs(p.z - 125f) > 25f) return -1;
                int i = Mathf.RoundToInt(p.x / 48f) + 2;
                return i >= 0 && i < expeditionStages.Length && Mathf.Abs(p.x - IslandCenter(i).x) < 22f ? i : -1;
            }
        }
        // Zero is an unread letter, 1..3 are objectives, 4 is a finished expedition.
        string ExpeditionKey(int id) => SavePrefix + "Expedition." + id;
        void LoadExpeditions()
        {
            for (int i = 0; i < expeditionStages.Length; i++)
                expeditionStages[i] = Mathf.Clamp(PlayerPrefs.GetInt(ExpeditionKey(i)), 0, 4);
            UpdateWater();
        }
        void SetStage(int id, int stage)
        {
            expeditionStages[id] = stage;
            if (id == 2) UpdateWater();
            PlayerPrefs.SetInt(ExpeditionKey(id), stage);
            PlayerPrefs.Save();
        }
        void TravelTo(int id)
        {
            if (id >= 0 && expeditionStages[id] == 0) SetStage(id, 1);
            boardOpen = false;
            ResetTouch();
            Respawn(id < 0 ? start : ExpeditionEntry(id));
            heading = 0;
            PlaceCamera(1);
            SaveJourney();
        }
        bool NearStation(int id, int step)
        {
            Vector3 delta = Leader.position + Vector3.up * .65f - Station(id, step);
            if (id == 1) return gliding && delta.sqrMagnitude < 1.15f * 1.15f;
            if (id == 3) return !controller.isGrounded && !gliding && Mathf.Abs(delta.y) < .46f &&
                new Vector2(delta.x, delta.z).magnitude < 1.15f;
            return delta.sqrMagnitude < 2.25f * 2.25f;
        }
        void UpdateExpeditions()
        {
            if (!AtPost) boardOpen = false;
            int id = CurrentIsland;
            if (id < 0) return;
            int step = expeditionStages[id] - 1;
            if (id == 4 && ducklings != null)
            {
                for (int i = 0; i < ducklings.Length; i++)
                {
                    if (i >= step) continue;
                    Vector3 destination = step == 3 ? Station(4,2) : Leader.position - Leader.forward * 1.1f;
                    destination += Leader.right * (i == 0 ? -.45f : .45f);
                    destination.y = 0;
                    ducklings[i].position = Vector3.MoveTowards(ducklings[i].position, destination, Time.deltaTime * 4.4f);
                }
            }
            if (step < 0 || step >= 3 || !NearStation(id, step)) return;
            if (id == 1 || id == 3 || (id == 0 && pulseAt == travelTime)) AdvanceStation(id);
            else if (Input.GetKeyDown(KeyCode.Return) && (id == 2 || id == 4)) UseStation(id);
        }
        void UseStation(int id)
        {
            int step = expeditionStages[id] - 1;
            if (step < 0 || step >= 3 || !NearStation(id, step)) return;
            if (id == 4 && step == 2)
                foreach (Transform duck in ducklings)
                    if (HorizontalDistance(duck.position, Leader.position) > 2.8f)
                    { ShowNotice("Подожди, пока оба утёнка подойдут"); return; }
            AdvanceStation(id);
        }
        void AdvanceStation(int id)
        {
            SetStage(id, expeditionStages[id] + 1);
            if (reward) reward.Play();
            ShowNotice(expeditionStages[id] == 4 ? "Поручение выполнено!" : "Получилось!");
        }
        static Rect ExpeditionPanel(float w, bool expanded) => new Rect(w * .5f - 185, 90, 370, expanded ? 278 : 44);
        bool ExpeditionTouch(Vector2 point, float width) => (AtPost || CurrentIsland >= 0) &&
            (ExpeditionPanel(width, boardOpen).Contains(point) ||
            (CurrentIsland >= 0 && new Rect(width * .5f - 185, 133, 370, 88).Contains(point)));

        void WorldMarker(Vector3 position, string text, float scale)
        {
            Vector3 screen = followCamera.WorldToScreenPoint(position);
            if (screen.z <= 0 || screen.z > 55) return;
            Rect box = new Rect(screen.x / scale - 19, (Screen.height - screen.y) / scale - 35, 38, 35);
            GUI.Box(box, text, orangeButton);
        }
        void DrawExpeditions(float width, float scale)
        {
            int id = CurrentIsland;
            Rect panelRect = ExpeditionPanel(width, boardOpen);
            if (id < 0)
            {
                if (!AtPost)
                {
                    if (knotsFreed < KnotSites.Length) WorldMarker(windKnot.position + Vector3.up, "!", scale);
                    for (int i = 0; i < flightHoops.Length; i++)
                        if (flightHoops[i].gameObject.activeSelf)
                        { WorldMarker(flightHoops[i].position + Vector3.up * 1.5f, "!", scale); break; }
                }
                WorldMarker(QuestPost + Vector3.up * 1.9f, "!", scale);
                if (!AtPost) return;
                if (GUI.Button(new Rect(panelRect.x,90,370,42), boardOpen ? "Закрыть письма" : "Поручения у почты", standardButton))
                    boardOpen = !boardOpen;
                if (!boardOpen) return;
                for (int i = 0; i < expeditionStages.Length; i++)
                {
                    int stage = expeditionStages[i];
                    string prefix = stage == 4 ? "✓ " : stage > 0 ? "→ " : "! ";
                    if (GUI.Button(new Rect(panelRect.x,134+i*44,370,42), prefix + ExpeditionNames[i], standardButton))
                        TravelTo(i);
                }
                return;
            }
            int step = expeditionStages[id] - 1;
            bool active = step >= 0 && step < 3;
            GUI.Box(panelRect, active ? Instructions[id][step] + $" · {step + 1}/3" :
                IslandNames[id] + " · выполнено", standardButton);
            if (active) WorldMarker(Station(id,step) + Vector3.up * .85f, "!", scale);
            if (GUI.Button(new Rect(panelRect.x,137,178,44), "В деревню", standardButton)) { TravelTo(-1); return; }
            if (active && (id == 2 || id == 4) && NearStation(id,step) &&
                GUI.Button(new Rect(panelRect.center.x + 2,137,182,44),
                    id == 2 ? StationActions[step] : step == 2 ? "Вернуть утят" : "Позвать", orangeButton))
                UseStation(id);
        }
    }
}
