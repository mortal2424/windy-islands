using System.Collections.Generic;
using UnityEngine;

namespace WindyIslands.Preview
{
    public sealed partial class VillageAdventure : MonoBehaviour
    {
        const string SavePrefix = "WindyIslands.Adventure.";
        const int RequiredFeathers = 6;
        static readonly Vector3 Lighthouse = new Vector3(0, 0, 30.3f);
        static readonly Vector2[] Updrafts = { new Vector2(13, 8.8f), new Vector2(-12.8f, 4.7f) };

        [SerializeField] Transform[] animals;
        [SerializeField] Transform[] wings;
        [SerializeField] Transform[] collectibles;
        [SerializeField] Transform[] outfits;
        [SerializeField] Transform windmill;
        [SerializeField] Light beacon;
        [SerializeField] AudioSource music;
        [SerializeField] AudioSource reward;
        [SerializeField] Vector3 start;
        [SerializeField] Camera followCamera;

        struct Footstep
        {
            public Vector3 Position;
            public Quaternion Facing;
            public float Time;
            public bool Gliding;
        }

        readonly Queue<Footstep> trail = new Queue<Footstep>();
        CharacterController controller;
        Footstep delayedStep;
        Vector3 checkpoint;
        Vector3 velocity;
        float heading;
        float travelTime;
        float noticeUntil;
        int leader;
        int feathers;
        int bells;
        bool compass;
        bool beaconLit;
        bool gliding;
        bool paused;
        bool jumpRequested;
        bool glideRequested;
        int moveFinger = -1;
        int lookFinger = -1;
        Vector2 stickOrigin;
        Vector2 stick;
        string notice = "";
        GUIStyle hud;
        GUIStyle button;
        Texture2D hudBackground;

        public void Configure(Transform[] models, Transform[] gliders, Transform[] goals, Transform[] costumes,
            Transform sails, Light lighthouse, AudioSource soundtrack, AudioSource chime, Camera camera, Vector3 spawn)
        {
            animals = models;
            wings = gliders;
            collectibles = goals;
            outfits = costumes;
            windmill = sails;
            beacon = lighthouse;
            music = soundtrack;
            reward = chime;
            followCamera = camera;
            start = spawn;
        }

        Transform Leader => animals[leader];
        Transform Companion => animals[1 - leader];

        void Start()
        {
            controller = gameObject.AddComponent<CharacterController>();
            gameObject.layer = 2;
            LoadAppearanceAndSettings();
            controller.height = 1.32f;
            controller.radius = 0.29f;
            controller.center = Vector3.up * 0.66f;
            controller.stepOffset = 0.29f;
            controller.minMoveDistance = 0f;
            leader = Mathf.Clamp(PlayerPrefs.GetInt(SavePrefix + "Leader"), 0, 1);
            foreach (var token in collectibles)
            {
                bool collected = PlayerPrefs.GetInt(SavePrefix + token.name) == 1;
                if (collected) Count(token);
                token.gameObject.SetActive(!collected);
            }
            beaconLit = PlayerPrefs.GetInt(SavePrefix + "Beacon") == 1;
            if (beacon) beacon.enabled = beaconLit;
            Vector3 unlocked = Lighthouse + new Vector3(0, 0.35f, -2.3f);
            checkpoint = new Vector3(
                PlayerPrefs.GetFloat(SavePrefix + "CheckpointX", beaconLit ? unlocked.x : start.x),
                PlayerPrefs.GetFloat(SavePrefix + "CheckpointY", beaconLit ? unlocked.y : start.y),
                PlayerPrefs.GetFloat(SavePrefix + "CheckpointZ", beaconLit ? unlocked.z : start.z));
            Respawn();
            PlaceCamera(1f);
        }

