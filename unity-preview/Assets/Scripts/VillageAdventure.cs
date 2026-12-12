using System.Collections.Generic;
using UnityEngine;

namespace WindyIslands.Preview
{
    public sealed partial class VillageAdventure : MonoBehaviour
    {
        const string SavePrefix = "WindyIslands.Adventure.";
        const int RequiredFeathers = 6;
        const float HudTouchBoundary = 86f;
        static readonly Vector3 Lighthouse = new Vector3(0, 0, 30.3f);
        static readonly Vector2[] Updrafts = { new Vector2(13, 8.8f), new Vector2(-12.8f, 4.7f) };

        [SerializeField] Transform[] animals;
        [SerializeField] GliderPack[] wings;
        [SerializeField] Transform[] collectibles;
        [SerializeField] Transform[] outfits;
        [SerializeField] VillageResident[] residents;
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
            public bool Airborne;
        }

        readonly Queue<Footstep> trail = new Queue<Footstep>();
        CharacterController controller;
        UprightAnimal[] uprightAnimals;
        Footstep delayedStep;
        const string ResumeKey = SavePrefix + "ResumePointV1";
        [System.Serializable]
        sealed class ResumePoint
        {
            public int version;
            public Vector3 position;
            public float facing, heading, pitch;
        }
        Vector3 lastGround;
        float lastFacing;
        float nextAutosave;
        string previousResume;
        bool canContinue;
        Vector3 checkpoint;
        Vector3 velocity;
        float heading;
        float pitch = 23.5f;
        float orbitDistance;
        Vector2 lastLook;
        int altitudeFinger = -1;
        int altitudeInput;
        bool pulseRequested;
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

        public void Configure(Transform[] models, GliderPack[] gliders, Transform[] goals, Transform[] costumes, VillageResident[] villageResidents,
            Transform sails, Light lighthouse, AudioSource soundtrack, AudioSource chime, Camera camera, Vector3 spawn)
        {
            animals = models;
            wings = gliders;
            collectibles = goals;
            outfits = costumes;
            residents = villageResidents;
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
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            controller = gameObject.AddComponent<CharacterController>();
            gameObject.layer = 2;
            uprightAnimals = System.Array.ConvertAll(animals, animal => animal.GetComponent<UprightAnimal>());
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
            LoadExpeditions();
            CreateWindChapter();
            LoadAppearanceAndSettings();
            RestoreJourney();
            PlaceCamera(1f);
            SetPaused(true);
            StartCoroutine(CheckUnityUpdate());
        }