        void Update()
        {
            ReadTouch();
            if (Input.GetKeyDown(KeyCode.Escape))
                SetPaused(!paused);
            if (paused)
            {
                if (wardrobeOpen)
                    FrameOutfit();
                return;
            }
            if (Input.GetKeyDown(KeyCode.Tab))
                Swap();
            jumpRequested |= Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.JoystickButton0);
            glideRequested |= Input.GetKeyDown(KeyCode.G) || Input.GetKeyDown(KeyCode.JoystickButton1);
            if (Input.GetKeyDown(KeyCode.JoystickButton3))
                Swap();
            heading += ((Input.GetKey(KeyCode.E) ? 1 : 0) - (Input.GetKey(KeyCode.Q) ? 1 : 0)) * 100f * Time.deltaTime;
            if (Input.GetMouseButton(1))
                heading += Input.GetAxisRaw("Mouse X") * 4f;

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            travelTime += dt;
            var manual = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            Vector2 movement = Vector2.ClampMagnitude(stick + manual, 1);
            var direction = Quaternion.Euler(0, heading, 0) * new Vector3(movement.x, 0, movement.y);
            if (controller.isGrounded)
            {
                velocity.y = jumpRequested || glideRequested ? 6.6f : -2.2f;
                gliding = glideRequested;
            }
            else
            {
                if (glideRequested)
                    gliding = !gliding;
                velocity.y -= (gliding ? 6f : 18f) * dt;
                if (gliding)
                {
                    velocity.y = Mathf.Max(velocity.y, -1.45f);
                    var position = new Vector2(transform.position.x, transform.position.z);
                    foreach (Vector2 column in Updrafts)
                        if ((position - column).sqrMagnitude < 2.35f * 2.35f && transform.position.y < 6.3f)
                            velocity.y = Mathf.MoveTowards(velocity.y, 4.2f, 15f * dt);
                }
            }
            jumpRequested = glideRequested = false;
            if (gliding && direction.sqrMagnitude < 0.02f)
                direction = Leader.forward * 0.61f;
            float speed = gliding ? 7.4f : 4.8f;
            velocity.x = Mathf.MoveTowards(velocity.x, direction.x * speed, 24f * dt);
            velocity.z = Mathf.MoveTowards(velocity.z, direction.z * speed, 24f * dt);
            CollisionFlags collisions = controller.Move(velocity * dt);
            if ((collisions & CollisionFlags.Above) != 0)
                velocity.y = Mathf.Min(velocity.y, 0f);
            if (controller.isGrounded)
                gliding = false;
            if (direction.sqrMagnitude > 0.01f)
                Leader.rotation = Quaternion.Slerp(Leader.rotation, Quaternion.LookRotation(direction), dt * 13f);

            if (transform.position.y < -9f)
                Respawn();
            Leader.position = transform.position;
            wings[leader].gameObject.SetActive(gliding);
            Follow(dt);
            AnimateAnimals();
            if (windmill) windmill.Rotate(0, 0, 13.75f * dt, Space.World);
            PlaceCamera(1f - Mathf.Exp(-10f * dt));
            Collect(dt);
            if (controller.isGrounded)
                CheckDistrict();
        }

        void ReadTouch()
        {
            if (paused)
                return;
            float pixel = Screen.height / 720f;
            foreach (Touch touch in Input.touches)
            {
                Vector2 position = touch.position;
                if (touch.phase == TouchPhase.Began)
                {
                    float x = position.x / pixel;
                    float y = 720f - position.y / pixel;
                    float screenWidth = Screen.width / pixel;
                    if (x > screenWidth - 175f && x < screenWidth - 25f)
                    {
                        if (y >= 495f && y <= 569f) glideRequested = true;
                        if (y >= 589f && y <= 679f) jumpRequested = true;
                    }
                    if (moveFinger < 0 && position.x < Screen.width * 0.43f && position.y < Screen.height * 0.52f)
                    {
                        moveFinger = touch.fingerId;
                        stickOrigin = position;
                    }
                    else if (lookFinger < 0 && position.x > Screen.width * 0.38f &&
                        position.x < Screen.width - 155f * pixel && position.y < Screen.height - 90f * pixel)
                        lookFinger = touch.fingerId;
                }
                bool ended = touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled;
                if (touch.fingerId == moveFinger)
                {
                    stick = ended ? Vector2.zero : Vector2.ClampMagnitude((position - stickOrigin) / (68f * pixel), 1f);
                    if (ended) moveFinger = -1;
                }
                if (touch.fingerId == lookFinger)
                {
                    if (ended) lookFinger = -1;
                    else if (touch.phase == TouchPhase.Moved) heading += touch.deltaPosition.x * 0.19f * cameraSpeed / pixel;
                }
            }
        }