        void Update()
        {
            ReadTouch();
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton7))
            {
                if (wardrobeOpen) SetPaused(false);
                else if (settingsOpen) OpenSettings(false);
                else
                {
                    if (paused) ResumeAdventure();
                    else SetPaused(true);
                }
            }
            if (paused)
            {
                NavigateMenu();
                if (wardrobeOpen)
                    FrameOutfit();
                return;
            }
            if (Input.GetKeyDown(KeyCode.Tab))
                Swap();
            jumpRequested |= Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.JoystickButton0);
            glideRequested |= Input.GetKeyDown(KeyCode.G) || Input.GetKeyDown(KeyCode.JoystickButton1);
            if (Input.GetKeyDown(KeyCode.JoystickButton5) || Input.GetKeyDown(KeyCode.JoystickButton3))
                Swap();
            heading += ((Input.GetKey(KeyCode.E) ? 1 : 0) - (Input.GetKey(KeyCode.Q) ? 1 : 0)) * 100f * cameraSpeed * Time.deltaTime;
            if (!Application.isMobilePlatform && Input.GetMouseButton(1))
                RotateView(new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 16f);
            pulseRequested |= Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.JoystickButton2);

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
                float previousVerticalSpeed = velocity.y;
                velocity.y -= (gliding ? 6f : 18f) * dt;
                if (gliding)
                {
                    int lift = FlightButtonInput() + (Input.GetKey(KeyCode.R) || Input.GetKey(KeyCode.JoystickButton4) ? 1 : 0)
                        - (Input.GetKey(KeyCode.C) || Input.GetKey(KeyCode.JoystickButton6) ? 1 : 0);
                    velocity.y = Mathf.Max(velocity.y, -1.45f);
                    var position = new Vector2(transform.position.x, transform.position.z);
                    foreach (Vector2 column in Updrafts)
                        if ((position - column).sqrMagnitude < 2.35f * 2.35f && transform.position.y < 6.3f)
                            velocity.y = Mathf.MoveTowards(velocity.y, 4.2f, 15f * dt);
                    if (lift != 0)
                    {
                        velocity.y = SteerAltitude(previousVerticalSpeed, lift, dt);
                    }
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
                Respawn(CurrentIsland >= 0 ? ExpeditionEntry(CurrentIsland) : checkpoint);
            Leader.position = transform.position;
            wings[leader].SetDeployed(gliding);
            Vector3 previousCompanion = Companion.position;
            Follow(dt);
            uprightAnimals[leader].Animate(dt, new Vector2(velocity.x, velocity.z).magnitude, !controller.isGrounded, gliding);
            Vector3 companionTravel = Companion.position - previousCompanion;
            uprightAnimals[1 - leader].Animate(dt, new Vector2(companionTravel.x, companionTravel.z).magnitude / Mathf.Max(dt, .001f),
                delayedStep.Airborne, delayedStep.Gliding);
            uprightAnimals[leader].PlaceFeet(dt, controller.isGrounded && !gliding);
            uprightAnimals[1 - leader].PlaceFeet(dt, !delayedStep.Airborne && !delayedStep.Gliding);
            if (windmill) windmill.Rotate(0, 0, 13.75f * dt, Space.World);
            PlaceCamera(1f - Mathf.Exp(-10f * dt));
            UpdateWindChapter();
            UpdateExpeditions();
            Collect(dt);
            if (controller.isGrounded)
            {
                lastGround = transform.position;
                lastFacing = Leader.eulerAngles.y;
                CheckDistrict();
            }
            if (Time.unscaledTime >= nextAutosave) SaveJourney();
        }

        void ReadTouch()
        {
            if (paused)
                return;
            float pixel = Screen.height / 720f;
            if (Input.touchCount == 0) ResetTouch();
            for (int i = 0; i < Input.touchCount; i++)
                HandleTouch(Input.GetTouch(i), pixel);
        }

        void HandleTouch(Touch touch, float pixel)
        {
            Vector2 position = touch.position;
            if (touch.phase == TouchPhase.Began)
            {
                float x = position.x / pixel;
                float y = 720f - position.y / pixel;
                float screenWidth = Screen.width / pixel;
                Vector2 point = new Vector2(x, y);
                if (touch.fingerId == lookFinger) lookFinger = -1;
                if (touch.fingerId == moveFinger) { moveFinger = -1; stick = Vector2.zero; }
                if (touch.fingerId == altitudeFinger) { altitudeFinger = -1; altitudeInput = 0; }
                if (ExpeditionTouch(point, screenWidth)) return;
                if (PulseRect(screenWidth).Contains(point)) { pulseRequested = true; return; }
                if (gliding && (LiftRect(screenWidth, true).Contains(point) || LiftRect(screenWidth, false).Contains(point)))
                {
                    altitudeFinger = touch.fingerId;
                    altitudeInput = LiftRect(screenWidth, true).Contains(point) ? 1 : -1;
                    return;
                }
                if (y < HudTouchBoundary) return;
                if (Vector2.Distance(point, JumpPosition(screenWidth)) <= 53f) { jumpRequested = true; return; }
                if (Vector2.Distance(point, GlidePosition(screenWidth)) <= 53f) { glideRequested = true; return; }
                if (moveFinger < 0 && position.x < Screen.width * 0.43f && position.y < Screen.height * 0.52f)
                {
                    moveFinger = touch.fingerId;
                    stickOrigin = position;
                }
                else if (lookFinger < 0 && position.x >= Screen.width * 0.43f &&
                    position.y < Screen.height - HudTouchBoundary * pixel)
                {
                    lookFinger = touch.fingerId;
                    lastLook = position;
                }
            }
            bool ended = touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled;
            if (touch.fingerId == altitudeFinger && (ended || !gliding))
            {
                altitudeFinger = -1;
                altitudeInput = 0;
            }
            if (touch.fingerId == moveFinger)
            {
                stick = ended ? Vector2.zero : Vector2.ClampMagnitude((position - stickOrigin) / (53f * pixel), 1f);
                if (ended) moveFinger = -1;
            }
            if (touch.fingerId == lookFinger)
            {
                if (ended) lookFinger = -1;
                else if (touch.phase == TouchPhase.Moved)
                {
                    RotateView((position - lastLook) / pixel);
                    lastLook = position;
                }
            }
        }

        int FlightButtonInput()
        {
            if (Application.isMobilePlatform || !Input.GetMouseButton(0)) return altitudeInput;
            float scale = Screen.height / 720f;
            float width = Screen.width / scale;
            var point = new Vector2(Input.mousePosition.x / scale, 720f - Input.mousePosition.y / scale);
            if (LiftRect(width, true).Contains(point)) return 1;
            return LiftRect(width, false).Contains(point) ? -1 : 0;
        }

        float SteerAltitude(float speed, int input, float dt)
        {
            float headroom = start.y + 10f - transform.position.y;
            float target = input > 0 ? Mathf.Clamp(headroom * 2f, 0f, 3.7f) : -4f;
            return Mathf.MoveTowards(speed, target, 14f * dt);
        }

        void RotateView(Vector2 delta)
        {
            // A discontinuous sample can follow an Android surface or orientation change.
            if (delta.sqrMagnitude > 180f * 180f) return;
            heading = Mathf.Repeat(heading + delta.x * .16f * cameraSpeed, 360f);
            pitch = Mathf.Clamp(pitch - delta.y * .12f * cameraSpeed, 8f, 68f);
        }

        void ResetTouch()
        {
            moveFinger = lookFinger = altitudeFinger = -1;
            stick = Vector2.zero;
            altitudeInput = 0;
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused)
            {
                ResetTouch();
                jumpRequested = glideRequested = pulseRequested = false;
            }
        }

        static readonly Vector3[] FormationSlots = {
            new Vector3(1.15f, 0, -.25f), new Vector3(-1.15f, 0, -.25f),
            Vector3.back * 1.35f, Vector3.forward * 1.35f
        };

        static float HorizontalDistance(Vector3 a, Vector3 b) =>
            new Vector2(a.x - b.x, a.z - b.z).magnitude;

        void Follow(float dt)
        {
            trail.Enqueue(new Footstep {
                Position = Leader.position, Facing = Leader.rotation, Time = travelTime, Gliding = gliding, Airborne = !controller.isGrounded
            });
            while (trail.Count > 0 && trail.Peek().Time <= travelTime - 0.65f)
                delayedStep = trail.Dequeue();
            Vector3 previous = Companion.position;
            Vector3 target = delayedStep.Position;
            bool found = false;
            foreach (Vector3 offset in FormationSlots)
            {
                Vector3 candidate = delayedStep.Position + delayedStep.Facing * offset;
                if (!delayedStep.Airborne)
                {
                    if (!Physics.Raycast(candidate + Vector3.up * .6f, Vector3.down, out var floor, 1.3f, 1,
                        QueryTriggerInteraction.Ignore) || floor.normal.y < .68f) continue;
                    candidate = floor.point;
                }
                if (HorizontalDistance(candidate, Leader.position) < .85f ||
                    Physics.CheckCapsule(candidate + Vector3.up * .31f, candidate + Vector3.up * 1.04f,
                        .25f, 1, QueryTriggerInteraction.Ignore)) continue;
                target = candidate;
                found = true;
                break;
            }
            // In a narrow passage follow the cleared trail, leaving the last step free for the leader.
            if (found || HorizontalDistance(target, Leader.position) >= .95f)
            {
                Vector3 step = Vector3.MoveTowards(previous, target, (delayedStep.Gliding ? 10f : 7f) * dt);
                Vector3 delta = step - previous;
                if ((HorizontalDistance(step, Leader.position) >= .80f ||
                     HorizontalDistance(step, Leader.position) > HorizontalDistance(previous, Leader.position)) &&
                    !Physics.SphereCast(previous + Vector3.up * .6f, .23f, delta.normalized,
                        out _, delta.magnitude, 1, QueryTriggerInteraction.Ignore))
                    Companion.position = step;
            }
            Companion.rotation = Quaternion.Slerp(Companion.rotation, delayedStep.Facing, dt * 8f);
            wings[1 - leader].SetDeployed(delayedStep.Gliding);
        }

        void PlaceCamera(float blend)
        {
            Vector3 pivot = transform.position + Vector3.up * 0.94f;
            Quaternion rotation = Quaternion.Euler(pitch, heading, 0);
            Vector3 back = rotation * Vector3.back;
            float distance = 5.67f * Mathf.Lerp(1f, .60f, cameraZoom);
            if (Physics.SphereCast(pivot, .17f, back, out RaycastHit hit, distance, 1, QueryTriggerInteraction.Ignore))
                distance = Mathf.Max(.05f, hit.distance - .08f);
            // Smooth extension along the orbit ray. Crossing the pivot used to flip LookAt.
            orbitDistance = distance < orbitDistance ? distance : Mathf.Lerp(orbitDistance, distance, blend);
            followCamera.transform.SetPositionAndRotation(pivot + back * orbitDistance, rotation);
        }

        void Swap()
        {
            bool nextGlider = wings[1 - leader].Deployed;
            int previous = leader;
            leader = 1 - leader;
            MoveController(Leader.position);
            velocity = Vector3.zero;
            gliding = nextGlider;
            ResetTrail();
            wings[previous].ResetPack();
            PlayerPrefs.SetInt(SavePrefix + "Leader", leader);
            PlayerPrefs.Save();
        }

        void Respawn(Vector3 destination)
        {
            lastGround = destination;
            lastFacing = 0f;
            MoveController(destination);
            velocity = Vector3.zero;
            gliding = false;
            foreach (GliderPack wing in wings) wing.ResetPack();
            Leader.SetPositionAndRotation(destination, Quaternion.identity);
            Companion.SetPositionAndRotation(destination + new Vector3(-1.15f, 0, -1.45f), Quaternion.identity);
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
            else if (token.name.StartsWith("Apple ")) apples++;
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
                if (token.name.StartsWith("Apple "))
                    ShowNotice(apples == AppleGoal ? "Открыт комплект «Праздник урожая»!" : $"Яблоки · {apples}/{AppleGoal}");
                token.gameObject.SetActive(false);
                PlayerPrefs.SetInt(SavePrefix + token.name, 1);
                PlayerPrefs.Save();
                if (reward) reward.Play();
            }
            if (!beaconLit && knotsFreed == KnotSites.Length && feathers >= RequiredFeathers && Vector3.Distance(Lighthouse, transform.position) < 2.15f)
            {
                beaconLit = true;
                if (beacon) beacon.enabled = true;
                SaveCheckpoint(Lighthouse + new Vector3(0, 0.35f, -2.3f));
                PlayerPrefs.SetInt(SavePrefix + "Beacon", 1);
                PlayerPrefs.Save();
                ShowNotice("Маяк зажжён! Открыт «Ночной обход»");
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

        void RestoreJourney()
        {
            // Earlier versions saved quests immediately and only recorded positions at checkpoints.
            canContinue = PlayerPrefs.HasKey(SavePrefix + "CheckpointX") || beaconLit || knotsFreed > 0 ||
                hoopMask != 0 || feathers + bells + apples > 0 || compass;
            previousResume = PlayerPrefs.GetString(ResumeKey, "");
            ResumePoint saved = null;
            if (previousResume.Length > 0)
            {
                try { saved = JsonUtility.FromJson<ResumePoint>(previousResume); }
                catch (System.ArgumentException) { /* Recover at the last checkpoint. */ }
            }
            if (saved == null || saved.version != 1 || !float.IsFinite(saved.position.sqrMagnitude) ||
                !float.IsFinite(saved.facing) || !float.IsFinite(saved.heading) || !float.IsFinite(saved.pitch))
            {
                Respawn(canContinue ? checkpoint : start);
                return;
            }
            canContinue = true;
            Respawn(saved.position);
            lastFacing = saved.facing;
            Leader.rotation = Quaternion.Euler(0f, lastFacing, 0f);
            heading = saved.heading;
            pitch = Mathf.Clamp(saved.pitch, 8f, 68f);
        }

        void SaveJourney()
        {
            if (!played || !controller) return;
            nextAutosave = Time.unscaledTime + 15f;
            string json = JsonUtility.ToJson(new ResumePoint {
                version = 1, position = lastGround, facing = lastFacing, heading = heading, pitch = pitch
            });
            if (json != previousResume)
            {
                PlayerPrefs.SetString(ResumeKey, json);
                PlayerPrefs.Save();
                previousResume = json;
            }
            canContinue = true;
        }

        void OnApplicationPause(bool suspended)
        {
            if (suspended) SaveJourney();
        }

        void OnApplicationQuit() => SaveJourney();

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

    }
}