        void Follow(float dt)
        {
            trail.Enqueue(new Footstep {
                Position = Leader.position, Facing = Leader.rotation, Time = travelTime, Gliding = gliding
            });
            while (trail.Count > 0 && trail.Peek().Time <= travelTime - 0.65f)
                delayedStep = trail.Dequeue();
            Vector3 target = delayedStep.Position;
            Vector3 lateral = delayedStep.Facing * new Vector3(1.05f, 0, 0);
            if (!delayedStep.Gliding && Physics.Raycast(target + lateral + Vector3.up * 0.24f, Vector3.down,
                out RaycastHit landing, 0.55f, 1) && landing.normal.y > 0.65f)
                target = landing.point;
            Vector3 previous = Companion.position;
            float catchUpSpeed = (delayedStep.Gliding ? 9.2f : 6.3f) * dt;
            Vector3 step = Vector3.MoveTowards(previous, target, catchUpSpeed);
            Vector3 shoulder = Vector3.up * 0.48f;
            if (Physics.Linecast(previous + shoulder, step + shoulder, 1))
                step = Vector3.MoveTowards(previous, delayedStep.Position, catchUpSpeed);
            if (!Physics.Linecast(previous + shoulder, step + shoulder, 1))
                Companion.position = step;
            companionPace = Vector3.Distance(previous, Companion.position) / Mathf.Max(dt, 0.001f);
            Companion.rotation = Quaternion.Slerp(Companion.rotation, delayedStep.Facing, dt * 8f);
            wings[1 - leader].gameObject.SetActive(delayedStep.Gliding);
        }

        void PlaceCamera(float blend)
        {
            Vector3 pivot = transform.position + Vector3.up * 0.94f;
            Vector3 offset = Quaternion.Euler(0, heading, 0) * new Vector3(0, 2.26f, -5.2f);
            if (Physics.SphereCast(pivot, 0.17f, offset.normalized, out RaycastHit hit, offset.magnitude, 1))
                offset = offset.normalized * Mathf.Max(0.35f, hit.distance - 0.12f);
            followCamera.transform.position = Vector3.Lerp(followCamera.transform.position, pivot + offset, blend);
            followCamera.transform.LookAt(pivot);
        }

        void Swap()
        {
            bool nextGlider = wings[1 - leader].gameObject.activeSelf;
            int previous = leader;
            leader = 1 - leader;
            MoveController(Leader.position);
            velocity = Vector3.zero;
            gliding = nextGlider;
            ResetTrail();
            wings[previous].gameObject.SetActive(false);
            PlayerPrefs.SetInt(SavePrefix + "Leader", leader);
            PlayerPrefs.Save();
        }

        void Respawn()
        {
            MoveController(checkpoint);
            velocity = Vector3.zero;
            gliding = false;
            Leader.SetPositionAndRotation(checkpoint, Quaternion.identity);
            Companion.SetPositionAndRotation(checkpoint + new Vector3(-1.15f, 0, -1.45f), Quaternion.identity);
            ResetTrail();
        }

        void MoveController(Vector3 position)
        {
            controller.enabled = false;
            transform.position = position;
            controller.enabled = true;
        }

        void ResetTrail()
        {
            trail.Clear();
            delayedStep = new Footstep {
                Position = Companion.position, Facing = Companion.rotation, Time = travelTime, Gliding = false
            };
        }

        void Count(Transform token)
        {
            if (token.name.StartsWith("Feather ")) feathers++;
            else if (token.name.StartsWith("Bell ")) bells++;
            else compass = true;
        }

        void Collect(float dt)
        {
            foreach (var token in collectibles)
            {
                if (!token.gameObject.activeSelf)
                    continue;
                token.Rotate(0, 100f * dt, 0, Space.World);
                if ((token.position - transform.position - Vector3.up * 0.65f).sqrMagnitude > 1.05f * 1.05f)
                    continue;
                Count(token);
                token.gameObject.SetActive(false);
                PlayerPrefs.SetInt(SavePrefix + token.name, 1);
                PlayerPrefs.Save();
                if (reward) reward.Play();
            }
            if (!beaconLit && feathers >= RequiredFeathers && Vector3.Distance(Lighthouse, transform.position) < 2.15f)
            {
                beaconLit = true;
                if (beacon) beacon.enabled = true;
                SaveCheckpoint(Lighthouse + new Vector3(0, 0.35f, -2.3f));
                PlayerPrefs.SetInt(SavePrefix + "Beacon", 1);
                PlayerPrefs.Save();
                ShowNotice("Маяк зажжён!");
                if (reward) reward.Play();
            }
        }

        void CheckDistrict()
        {
            Vector3 here = transform.position;
            if (here.x < -26 && Mathf.Abs(here.z + 3f) < 7f)
                Visit("Market", "Пёстрый рынок", new Vector3(-28, 0.3f, -3));
            else if (here.x > 26 && Mathf.Abs(here.z + 3f) < 7f)
                Visit("Hill", "Смотровой холм", new Vector3(28, 0.3f, -3));
            else if (here.z < -26 && Mathf.Abs(here.x) < 9f)
                Visit("Terraces", "Яблоневые террасы", new Vector3(0, 0.3f, -28));
        }

        void Visit(string id, string name, Vector3 safePoint)
        {
            if (PlayerPrefs.GetInt(SavePrefix + id) == 1)
                return;
            SaveCheckpoint(safePoint);
            PlayerPrefs.SetInt(SavePrefix + id, 1);
            PlayerPrefs.Save();
            ShowNotice(name + " · ищи золотой колокольчик");
        }

        void SaveCheckpoint(Vector3 value)
        {
            checkpoint = value;
            PlayerPrefs.SetFloat(SavePrefix + "CheckpointX", value.x);
            PlayerPrefs.SetFloat(SavePrefix + "CheckpointY", value.y);
            PlayerPrefs.SetFloat(SavePrefix + "CheckpointZ", value.z);
        }

        void ShowNotice(string value)
        {
            notice = value;
            noticeUntil = Time.time + 4f;
        }

        void OnGUI()
        {
            if (hud == null)
                CreateStyles();
            float scale = Screen.height / 720f;
            float width = Screen.width / scale;
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            string goal = beaconLit ? "Маяк зажжён" : feathers >= RequiredFeathers ? "Зажги маяк" : $"Перья {feathers}/{RequiredFeathers}";
            GUI.Label(new Rect(24, 20, 422, 47), $"{goal}    Колокольчики {bells}/6    Компас {(compass ? "✓" : "—")}", hud);
            if (GUI.Button(new Rect(width - 245, 20, 146, 48), leader == 0 ? "Капибара" : "Енот", button) && !paused)
                Swap();
            if (GUI.Button(new Rect(width - 86, 20, 62, 48), "Ⅱ", button))
                SetPaused(!paused);
            if (paused)
                DrawPause(width);
            else
            {
                GUI.Box(new Rect(34, 565, 150, 120), "Движение", button);
                if (moveFinger >= 0)
                    GUI.Box(new Rect(91 + stick.x * 42, 605 - stick.y * 42, 36, 36), "●", button);
                if (GUI.Button(new Rect(width - 175, 495, 150, 74), gliding ? "Сложить" : "Планер", button) && !Application.isMobilePlatform)
                    glideRequested = true;
                if (GUI.Button(new Rect(width - 175, 589, 150, 90), "Прыжок", button) && !Application.isMobilePlatform)
                    jumpRequested = true;
                if (Time.time < noticeUntil)
                    GUI.Label(new Rect(width / 2 - 220, 80, 440, 45), notice, hud);
            }
            GUI.matrix = previous;
        }

        void CreateStyles()
        {
            hudBackground = new Texture2D(1, 1);
            hudBackground.SetPixel(0, 0, new Color(0.055f, 0.11f, 0.16f, 0.85f));
            hudBackground.Apply();
            hud = new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleCenter };
            hud.normal.textColor = Color.white;
            hud.normal.background = hudBackground;
            button = new GUIStyle(GUI.skin.button) { fontSize = 22 };
        }

        void OnDestroy()
        {
            if (hudBackground) Destroy(hudBackground);
        }
    }
}
