using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Rating5
{
    public class GameplayController : MonoBehaviour
    {
        public DifficultySettings[] settings;   // urutan: Easy, Medium, Hard (opsional, ada fallback)
        public Skin skin;

        [Header("Audio")]
        public AudioClip bgmGameplay;
        public AudioClip ambientMotor;
        public AudioClip looseClip;
        public AudioClip victoryClip;
        public AudioClip ambulanceClip;
        public AudioClip boostClip;
        public AudioClip crashClip;
        public AudioClip policeClip;
        public AudioClip contractionClip;
        public AudioClip bumilFullClip;
        public AudioClip collectClip;
        public AudioClip clickClip;
        public AudioClip[] hornClips;

        // ---------- konstanta dunia ----------
        const float PlayerY = -3.5f, TopY = 7.8f, BottomY = -7.5f;
        const float RoadW = 8f;
        const float GroundW = 18.6f; // lebar full ground.png agar 4 lajur aspal pas dengan LaneX
        const float Px = GroundW / 198f;                      // unit per piksel gambar 198x162
        const float TileOffY = (85.2f - 81f) * (GroundW / 198f); // pusat jalan horizontal berada sedikit di bawah pusat tile
        const float SideX = 5.2f;    // posisi mobil yang minggir (trotoar/bahu jalan)
        static readonly float[] LaneX = { -3f, -1f, 1f, 3f };
        static readonly Color ColBg = new Color(0.08f, 0.08f, 0.09f);
        static readonly Color ColGreen = new Color(0.2f, 0.9f, 0.3f);
        static readonly Color ColYellow = new Color(1f, 0.85f, 0.1f);
        static readonly Color ColYellowDim = new Color(0.35f, 0.3f, 0.05f);
        static readonly Color ColRed = new Color(0.95f, 0.15f, 0.15f);

        enum State { Playing, Arriving, Paused, CallFriends, Over, Complete }
        enum PoliceState { Far, Near }
        enum Kind { Car, Boost, Bubble, Rage, Light, CrossCar }

        class Att { public SpriteRenderer sr; public float ox, oy; }

        class Particle
        {
            public SpriteRenderer sr;
            public Transform t;
            public float vx, vy, age, life, startScale;
        }

        class ChatBubble
        {
            public SpriteRenderer sr;
            public Transform target;
            public Vector3 offset;
            public float age;
        }

        class Ent
        {
            public Transform t;
            public SpriteRenderer sr, extra;
            public Kind kind;
            public Vector2 half;
            public float ownSpeed, vx, startY, slowT;
            public bool ghost, flee, passed, crossSpawned;
            public int fleeDir, lightState; // 0 hijau, 1 kuning berkedip, 2 merah
            public List<Att> atts;          // objek yang menempel (peta perempatan, overlay lampu)
            public SpriteRenderer[] lampSrs; // 3 lampu tiang lengan + 3 lampu tiang kecil
        }

        DifficultySettings cfg;
        State state;
        PoliceState police;
        readonly List<Ent> ents = new List<Ent>();

        // formasi panah 3 baris ojol pelindung Mulyono
        static readonly Vector2[] OjolArrowOffsets =
        {
            new Vector2( 0.00f,  1.65f), // Baris 1 (ujung panah)
            new Vector2(-1.00f,  0.55f), // Baris 2 kiri
            new Vector2( 1.00f,  0.55f), // Baris 2 kanan
            new Vector2(-1.85f, -0.60f), // Baris 3 kiri
            new Vector2( 1.85f, -0.60f), // Baris 3 kanan
        };

        // dunia
        SpriteRenderer playerSr, shieldSr, policeSr, ambSr, tileA, tileB, endTileSr;
        readonly List<SpriteRenderer> ojolFriends = new List<SpriteRenderer>();
        readonly List<Transform> dashes = new List<Transform>();
        readonly List<Transform> lamps = new List<Transform>();
        readonly List<Particle> parts = new List<Particle>();
        readonly List<ChatBubble> chats = new List<ChatBubble>();
        float groundH = 12f;
        const int DashPerLine = 6;
        const float DashSpacing = 2.5f;
        const int LampPerSide = 4;
        const float LampSpacing = 4.6f;

        // audio
        AudioSource bgmSrc, motorSrc, sfxSrc, ambSrc, policeSrc, contractionSrc;
        float hornCooldown;

        // status
        int lane = 1;
        float playerX;
        float distance, timeLeft, elapsed, iframe, boostT, slowT, recoverT, ambTimer;
        float rage, rageTimer, rageAccum, smokeCooldown, ngantukTimer = 4f;
        float callFriendsTimer, callFriendsQteTimer, tugValue, tugShake;
        bool callFriendsUsed;
        string pendingOverReason = "";
        float nextRandomBoostTime, nextRandomAmbTime;
        float bumilTolerance, bumilFlash;
        bool rageDue, boostDue, ambDue, wasRageActive;
        float spawnAccum;
        int nextEvent;
        List<TimelineEvent> timeline;
        int violations, collisions, stars;
        string overReason = "";

        // ======================================================
        void Start()
        {
            Time.timeScale = 1f;
            int idx = (int)GameSession.difficulty;
            if (settings != null && settings.Length > idx && settings[idx] != null) cfg = settings[idx];
            else cfg = DifficultySettings.CreateDefault(GameSession.difficulty);

            if (skin == null) skin = GetComponent<Skin>();
            if (skin == null) skin = gameObject.AddComponent<Skin>();
            LoadDefaultArt();

            var cam = Camera.main;
            if (cam == null)
            {
                var cg = new GameObject("Main Camera");
                cg.tag = "MainCamera";
                cam = cg.AddComponent<Camera>();
            }
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.transform.position = new Vector3(0, 0, -10);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = ColBg;

            BuildWorld();
            SetupAudio();

            state = State.Playing;
            playerX = LaneX[lane];
            timeLeft = cfg.timeLimit;
            police = PoliceState.Near;
            recoverT = cfg.startChaseTime;
            spawnAccum = -cfg.startSafeDistance;
            rageAccum = cfg.rageSpawnInterval * 0.5f;
            nextRandomBoostTime = cfg.boostUnlockTime + Random.Range(0f, 5f);
            nextRandomAmbTime = cfg.ambulanceUnlockTime + Random.Range(0f, 5f);

            timeline = new List<TimelineEvent>(cfg.timeline ?? DifficultySettings.DefaultTimeline());
            timeline.Sort((a, b) => a.time.CompareTo(b.time));
            nextEvent = 0;
        }

        void BuildWorld()
        {
            if (skin.roadTile != null)
            {
                Vector2 rb = skin.roadTile.bounds.size;
                groundH = GroundW * (rb.y / rb.x);
                tileA = Box.Make("RoadA", Color.white, new Vector2(GroundW, groundH), Vector3.zero, 0, skin.roadTile);
                tileB = Box.Make("RoadB", Color.white, new Vector2(GroundW, groundH), Vector3.zero, 0, skin.roadTile);
                // tirai gelap di kiri & kanan map agar objek di luar map (misal mobil perempatan) tidak terlihat
                Box.Make("MaskL", ColBg, new Vector2(30f, 30f), new Vector3(-(GroundW * 0.5f + 15f), 0f, 0f), 10);
                Box.Make("MaskR", ColBg, new Vector2(30f, 30f), new Vector3(GroundW * 0.5f + 15f, 0f, 0f), 10);
            }
            else
            {
                Box.Make("SidewalkL", new Color(0.55f, 0.55f, 0.5f), new Vector2(1.2f, 16f), new Vector3(-RoadW / 2f - 0.6f, 0, 0), 0, skin.sidewalk);
                Box.Make("SidewalkR", new Color(0.55f, 0.55f, 0.5f), new Vector2(1.2f, 16f), new Vector3(RoadW / 2f + 0.6f, 0, 0), 0, skin.sidewalk);
                Box.Make("Road", new Color(0.2f, 0.2f, 0.22f), new Vector2(RoadW, 16f), Vector3.zero, 0);
                for (int line = 0; line < 3; line++)
                {
                    float x = -2f + line * 2f;
                    for (int i = 0; i < DashPerLine; i++)
                    {
                        var sr = Box.Make("Dash", new Color(0.9f, 0.9f, 0.9f), new Vector2(0.12f, 1f), new Vector3(x, 0, 0), 1);
                        dashes.Add(sr.transform);
                    }
                }
            }

            playerSr = Box.Make("Player", new Color(0.2f, 0.85f, 0.3f), new Vector2(0.75f, 1.5f), new Vector3(LaneX[lane], PlayerY, 0), 2, skin.player);
            shieldSr = Box.Make("Shield", new Color(0.3f, 0.9f, 1f, 0.7f), new Vector2(1.9f, 1.9f), new Vector3(LaneX[lane], PlayerY, 0), 2, skin.shield);
            shieldSr.gameObject.SetActive(false);
            policeSr = Box.Make("Police", new Color(0.15f, 0.3f, 1f), new Vector2(1.1f, 2.0f), new Vector3(LaneX[lane], -8.5f, 0), 2, skin.police);
            ambSr = Box.Make("Ambulance", Color.white, new Vector2(1.1f, 2.1f), new Vector3(LaneX[lane], PlayerY + 2.5f, 0), 2, skin.ambulance);
            ambSr.gameObject.SetActive(false);

            for (int i = 0; i < OjolArrowOffsets.Length; i++)
            {
                var fsr = Box.Make("OjolFriend_" + i, new Color(0.2f, 0.85f, 0.3f), new Vector2(0.75f, 1.5f), new Vector3(LaneX[lane], PlayerY - 4f, 0), 2, skin.player);
                fsr.gameObject.SetActive(false);
                ojolFriends.Add(fsr);
            }

            if (skin.streetLamps != null && skin.streetLamps.Length > 0)
            {
                for (int side = 0; side < 2; side++)
                {
                    float x = side == 0 ? -5.1f : 5.1f;
                    for (int i = 0; i < LampPerSide; i++)
                    {
                        var spr = skin.streetLamps[i % skin.streetLamps.Length];
                        var sr = Box.Make("StreetLamp", Color.white, new Vector2(3.0f, 1.0f), new Vector3(x, 0, 0), 3, spr);
                        if (side == 1) sr.flipX = true;
                        lamps.Add(sr.transform);
                    }
                }
            }
        }

        static float Mod(float a, float b) { return a - b * Mathf.Floor(a / b); }

        // ======================================================
        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                if (state == State.Playing) { state = State.Paused; Time.timeScale = 0f; SetAudioPaused(true); }
                else if (state == State.Paused) Resume();
            }
            if (state == State.CallFriends)
            {
                UpdateCallFriendsQte(kb, Time.deltaTime);
                return;
            }
            if (state != State.Playing && state != State.Arriving) return;

            float dt = Time.deltaTime;

            if (state == State.Playing && kb != null)
            {
                if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) lane = Mathf.Max(0, lane - 1);
                if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) lane = Mathf.Min(3, lane + 1);
                if (kb.spaceKey.wasPressedThisFrame && rage >= 1f && rageTimer <= 0f) ActivateRage();
            }

            iframe = Mathf.Max(0, iframe - dt);
            boostT = Mathf.Max(0, boostT - dt);
            slowT = Mathf.Max(0, slowT - dt);
            ambTimer = Mathf.Max(0, ambTimer - dt);
            rageTimer = Mathf.Max(0, rageTimer - dt);
            callFriendsTimer = Mathf.Max(0, callFriendsTimer - dt);
            bumilFlash = Mathf.Max(0, bumilFlash - dt);
            if (state == State.Playing)
                bumilTolerance = Mathf.Max(0f, bumilTolerance - cfg.bumilDecayPerSec * dt);

            float slowMul = 1f;
            if (slowT > 0f) slowMul = Mathf.Lerp(cfg.slowFactor, 1f, 1f - slowT / cfg.slowDuration);
            float boostMul = boostT > 0f ? cfg.boostMultiplier : 1f;
            float rageMul = rageTimer > 0f ? cfg.rageSpeedMultiplier : 1f;
            elapsed += dt;
            float speed = cfg.baseSpeed * SpeedRamp() * slowMul * boostMul * rageMul;

            if (state == State.Playing)
            {
                distance = Mathf.Min(cfg.targetDistance, distance + speed * dt);
                if (cfg.hasTimer)
                {
                    timeLeft -= dt;
                    if (timeLeft <= 0f) { timeLeft = 0f; EndGame("Waktu habis! Ibu melahirkan di jalan..."); return; }
                    if (contractionSrc != null)
                    {
                        if (timeLeft <= 20f && !contractionSrc.isPlaying) contractionSrc.Play();
                        else if (timeLeft > 20f && contractionSrc.isPlaying) contractionSrc.Stop();
                    }
                }
            }

            hornCooldown = Mathf.Max(0f, hornCooldown - dt);
            ScrollRoad();
            if (state == State.Playing) SpawnLogic(speed, dt);
            UpdateEntities(speed, dt);
            if (state != State.Playing && state != State.Arriving) return;
            if (state == State.Playing) RunTimeline(); // setelah UpdateEntities agar peta perempatan sejajar fase ground
            UpdatePlayerVisual(dt);
            SpawnExhaustParticles(speed, dt);
            UpdateParticles(dt);
            UpdateChats(dt);
            UpdatePolice(dt);

            if (state == State.Playing && distance >= cfg.targetDistance)
            {
                if (skin.endMap != null && tileA != null)
                {
                    state = State.Arriving;
                    // saat mulai masuk garis finish: semua kendaraan jadi ghost & langsung mengebut ke depan
                    for (int i = 0; i < ents.Count; i++)
                    {
                        var e = ents[i];
                        if (e.kind == Kind.Car || e.kind == Kind.CrossCar)
                        {
                            e.ghost = true;
                            e.flee = false;
                        }
                    }
                    float yA = -Mod(distance, groundH);
                    int n = Mathf.CeilToInt((TopY + groundH * 0.5f - yA) / groundH);
                    float ey = yA + n * groundH;
                    endTileSr = Box.Make("EndMap", Color.white, new Vector2(GroundW, groundH), new Vector3(0f, ey, -0.02f), 0, skin.endMap);
                }
                else
                {
                    Complete();
                }
            }
            else if (state == State.Arriving && endTileSr != null)
            {
                var ep = endTileSr.transform.position;
                ep.y -= speed * dt;
                if (ep.y <= 0f)
                {
                    ep.y = 0f;
                    endTileSr.transform.position = ep;
                    Complete();
                    return;
                }
                endTileSr.transform.position = ep;
            }
        }

        // ------------------------------------------------------
        void ScrollRoad()
        {
            if (tileA != null)
            {
                float yA = -Mod(distance, groundH);
                tileA.transform.position = new Vector3(0, yA, 0);
                tileB.transform.position = new Vector3(0, yA + groundH, 0);
            }
            else
            {
                float span = DashSpacing * DashPerLine;
                for (int i = 0; i < dashes.Count; i++)
                {
                    int k = i % DashPerLine;
                    var p = dashes[i].position;
                    p.y = TopY - Mod(k * DashSpacing + distance, span);
                    dashes[i].position = p;
                }
            }

            if (lamps.Count > 0)
            {
                float lspan = LampSpacing * LampPerSide;
                for (int i = 0; i < lamps.Count; i++)
                {
                    int k = i % LampPerSide;
                    var p = lamps[i].position;
                    p.y = TopY - Mod(k * LampSpacing + distance, lspan);
                    lamps[i].position = p;
                    if (skin.intersectionMap != null)
                    {
                        bool hide = false;
                        for (int j = 0; j < ents.Count; j++)
                            if (ents[j].kind == Kind.Light && Mathf.Abs(p.y - ents[j].t.position.y) < 5.6f) { hide = true; break; }
                        lamps[i].gameObject.SetActive(!hide);
                    }
                }
            }
        }

        // ------------------------------------------------------
        float Ramp01() { return cfg.rampDuration <= 0f ? 1f : Mathf.Clamp01(elapsed / cfg.rampDuration); }
        float SpeedRamp() { return 1f + cfg.maxSpeedBonus * Ramp01(); }
        float DensityRamp() { return cfg.maxDensityBonus * Ramp01(); }
        float ObstacleBonus() { return (cfg.hasWanted ? cfg.obstacleBonus[Mathf.Clamp(stars, 0, cfg.obstacleBonus.Length - 1)] : 0f) + DensityRamp(); }
        float PoliceBonus() { return cfg.hasWanted ? cfg.policeSpeedBonus[Mathf.Clamp(stars, 0, cfg.policeSpeedBonus.Length - 1)] : 0f; }

        bool LightActive()
        {
            for (int i = 0; i < ents.Count; i++)
                if (ents[i].kind == Kind.Light && !ents[i].passed) return true;
            return false;
        }

        // Event terjadwal (lampu merah, ambulans, boost) sesuai cfg.timeline
        void RunTimeline()
        {
            while (nextEvent < timeline.Count && elapsed >= timeline[nextEvent].time)
            {
                switch (timeline[nextEvent].type)
                {
                    case TimelineEventType.RedLight: SpawnLight(); break;
                    case TimelineEventType.Ambulance: SpawnBuff(Kind.Bubble); break;
                    case TimelineEventType.Boost: SpawnBuff(Kind.Boost); break;
                }
                nextEvent++;
            }
        }

        void SpawnLogic(float speed, float dt)
        {
            // selama event lampu merah, jalan dikosongkan agar fokus ke boost & lampu
            if (LightActive()) { spawnAccum = -8f; return; }

            if (rage < 1f && rageTimer <= 0f)
            {
                rageAccum += dt;
                if (rageAccum >= cfg.rageSpawnInterval) { rageAccum = 0f; rageDue = true; }
            }
            if (elapsed >= nextRandomBoostTime)
            {
                boostDue = true;
                nextRandomBoostTime = elapsed + Random.Range(cfg.boostMinInterval, cfg.boostMaxInterval);
            }
            if (elapsed >= nextRandomAmbTime)
            {
                ambDue = true;
                nextRandomAmbTime = elapsed + Random.Range(cfg.ambulanceMinInterval, cfg.ambulanceMaxInterval);
            }

            spawnAccum += speed * dt;
            float gap = cfg.spawnGap / (1f + ObstacleBonus());
            if (spawnAccum >= gap)
            {
                spawnAccum -= gap;
                SpawnRow();
            }
        }

        Ent NewEnt(Kind k, float x, float y, Vector2 size, Color col, Sprite spr, int order, float ownSpeed = 0f)
        {
            var sr = Box.Make(k.ToString(), col, size, new Vector3(x, y, 0), order, spr);
            var e = new Ent { sr = sr, t = sr.transform, kind = k, half = size * 0.45f, ownSpeed = ownSpeed };
            ents.Add(e);
            return e;
        }

        const float MinSideGap = 2.8f;

        bool SideHasVehicleNear(bool leftSide, float y)
        {
            for (int i = 0; i < ents.Count; i++)
            {
                var e = ents[i];
                if (e.kind != Kind.Car || e.ghost) continue;
                bool eLeft = e.t.position.x < 0f;
                if (eLeft == leftSide && Mathf.Abs(e.t.position.y - y) < MinSideGap) return true;
            }
            return false;
        }

        void SpawnRoadVehicle(int laneIdx, float y)
        {
            bool oncoming = laneIdx >= 2; // 2 jalur kanan adalah lawan arus
            bool hasMoto = skin.motorcycles != null && skin.motorcycles.Length > 0;
            bool isMoto = hasMoto && Random.value < 0.35f;
            Sprite spr = isMoto
                ? skin.motorcycles[Random.Range(0, skin.motorcycles.Length)]
                : ((skin.cars != null && skin.cars.Length > 0) ? skin.cars[Random.Range(0, skin.cars.Length)] : null);
            Vector2 size = isMoto ? new Vector2(0.75f, 1.5f) : new Vector2(1.1f, 2.1f);
            Color col = oncoming ? new Color(1f, 0.55f, 0.1f) : Color.HSVToRGB(Random.Range(0f, 0.08f), 0.8f, Random.Range(0.6f, 0.95f));
            // kecepatan kendaraan di jalan konstan (tanpa kenaikan SpeedRamp)
            float own = (oncoming ? -0.7f : 1f) * Random.Range(2.5f, 4.5f);
            var car = NewEnt(Kind.Car, LaneX[laneIdx], y, size, col, spr, 2, own);
            if (oncoming) car.t.rotation = Quaternion.Euler(0f, 0f, 180f);
        }

        void SpawnRow()
        {
            float singleChance = Mathf.Lerp(cfg.singleCarChance, Mathf.Min(cfg.singleCarChance, 0.35f), Ramp01());
            int blocked = Random.value < singleChance ? 1 : 2;

            // Aturan jalan: di ruas kiri (lajur 0 & 1) maupun ruas kanan (lajur 2 & 3)
            // tidak pernah ada 2 kendaraan sejajar. Jika 2 kendaraan, wajib 1 kiri + 1 kanan.
            var used = new bool[4];
            if (blocked == 1)
            {
                int laneIdx = Random.Range(0, 4);
                if (!SideHasVehicleNear(laneIdx < 2, TopY))
                {
                    SpawnRoadVehicle(laneIdx, TopY);
                    used[laneIdx] = true;
                }
            }
            else
            {
                int leftLane = Random.Range(0, 2);   // 0 atau 1
                int rightLane = Random.Range(2, 4);  // 2 atau 3
                if (!SideHasVehicleNear(true, TopY))
                {
                    SpawnRoadVehicle(leftLane, TopY);
                    used[leftLane] = true;
                }
                if (!SideHasVehicleNear(false, TopY))
                {
                    SpawnRoadVehicle(rightLane, TopY);
                    used[rightLane] = true;
                }
            }

            if (hornCooldown <= 0f && Random.value < 0.35f)
            {
                PlayRandomHorn();
                hornCooldown = Random.Range(5f, 9f);
            }

            var freeLanes = new List<int>(4);
            for (int i = 0; i < 4; i++) if (!used[i]) freeLanes.Add(i);
            for (int i = freeLanes.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                int tmp = freeLanes[i]; freeLanes[i] = freeLanes[j]; freeLanes[j] = tmp;
            }

            int free = 0;
            if (rageDue && free < freeLanes.Count)
            {
                rageDue = false;
                float rx = LaneX[freeLanes[free++]];
                int streak = Random.value < 0.35f ? 3 : (Random.value < 0.65f ? 2 : 1);
                for (int r = 0; r < streak; r++)
                    NewEnt(Kind.Rage, rx, TopY + r * 1.45f, new Vector2(0.78f, 1.0f), new Color(1f, 0.85f, 0.1f), skin.rageItem, 1);
            }
            if (boostDue && free < freeLanes.Count)
            {
                boostDue = false;
                NewEnt(Kind.Boost, LaneX[freeLanes[free++]], TopY, new Vector2(0.95f, 1.48f), new Color(1f, 0.9f, 0.1f), skin.boostPad, 1);
            }
            if (ambDue && free < freeLanes.Count)
            {
                ambDue = false;
                NewEnt(Kind.Bubble, LaneX[freeLanes[free++]], TopY, new Vector2(1.1f, 0.9f), new Color(0.3f, 0.85f, 1f), skin.ambulanceBubble, 1);
            }
        }

        // Buff di lane acak, dimunculkan di atas layar
        void SpawnBuff(Kind k)
        {
            float x = LaneX[Random.Range(0, 4)];
            if (k == Kind.Boost)
                NewEnt(Kind.Boost, x, TopY, new Vector2(0.95f, 1.48f), new Color(1f, 0.9f, 0.1f), skin.boostPad, 1);
            else if (k == Kind.Bubble)
                NewEnt(Kind.Bubble, x, TopY, new Vector2(1.1f, 0.9f), new Color(0.3f, 0.85f, 1f), skin.ambulanceBubble, 1);
            else if (k == Kind.Rage)
                NewEnt(Kind.Rage, x, TopY, new Vector2(0.78f, 1.0f), new Color(1f, 0.85f, 0.1f), skin.rageItem, 1);
        }

        static Vector2 Canvas(float cx, float cy)
        {
            // titik piksel pada gambar 198x162 (y dari atas) -> offset dunia relatif terhadap pusat jalan horizontal
            return new Vector2((cx - 99f) * Px, (81f - cy) * Px + TileOffY);
        }

        void AddAtt(Ent e, SpriteRenderer sr, float ox, float oy)
        {
            e.atts.Add(new Att { sr = sr, ox = ox, oy = oy });
        }

        void SpawnLight()
        {
            bool art = skin.intersectionMap != null && tileA != null;
            float ly;
            if (art)
            {
                // sejajarkan dengan fase ground agar peta perempatan menggantikan satu tile ground dengan mulus
                float yA = -Mod(distance, groundH);
                int n = Mathf.CeilToInt((TopY + cfg.lightLead - yA) / groundH);
                ly = yA + n * groundH - TileOffY;
            }
            else ly = TopY + cfg.lightLead;

            var e = NewEnt(Kind.Light, 0f, ly, new Vector2(RoadW, 0.3f), ColGreen, skin.stopLine, 0);
            e.half = Vector2.zero;
            e.startY = ly;
            e.atts = new List<Att>();

            if (art)
            {
                e.sr.enabled = false;
                AddAtt(e, Box.Make("Intersection", Color.white, new Vector2(GroundW, groundH), new Vector3(0, ly + TileOffY, -0.01f), 0, skin.intersectionMap), 0f, TileOffY);
                if (skin.trafficLightOverlay != null)
                {
                    Vector2 o = Canvas(64f, 109.5f);
                    AddAtt(e, Box.Make("TrafficLight", Color.white, new Vector2(32f * Px, 57f * Px), new Vector3(o.x, ly + o.y, 0), 3, skin.trafficLightOverlay), o.x, o.y);

                    // kotak warna di atas 3 lampu (lengan: x 75.5, tiang: x 53) sebagai indikator hijau/kuning/merah
                    e.lampSrs = new SpriteRenderer[6];
                    float[] armY = { 90.5f, 96.5f, 102.5f };
                    float[] poleY = { 106f, 112f, 117f };
                    for (int k = 0; k < 3; k++)
                    {
                        Vector2 a = Canvas(75.5f, armY[k]);
                        e.lampSrs[k] = Box.Make("LampArm", ColGreen, new Vector2(4f * Px, 4f * Px), new Vector3(a.x, ly + a.y, 0), 3);
                        AddAtt(e, e.lampSrs[k], a.x, a.y);
                        Vector2 b = Canvas(53f, poleY[k]);
                        e.lampSrs[3 + k] = Box.Make("LampPole", ColGreen, new Vector2(3.5f * Px, 3.5f * Px), new Vector3(b.x, ly + b.y, 0), 3);
                        AddAtt(e, e.lampSrs[3 + k], b.x, b.y);
                    }
                }
            }
            else
            {
                e.extra = Box.Make("Lamp", ColGreen, new Vector2(0.9f, 0.9f), new Vector3(-RoadW / 2f - 0.6f, ly, 0), 3, skin.trafficLamp);
            }

            // boost PASTI ada sebelum lampu
            NewEnt(Kind.Boost, LaneX[Random.Range(0, 4)], ly - cfg.boostBeforeLight, new Vector2(0.95f, 1.48f), new Color(1f, 0.9f, 0.1f), skin.boostPad, 1);
        }

        // Arus kendaraan di jalan horizontal (4 lajur: 2 ke kanan, 2 ke kiri) setelah lampu benar-benar merah
        void SpawnCross(float y)
        {
            PlayRandomHorn();
            float[] laneOff = { 3.06f, 1.05f, -1.06f, -3.09f }; // pusat 4 lajur horizontal relatif pusat jalan
            float spd = cfg.crossCarSpeed;
            bool hasMoto = skin.motorcycles != null && skin.motorcycles.Length > 0;
            for (int l = 0; l < 4; l++)
            {
                bool east = l < 2;
                float x = cfg.crossStartX + Random.Range(0f, 1.5f);
                for (int k = 0; k < 5; k++)
                {
                    bool isMoto = hasMoto && Random.value < 0.3f;
                    Sprite spr = isMoto
                        ? skin.motorcycles[Random.Range(0, skin.motorcycles.Length)]
                        : ((skin.cars != null && skin.cars.Length > 0) ? skin.cars[Random.Range(0, skin.cars.Length)] : skin.crossCar);
                    Vector2 size = isMoto ? new Vector2(0.75f, 1.5f) : new Vector2(1.1f, 2.1f);
                    Color col = Color.HSVToRGB(Random.value, 0.6f, Random.Range(0.5f, 0.9f));
                    var c = NewEnt(Kind.CrossCar, east ? -x : x, y + laneOff[l], size, col, spr, 2);
                    c.half = new Vector2(size.y, size.x) * 0.45f;
                    c.vx = east ? spd : -spd;
                    c.t.rotation = Quaternion.Euler(0f, 0f, east ? -90f : 90f);
                    x += 3.0f + Random.Range(0f, 1.2f);
                }
            }
        }

        // ------------------------------------------------------
        void UpdateEntities(float speed, float dt)
        {
            // Kendaraan di ruas yang sama (kiri: lajur 0&1, kanan: lajur 2&3) tidak boleh sejajar atau saling menumpuk
            for (int i = 0; i < ents.Count; i++)
            {
                var a = ents[i];
                if (a.kind != Kind.Car || a.ghost) continue;
                Vector3 pa = a.t.position;
                bool aLeft = pa.x < 0f;
                for (int j = 0; j < ents.Count; j++)
                {
                    if (i == j) continue;
                    var b = ents[j];
                    if (b.kind != Kind.Car || b.ghost) continue;
                    bool bLeft = b.t.position.x < 0f;
                    if (aLeft != bLeft) continue;

                    if (aLeft)
                    {
                        // ruas kiri (maju ke atas): kendaraan di belakang (y lebih kecil) tidak boleh menyamai/sejajar dengan yang di depan
                        float dy = b.t.position.y - pa.y;
                        if ((dy > 0f || (Mathf.Approximately(dy, 0f) && i < j)) && dy <= MinSideGap)
                        {
                            a.ownSpeed = Mathf.Min(a.ownSpeed, b.ownSpeed);
                            if (b.slowT > a.slowT) a.slowT = b.slowT;
                            pa.y = b.t.position.y - MinSideGap;
                            a.t.position = pa;
                        }
                    }
                    else
                    {
                        // ruas kanan (lawan arus ke bawah): kendaraan di belakang (y lebih besar) tidak boleh menyamai/sejajar dengan yang di depan
                        float dy = pa.y - b.t.position.y;
                        if ((dy > 0f || (Mathf.Approximately(dy, 0f) && i < j)) && dy <= MinSideGap)
                        {
                            a.ownSpeed = Mathf.Max(a.ownSpeed, b.ownSpeed);
                            if (b.slowT > a.slowT) a.slowT = b.slowT;
                            pa.y = b.t.position.y + MinSideGap;
                            a.t.position = pa;
                        }
                    }
                }
            }

            Vector2 ph = new Vector2(0.6f, 1.3f) * 0.45f;
            for (int i = ents.Count - 1; i >= 0; i--)
            {
                var e = ents[i];
                Vector3 p = e.t.position;

                if (e.slowT > 0f) e.slowT = Mathf.Max(0f, e.slowT - dt);
                if (state == State.Arriving && (e.kind == Kind.Car || e.kind == Kind.CrossCar))
                {
                    // semua kendaraan di jalan langsung mengebut ke depan dan menghilang
                    p.y += 18f * dt;
                }
                else if (e.kind == Kind.Car)
                {
                    float carSlowMul = e.slowT > 0f ? Mathf.Lerp(cfg.slowFactor, 1f, 1f - e.slowT / Mathf.Max(0.01f, cfg.slowDuration)) : 1f;
                    p.y -= (speed - e.ownSpeed * carSlowMul) * dt;
                }
                else p.y -= speed * dt;
                if (e.kind == Kind.CrossCar && state != State.Arriving) p.x += e.vx * dt;

                // ambulans: kendaraan di depan minggir ke sisi jalan
                if (ambTimer > 0f && !e.ghost && p.y > PlayerY - 0.8f && (e.kind == Kind.Car || e.kind == Kind.CrossCar))
                    MakeGhost(e, p.x >= 0f ? 1 : -1);

                if (e.flee) p.x = Mathf.MoveTowards(p.x, e.fleeDir * SideX, 12f * dt);

                e.t.position = p;
                if (e.extra != null) e.extra.transform.position = new Vector3(e.extra.transform.position.x, p.y, 0);

                if (e.kind == Kind.Light)
                {
                    int st;
                    if (p.y < cfg.lightRedY) st = 2;
                    else if (p.y < e.startY - 6f) st = 1;
                    else st = 0;
                    e.lightState = st;

                    bool blinkOn = Mathf.Sin(Time.time * 12f) > 0f;
                    Color c = st == 0 ? ColGreen : (st == 1 ? (blinkOn ? ColYellow : ColYellowDim) : ColRed);
                    e.sr.color = c;
                    if (e.extra != null) e.extra.color = c;
                    if (e.atts != null)
                    {
                        for (int a = 0; a < e.atts.Count; a++)
                        {
                            float z = e.atts[a].sr.transform.position.z;
                            e.atts[a].sr.transform.position = new Vector3(e.atts[a].ox, p.y + e.atts[a].oy, z);
                        }
                        if (e.lampSrs != null)
                            for (int k = 0; k < e.lampSrs.Length; k++)
                            {
                                int idx = k % 3;
                                Color bc = idx == 0 ? ColGreen : (idx == 1 ? ColYellow : ColRed);
                                bool lit = idx == st && (st != 1 || blinkOn);
                                e.lampSrs[k].color = lit ? bc : new Color(bc.r * 0.25f, bc.g * 0.25f, bc.b * 0.25f, 1f);
                            }
                    }

                    if (st == 2 && !e.crossSpawned) { e.crossSpawned = true; SpawnCross(p.y); }
                    if (!e.passed && p.y < PlayerY) { e.passed = true; AddViolation(); }
                }
                else if (!e.ghost && state == State.Playing)
                {
                    // saat Call Friends aktif: formasi panah 3 baris ojol menyingkirkan kendaraan di jalan seperti Rage
                    if (callFriendsTimer > 0f && (e.kind == Kind.Car || e.kind == Kind.CrossCar))
                    {
                        bool hitFormation = false;
                        float pdx = Mathf.Abs(p.x - playerX), pdy = Mathf.Abs(p.y - PlayerY);
                        if (ph.x + e.half.x > pdx && ph.y + e.half.y > pdy) hitFormation = true;
                        else
                        {
                            Vector2 fh = new Vector2(0.75f, 1.5f) * 0.45f;
                            for (int f = 0; f < ojolFriends.Count; f++)
                            {
                                var fsr = ojolFriends[f];
                                if (!fsr.gameObject.activeSelf) continue;
                                Vector3 fp = fsr.transform.position;
                                if (fh.x + e.half.x > Mathf.Abs(p.x - fp.x) && fh.y + e.half.y > Mathf.Abs(p.y - fp.y))
                                {
                                    hitFormation = true;
                                    break;
                                }
                            }
                        }
                        if (hitFormation)
                        {
                            SpawnChat(e.t, true);
                            MakeGhost(e, p.x >= playerX ? 1 : -1);
                            PlaySfx(crashClip, 0.7f);
                        }
                    }
                    else
                    {
                        float dx = Mathf.Abs(p.x - playerX), dy = Mathf.Abs(p.y - PlayerY);
                        float penX = ph.x + e.half.x - dx;
                        float penY = ph.y + e.half.y - dy;
                        if (penX > 0f && penY > 0f)
                        {
                            if (e.kind == Kind.Boost)
                            {
                                ActivateBoost();
                                Destroy(e.t.gameObject);
                                ents.RemoveAt(i);
                                continue;
                            }
                            if (e.kind == Kind.Bubble)
                            {
                                ambTimer = cfg.ambulanceDuration;
                                Destroy(e.t.gameObject);
                                ents.RemoveAt(i);
                                continue;
                            }
                            if (e.kind == Kind.Rage)
                            {
                                rage = Mathf.Min(1f, rage + cfg.ragePerPickup);
                                if (rage >= 0.999f) rage = 1f;
                                PlaySfx(collectClip);
                                Destroy(e.t.gameObject);
                                ents.RemoveAt(i);
                                continue;
                            }

                            // saat Rage + Shield aktif: kebal 1x tabrak, lalu shield langsung pecah
                            if (rageTimer > 0f)
                            {
                                SpawnChat(e.t, true);
                                MakeGhost(e, p.x >= playerX ? 1 : -1);
                                rageTimer = 0f;
                                iframe = 0.6f;
                                PlaySfx(crashClip, 0.7f);
                            }
                            else if (e.kind == Kind.CrossCar)
                            {
                                CrashHeadOn("Tertabrak mobil di perempatan lampu merah!");
                            }
                            else if (iframe <= 0f)
                            {
                                // tabrakan langsung (dari depan) = kalah, senggol samping = melambat
                                bool head = penY < penX;
                                if (head) CrashHeadOn();
                                else OnHit(e);
                            }
                            if (state != State.Playing) return;
                        }
                    }
                }

                bool cull = p.y < (e.kind == Kind.Light ? BottomY - groundH * 0.5f - 1f : BottomY - 1f);
                if (state == State.Arriving && (e.kind == Kind.Car || e.kind == Kind.CrossCar) && p.y > TopY + 2f) cull = true;
                if (e.kind != Kind.CrossCar && Mathf.Abs(p.x) > 13f) cull = true;
                if (cull)
                {
                    if (e.extra != null) Destroy(e.extra.gameObject);
                    if (e.atts != null)
                        for (int a = 0; a < e.atts.Count; a++) Destroy(e.atts[a].sr.gameObject);
                    Destroy(e.t.gameObject);
                    ents.RemoveAt(i);
                }
            }
        }

        void MakeGhost(Ent e, int dir)
        {
            e.ghost = true;
            e.flee = true;
            e.fleeDir = dir;
            e.vx = 0f;
        }

        void AddViolation()
        {
            violations++;
            if (cfg.hasWanted) stars = Mathf.Min(5, violations / Mathf.Max(1, cfg.violationsPerStar));
        }

        void ActivateBoost()
        {
            boostT = cfg.boostDuration;
            police = PoliceState.Far;
            recoverT = 0f;
            slowT = 0f;
            PlaySfx(boostClip);
        }

        void ActivateRage()
        {
            rage = 0f;
            rageTimer = cfg.rageDuration;
            PlaySfx(boostClip);
        }

        bool CanTriggerCallFriends()
        {
            return !callFriendsUsed && cfg.targetDistance > 0f && (distance / cfg.targetDistance) >= cfg.callFriendsMinProgress;
        }

        void StartCallFriendsQte(string reason)
        {
            callFriendsUsed = true;
            pendingOverReason = reason;
            state = State.CallFriends;
            callFriendsQteTimer = Mathf.Max(1f, cfg.callFriendsQteDuration);
            tugValue = 0.35f;
            tugShake = 0f;
            if (motorSrc != null && motorSrc.isPlaying) motorSrc.Pause();
            if (policeSrc != null && !policeSrc.isPlaying) policeSrc.Play();
        }

        void UpdateCallFriendsQte(Keyboard kb, float dt)
        {
            callFriendsQteTimer = Mathf.Max(0f, callFriendsQteTimer - dt);
            tugShake = Mathf.Max(0f, tugShake - dt * 6f);

            const float PolicePullPerSec = 0.24f;
            tugValue -= PolicePullPerSec * dt;

            if (kb != null && kb.spaceKey.wasPressedThisFrame)
            {
                tugValue += 0.08f;
                tugShake = 1f;
                PlaySfx(clickClip, 0.8f);
            }

            tugValue = Mathf.Clamp(tugValue, 0.02f, 0.98f);

            if (tugValue >= 0.96f || callFriendsQteTimer <= 0f)
            {
                if (tugValue > 0.5f) ActivateCallFriends();
                else EndGame(pendingOverReason);
            }
        }

        void ActivateCallFriends()
        {
            state = State.Playing;
            callFriendsTimer = cfg.callFriendsDuration;
            police = PoliceState.Far;
            recoverT = 0f;
            slowT = 0f;
            iframe = 1f;
            if (motorSrc != null) motorSrc.UnPause();
            PlaySfx(boostClip);
            PlayRandomHorn();

            // singkirkan kendaraan di sekitar player agar langsung aman saat lanjut
            for (int i = 0; i < ents.Count; i++)
            {
                var e = ents[i];
                if (!e.ghost && (e.kind == Kind.Car || e.kind == Kind.CrossCar) && Mathf.Abs(e.t.position.y - PlayerY) < 3.5f)
                {
                    SpawnChat(e.t, true);
                    MakeGhost(e, e.t.position.x >= playerX ? 1 : -1);
                }
            }

            for (int i = 0; i < ojolFriends.Count; i++)
            {
                var fsr = ojolFriends[i];
                fsr.gameObject.SetActive(true);
                fsr.enabled = true;
                float sx = Mathf.Clamp(playerX + OjolArrowOffsets[i].x, -RoadW * 0.5f + 0.4f, RoadW * 0.5f - 0.4f);
                fsr.transform.position = new Vector3(sx, PlayerY - 4.5f + OjolArrowOffsets[i].y, 0f);
            }
        }

        void CrashHeadOn(string reason = "Si ojol tertabrak! Motor hancur sebelum sampai rumah sakit...")
        {
            collisions++;
            PlaySfx(crashClip);
            policeSr.transform.position = new Vector3(playerX, PlayerY - 1.6f, 0);
            if (CanTriggerCallFriends()) { StartCallFriendsQte(reason); return; }
            EndGame(reason);
        }

        void AddBumilTolerance(float pts)
        {
            bumilTolerance += pts;
            if (bumilTolerance >= cfg.bumilMax)
            {
                bumilTolerance = 0f;
                bumilFlash = 1.6f;
                if (cfg.hasTimer)
                {
                    timeLeft = Mathf.Max(0f, timeLeft - cfg.bumilTimePenalty);
                    if (timeLeft <= 0f) EndGame("Waktu habis! Ibu melahirkan di jalan...");
                }
                PlaySfx(bumilFullClip);
            }
        }

        void OnHit(Ent hitEnt = null)
        {
            collisions++;
            PlaySfx(crashClip);
            PlayRandomHorn();
            if (hitEnt != null)
            {
                SpawnChat(hitEnt.t, true);
                hitEnt.slowT = cfg.slowDuration;
            }
            AddBumilTolerance(cfg.bumilHitPoints);
            if (state != State.Playing) return;
            iframe = cfg.invincibleTime;
            slowT = cfg.slowDuration;
            if (police == PoliceState.Near)
            {
                policeSr.transform.position = new Vector3(playerX, PlayerY - 1.2f, 0);
                if (CanTriggerCallFriends()) { StartCallFriendsQte("Si ojol tertabrak dan tertangkap polisi!"); return; }
                EndGame("Si ojol tertabrak dan tertangkap polisi!");
            }
            else
            {
                police = PoliceState.Near;
                recoverT = cfg.policeRecoverTime + (cfg.hasWanted ? cfg.recoverExtraPerStar * stars : 0f);
            }
        }

        void UpdatePlayerVisual(float dt)
        {
            playerX = Mathf.MoveTowards(playerX, LaneX[lane], 30f * dt);
            playerSr.transform.position = new Vector3(playerX, PlayerY, 0);

            bool isRage = rageTimer > 0f;
            if (isRage != wasRageActive)
            {
                wasRageActive = isRage;
                Sprite target = isRage ? (skin.playerBuffed ?? skin.player) : skin.player;
                if (target != null) Box.ApplySprite(playerSr, target, new Vector2(0.75f, 1.5f), Color.white);
            }

            bool blink = iframe > 0f && Mathf.Sin(Time.time * 40f) > 0f;
            playerSr.enabled = !blink;
            if (skin.player == null)
                playerSr.color = isRage ? new Color(1f, 0.45f, 0.1f) : (boostT > 0f ? new Color(1f, 0.9f, 0.2f) : new Color(0.2f, 0.85f, 0.3f));

            if (isRage)
            {
                shieldSr.gameObject.SetActive(true);
                shieldSr.transform.position = new Vector3(playerX, PlayerY, 0);
                if (skin.shield == null)
                    shieldSr.color = new Color(0.3f, 0.9f, 1f, 0.35f + 0.15f * Mathf.Sin(Time.time * 10f));
            }
            else shieldSr.gameObject.SetActive(false);

            if (ambTimer > 0f)
            {
                ambSr.gameObject.SetActive(true);
                var ap = ambSr.transform.position;
                ap.x = Mathf.MoveTowards(ap.x, playerX, 20f * dt);
                ap.y = PlayerY + 2.5f;
                ambSr.transform.position = ap;
                if (skin.ambulance == null)
                    ambSr.color = Mathf.Sin(Time.time * 14f) > 0f ? Color.white : new Color(1f, 0.6f, 0.6f);
                if (ambSrc != null && !ambSrc.isPlaying) ambSrc.Play();
            }
            else
            {
                ambSr.gameObject.SetActive(false);
                if (ambSrc != null && ambSrc.isPlaying) ambSrc.Stop();
            }

            // Formasi panah 3 baris para ojol pelindung Mulyono
            for (int i = 0; i < ojolFriends.Count; i++)
            {
                var fsr = ojolFriends[i];
                if (callFriendsTimer > 0f)
                {
                    if (!fsr.gameObject.activeSelf) fsr.gameObject.SetActive(true);
                    float tx = Mathf.Clamp(playerX + OjolArrowOffsets[i].x, -RoadW * 0.5f + 0.4f, RoadW * 0.5f - 0.4f);
                    float ty = PlayerY + OjolArrowOffsets[i].y;
                    fsr.transform.position = Vector3.Lerp(fsr.transform.position, new Vector3(tx, ty, 0f), 12f * dt);
                    bool warnBlink = callFriendsTimer < 1.5f && Mathf.Sin(Time.time * 24f) > 0f;
                    fsr.enabled = !warnBlink;
                }
                else if (fsr.gameObject.activeSelf)
                {
                    fsr.enabled = true;
                    var fp = fsr.transform.position;
                    fp.y -= 10f * dt;
                    fsr.transform.position = fp;
                    if (fp.y < BottomY - 1f) fsr.gameObject.SetActive(false);
                }
            }

            if (motorSrc != null && motorSrc.isPlaying)
            {
                float targetPitch = 1f + 0.2f * Ramp01();
                if (slowT > 0f) targetPitch = 0.8f;
                else if (boostT > 0f) targetPitch = 1.25f;
                motorSrc.pitch = Mathf.MoveTowards(motorSrc.pitch, targetPitch, 2f * dt);
            }
        }

        void SpawnExhaustParticles(float speed, float dt)
        {
            smokeCooldown -= dt;
            if (smokeCooldown > 0f) return;
            bool fiery = boostT > 0f || rageTimer > 0f || callFriendsTimer > 0f;
            smokeCooldown = fiery ? 0.045f : 0.085f;

            if (skin.smoke != null && skin.smoke.Length > 0)
            {
                var spr = skin.smoke[Random.Range(0, skin.smoke.Length)];
                SpawnPart(spr, new Vector3(playerX + Random.Range(-0.14f, 0.14f), PlayerY - 0.65f, 0f),
                    0.26f, Random.Range(-0.5f, 0.5f), -speed * 0.45f, 0.45f, new Color(1f, 1f, 1f, 0.85f));
            }
            if (fiery && skin.nos != null && skin.nos.Length > 0)
            {
                var nspr = skin.nos[Random.Range(0, skin.nos.Length)];
                SpawnPart(nspr, new Vector3(playerX + Random.Range(-0.1f, 0.1f), PlayerY - 0.68f, 0f),
                    0.30f, Random.Range(-0.3f, 0.3f), -speed * 0.55f, 0.25f, Color.white);
            }
        }

        void SpawnPart(Sprite spr, Vector3 pos, float size, float vx, float vy, float life, Color col)
        {
            if (spr == null) return;
            var sr = Box.Make("Particle", col, new Vector2(size, size), pos, 1, spr);
            sr.color = col;
            parts.Add(new Particle { sr = sr, t = sr.transform, vx = vx, vy = vy, age = 0f, life = life, startScale = sr.transform.localScale.x });
        }

        void UpdateParticles(float dt)
        {
            for (int i = parts.Count - 1; i >= 0; i--)
            {
                var pt = parts[i];
                pt.age += dt;
                if (pt.age >= pt.life)
                {
                    Destroy(pt.t.gameObject);
                    parts.RemoveAt(i);
                    continue;
                }
                float k = pt.age / pt.life;
                pt.t.position += new Vector3(pt.vx * dt, pt.vy * dt, 0f);
                float sc = pt.startScale * (1f + 0.85f * k);
                pt.t.localScale = new Vector3(sc, sc, 1f);
                var c = pt.sr.color;
                c.a = 1f - k;
                pt.sr.color = c;
            }
        }

        void SpawnChat(Transform car, bool isHit)
        {
            if (car == null) return;
            Sprite spr = null;
            if (isHit)
            {
                if (skin.chatHit != null && skin.chatHit.Length > 0)
                    spr = skin.chatHit[Random.Range(0, skin.chatHit.Length)];
            }
            else
            {
                spr = skin.chatNgantuk;
            }
            if (spr == null) return;

            Vector3 off = new Vector3(-0.95f, 0.6f, 0f);
            var sr = Box.Make("Chat", Color.white, new Vector2(1.5f, 0.95f), car.position + off, 2, spr);
            chats.Add(new ChatBubble { sr = sr, target = car, offset = off, age = 0f });
        }

        void UpdateChats(float dt)
        {
            ngantukTimer -= dt;
            if (ngantukTimer <= 0f)
            {
                ngantukTimer = Random.Range(4f, 8f);
                var candidates = new List<Ent>();
                for (int i = 0; i < ents.Count; i++)
                {
                    var e = ents[i];
                    if (e.kind == Kind.Car && !e.ghost && e.t.position.y > PlayerY + 1f && e.t.position.y < TopY - 0.5f)
                        candidates.Add(e);
                }
                if (candidates.Count > 0)
                    SpawnChat(candidates[Random.Range(0, candidates.Count)].t, false);
            }

            const float ChatLife = 1.5f;
            for (int i = chats.Count - 1; i >= 0; i--)
            {
                var c = chats[i];
                c.age += dt;
                if (c.age >= ChatLife || c.target == null)
                {
                    if (c.sr != null) Destroy(c.sr.gameObject);
                    chats.RemoveAt(i);
                    continue;
                }
                c.sr.transform.position = c.target.position + c.offset;
                float k = c.age / ChatLife;
                float alpha = Mathf.Clamp01((1f - k) * 2f);
                var col = c.sr.color;
                col.a = alpha;
                c.sr.color = col;
            }
        }

        void UpdatePolice(float dt)
        {
            if (police == PoliceState.Near)
            {
                recoverT -= dt;
                if (recoverT <= 0f) police = PoliceState.Far;
            }
            float targetY = police == PoliceState.Far ? -8.5f : -5.75f;
            var p = policeSr.transform.position;
            float spd = (targetY > p.y) ? cfg.policeApproachSpeed * (1f + PoliceBonus()) : 2.5f;
            p.y = Mathf.MoveTowards(p.y, targetY, spd * dt);
            p.x = Mathf.Lerp(p.x, playerX, 2.8f * dt);
            policeSr.transform.position = p;

            if (policeSrc != null)
            {
                if (police == PoliceState.Near && !policeSrc.isPlaying) policeSrc.Play();
                else if (police == PoliceState.Far && policeSrc.isPlaying) policeSrc.Stop();
            }
        }

        // ------------------------------------------------------
        void LoadDefaultArt()
        {
#if UNITY_EDITOR
            if (skin.roadTile == null)
                skin.roadTile = FindSlice("Assets/art/map/ground.png", "ground_0");
            if (skin.streetLamps == null || skin.streetLamps.Length == 0)
                skin.streetLamps = LoadSlicesPrefix("Assets/art/map/lamp.png", "lamp_");
            if (skin.intersectionMap == null)
                skin.intersectionMap = FindSlice("Assets/art/map/map_traffic light.png", "map_traffic light_0");
            if (skin.trafficLightOverlay == null)
                skin.trafficLightOverlay = FindSlice("Assets/art/map/traffic_light.png", "traffic_light_0");
            if (skin.endMap == null)
                skin.endMap = FindSlice("Assets/art/map/map_end.png", "map_end_0");

            const string veh = "Assets/art/character/vehicle.png";
            if (skin.player == null)
                skin.player = FindSlice(veh, "main_character");
            if (skin.playerBuffed == null)
                skin.playerBuffed = FindSlice(veh, "buffed_mc");
            if (skin.shield == null)
                skin.shield = FindSlice(veh, "shield");
            if (skin.police == null)
                skin.police = FindSlice(veh, "police");
            if (skin.ambulance == null)
                skin.ambulance = FindSlice(veh, "ambulance");
            if (skin.cars == null || skin.cars.Length == 0)
                skin.cars = LoadSlicesPrefix(veh, "vehicle_");
            if (skin.motorcycles == null || skin.motorcycles.Length == 0)
                skin.motorcycles = LoadSlicesPrefix(veh, "motorcycle_");
            if (skin.smoke == null || skin.smoke.Length == 0)
                skin.smoke = LoadSlicesPrefix(veh, "smoke");
            if (skin.nos == null || skin.nos.Length == 0)
                skin.nos = LoadSlicesPrefix(veh, "nos");

            const string ui = "Assets/art/ui/ui_gameplay_update.png";
            if (skin.boostPad == null)
                skin.boostPad = FindSlice(ui, "ui_boost");
            if (skin.ambulanceBubble == null)
                skin.ambulanceBubble = FindSlice(ui, "ui_ambulance");
            if (skin.rageItem == null)
                skin.rageItem = FindSlice(ui, "ui_rage");
            if (skin.uiPhone == null)
                skin.uiPhone = FindSlice(ui, "ui_phone");
            if (skin.uiBarTemplate == null)
                skin.uiBarTemplate = FindSlice(ui, "ui_phone_template");
            if (skin.uiPhoneBarFill == null)
                skin.uiPhoneBarFill = FindSlice(ui, "ui_phone_bar");
            if (skin.uiPhoneLocation == null)
                skin.uiPhoneLocation = FindSlice(ui, "ui_phone_location");
            if (skin.uiPhoneOjol == null)
                skin.uiPhoneOjol = FindSlice(ui, "ui_phone_ojol");
            if (skin.uiRageTemplate == null)
                skin.uiRageTemplate = FindSlice(ui, "ui_rage_template");
            if (skin.uiRageBar == null)
                skin.uiRageBar = FindSlice(ui, "ui_rage_bar");
            if (skin.uiSpace == null)
                skin.uiSpace = FindSlice(ui, "ui_rage_space");

            const string bm = "Assets/art/ui/ui_toleran_bumil.png";
            if (skin.uiBumilTemplate == null)
                skin.uiBumilTemplate = FindSlice(bm, "ui_bumil_template");
            if (skin.uiBumilFill == null)
                skin.uiBumilFill = FindSlice(bm, "ui_bumil_bar_fill");
            if (skin.uiBumilNone == null)
                skin.uiBumilNone = FindSlice(bm, "ui_bumil_bar_none");

            const string tl = "Assets/art/ui/traffic_light.png";
            if (skin.uiTrafficFrame == null)
                skin.uiTrafficFrame = FindSlice(tl, "traffic_light_0");
            if (skin.uiTrafficGreen == null)
                skin.uiTrafficGreen = FindSlice(tl, "traffic_light_1");
            if (skin.uiTrafficYellow == null)
                skin.uiTrafficYellow = FindSlice(tl, "traffic_light_2");
            if (skin.uiTrafficRed == null)
                skin.uiTrafficRed = FindSlice(tl, "traffic_light_3");
            if (skin.uiFont == null)
                skin.uiFont = UnityEditor.AssetDatabase.LoadAssetAtPath<Font>("Assets/art/ui/font/Early GameBoy.ttf");

            const string win = "Assets/art/ui/window.png";
            if (skin.uiWindow == null) skin.uiWindow = FindSlice(win, "window");
            if (skin.uiButton == null) skin.uiButton = FindSlice(win, "button");
            if (skin.uiBar == null) skin.uiBar = FindSlice(win, "bar");
            if (skin.uiWheel == null) skin.uiWheel = FindSlice(win, "wheel");

            const string ch = "Assets/art/ui/chat.png";
            if (skin.chatHit == null || skin.chatHit.Length == 0)
                skin.chatHit = LoadSlicesPrefix(ch, "chat_");
            if (skin.chatNgantuk == null)
                skin.chatNgantuk = FindSlice(ch, "ngantuk");
#endif
        }

#if UNITY_EDITOR
        static Sprite FindSlice(string path, string sliceName)
        {
            var all = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path);
            for (int i = 0; i < all.Length; i++)
                if (all[i] is Sprite s && s.name == sliceName) return s;
            return UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static Sprite[] LoadSlicesPrefix(string path, string prefix)
        {
            var all = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path);
            var list = new List<Sprite>();
            for (int i = 0; i < all.Length; i++)
                if (all[i] is Sprite s && s.name.StartsWith(prefix)) list.Add(s);
            list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return list.ToArray();
        }
#endif

        void SetupAudio()
        {
#if UNITY_EDITOR
            if (bgmGameplay == null) bgmGameplay = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/audio/bgm_gameplay.mp3");
            if (ambientMotor == null) ambientMotor = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/audio/ambient_motor.mp3");
            if (looseClip == null) looseClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/audio/loose.wav");
            if (victoryClip == null) victoryClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/audio/victory.mp3");
            if (ambulanceClip == null) ambulanceClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/audio/ambulance.mp3");
            if (boostClip == null) boostClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/audio/boost.wav");
            if (crashClip == null) crashClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/audio/nabrak.mp3");
            if (policeClip == null) policeClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/audio/police.wav");
            if (contractionClip == null) contractionClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/audio/kontraksi.wav");
            if (collectClip == null) collectClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/audio/collect_EDITED.wav");
            if (clickClip == null) clickClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/audio/click_EDITED.wav");
            if (hornClips == null || hornClips.Length == 0)
                hornClips = new[]
                {
                    UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/audio/klakson1.mp3"),
                    UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/audio/klakson2.mp3"),
                    UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/audio/klakson3.mp3"),
                };
#endif
            sfxSrc = gameObject.AddComponent<AudioSource>();
            Ui.SetClick(sfxSrc, clickClip);
            bgmSrc = MakeLoopSource(bgmGameplay, 0.55f * GameSession.musicVolume, true);
            motorSrc = MakeLoopSource(ambientMotor, 0.45f * GameSession.sfxVolume, true);
            ambSrc = MakeLoopSource(ambulanceClip, 0.6f * GameSession.sfxVolume, false);
            policeSrc = MakeLoopSource(policeClip, 0.5f * GameSession.sfxVolume, false);
            contractionSrc = MakeLoopSource(contractionClip, 0.7f * GameSession.sfxVolume, false);
        }

        void PlaySfx(AudioClip c, float vol = 1f)
        {
            if (sfxSrc != null && c != null) sfxSrc.PlayOneShot(c, vol * GameSession.sfxVolume);
        }

        AudioSource MakeLoopSource(AudioClip clip, float vol, bool playNow)
        {
            if (clip == null) return null;
            var s = gameObject.AddComponent<AudioSource>();
            s.clip = clip;
            s.loop = true;
            s.volume = vol;
            if (playNow) s.Play();
            return s;
        }

        void PlayRandomHorn()
        {
            if (hornClips == null || hornClips.Length == 0) return;
            PlaySfx(hornClips[Random.Range(0, hornClips.Length)], 0.65f);
        }

        void SetAudioPaused(bool paused)
        {
            AudioSource[] all = { bgmSrc, motorSrc, ambSrc, policeSrc, contractionSrc };
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] == null) continue;
                if (paused) all[i].Pause(); else all[i].UnPause();
            }
        }

        void StopLoopAudio()
        {
            AudioSource[] all = { bgmSrc, motorSrc, ambSrc, policeSrc, contractionSrc };
            for (int i = 0; i < all.Length; i++)
                if (all[i] != null) all[i].Stop();
        }

        void EndGame(string reason)
        {
            state = State.Over;
            overReason = reason;
            StopLoopAudio();
            PlaySfx(looseClip, 0.75f);
        }

        void Complete()
        {
            state = State.Complete;
            GameSession.violations = violations;
            GameSession.collisions = collisions;
            StopLoopAudio();
            PlaySfx(victoryClip);
        }

        void Resume() { state = State.Playing; Time.timeScale = 1f; SetAudioPaused(false); }
        void Retry() { Time.timeScale = 1f; SceneManager.LoadScene(SceneNames.Gameplay); }
        void ToMenu() { Time.timeScale = 1f; SceneManager.LoadScene(SceneNames.MainMenu); }
        void ToEnding()
        {
            Time.timeScale = 1f;
            GameSession.cutscene = CutsceneType.Ending;
            SceneManager.LoadScene(SceneNames.Cutscene);
        }
        void OnDestroy() { Time.timeScale = 1f; }

        // ======================================================
        void OnGUI()
        {
            if (cfg == null) return;
            Ui.Begin();
            DrawHud();

            if (state == State.CallFriends)
            {
                DrawCallFriendsQte();
            }
            else if (state == State.Paused)
            {
                Ui.Fill(new Rect(0, 0, Ui.W, Ui.H), new Color(0, 0, 0, 0.65f));
                float cx = Ui.W * 0.5f;
                float ww = 181f * 3.5f, wh = 132f * 3.5f;
                float wx = cx - ww * 0.5f, wy = (Ui.H - wh) * 0.5f;

                if (skin.uiWindow != null) Ui.Sprite(new Rect(wx, wy, ww, wh), skin.uiWindow);
                else Ui.Fill(new Rect(wx, wy, ww, wh), new Color(0.85f, 0.85f, 0.8f));

                Ui.Text(new Rect(wx + 32f, wy + 34f, ww - 64f, 48f), "PAUSE", 28, TextAnchor.MiddleCenter, Ui.ArmyGreen, skin.uiFont, false);

                float bw = 86f * 3.0f, bh = 25f * 3.0f; // 258 x 75
                if (Ui.SpriteButton(new Rect(cx - bw * 0.5f, wy + 115f, bw, bh), skin.uiButton, "LANJUT", 20, Ui.ArmyGreen, skin.uiFont)) Resume();
                if (Ui.SpriteButton(new Rect(cx - bw * 0.5f, wy + 205f, bw, bh), skin.uiButton, "ULANGI", 20, Ui.ArmyGreen, skin.uiFont)) Retry();
                if (Ui.SpriteButton(new Rect(cx - bw * 0.5f, wy + 295f, bw, bh), skin.uiButton, "MENU UTAMA", 17, Ui.ArmyGreen, skin.uiFont)) ToMenu();
            }
            else if (state == State.Over)
            {
                Ui.Fill(new Rect(0, 0, Ui.W, Ui.H), new Color(0, 0, 0, 0.65f));
                float cx = Ui.W * 0.5f;
                float ww = 181f * 3.5f, wh = 132f * 3.5f;
                float wx = cx - ww * 0.5f, wy = (Ui.H - wh) * 0.5f;

                if (skin.uiWindow != null) Ui.Sprite(new Rect(wx, wy, ww, wh), skin.uiWindow);
                else Ui.Fill(new Rect(wx, wy, ww, wh), new Color(0.85f, 0.85f, 0.8f));

                Ui.Text(new Rect(wx + 32f, wy + 30f, ww - 64f, 48f), "MISI GAGAL", 28, TextAnchor.MiddleCenter, Ui.ArmyGreen, skin.uiFont, false);
                Ui.Text(new Rect(wx + 48f, wy + 86f, ww - 96f, 120f), overReason, 15, TextAnchor.MiddleCenter, Ui.ArmyGreen, skin.uiFont, false);

                float bw = 86f * 3.1f, bh = 25f * 2.8f; // 266.6 x 70
                if (Ui.SpriteButton(new Rect(cx - bw * 0.5f, wy + 230f, bw, bh), skin.uiButton, "NARIK LAGI", 18, Ui.ArmyGreen, skin.uiFont)) Retry();
                if (Ui.SpriteButton(new Rect(cx - bw * 0.5f, wy + 314f, bw, bh), skin.uiButton, "NGANGGUR DULU", 15, Ui.ArmyGreen, skin.uiFont)) ToMenu();
            }
            else if (state == State.Complete)
            {
                Ui.Fill(new Rect(0, 0, Ui.W, Ui.H), new Color(0, 0, 0, 0.65f));
                float cx = Ui.W * 0.5f;
                float ww = 181f * 3.5f, wh = 132f * 3.5f;
                float wx = cx - ww * 0.5f, wy = (Ui.H - wh) * 0.5f;

                if (skin.uiWindow != null) Ui.Sprite(new Rect(wx, wy, ww, wh), skin.uiWindow);
                else Ui.Fill(new Rect(wx, wy, ww, wh), new Color(0.85f, 0.85f, 0.8f));

                Ui.Text(new Rect(wx + 32f, wy + 34f, ww - 64f, 48f), "MISI SUKSES", 28, TextAnchor.MiddleCenter, Ui.ArmyGreen, skin.uiFont, false);
                Ui.Text(new Rect(wx + 48f, wy + 100f, ww - 96f, 140f),
                    "Ibu hamil berhasil sampai di rumah sakit dengan selamat!\nPak Mulyono pun ditangkap polisi...",
                    15, TextAnchor.MiddleCenter, Ui.ArmyGreen, skin.uiFont, false);

                float bw = 86f * 3.0f, bh = 25f * 3.0f;
                if (Ui.SpriteButton(new Rect(cx - bw * 0.5f, wy + wh - bh - 42f, bw, bh), skin.uiButton, "NEXT", 22, Ui.ArmyGreen, skin.uiFont)) ToEnding();
            }
        }

        void DrawCallFriendsQte()
        {
            Ui.Fill(new Rect(0, 0, Ui.W, Ui.H), new Color(0, 0, 0, 0.72f));
            float cx = Ui.W * 0.5f;
            float ww = 780f, wh = 420f;
            float wx = cx - ww * 0.5f, wy = (Ui.H - wh) * 0.5f;

            if (skin.uiWindow != null) Ui.Sprite(new Rect(wx, wy, ww, wh), skin.uiWindow);
            else Ui.Fill(new Rect(wx, wy, ww, wh), new Color(0.85f, 0.85f, 0.8f));

            Ui.Text(new Rect(wx + 32f, wy + 28f, ww - 64f, 44f), "CALL FRIENDS!", 28, TextAnchor.MiddleCenter, Ui.ArmyGreen, skin.uiFont, false);
            Ui.Text(new Rect(wx + 48f, wy + 76f, ww - 96f, 52f),
                "TEKAN [SPACE] CEPAT\nAGAR TIDAK TERTANGKAP POLISI!",
                15, TextAnchor.MiddleCenter, Ui.ArmyGreen, skin.uiFont, false);

            Color timerCol = callFriendsQteTimer <= 1.5f ? ColRed : Ui.ArmyGreen;
            Ui.Text(new Rect(wx + 48f, wy + 132f, ww - 96f, 30f),
                "WAKTU: " + callFriendsQteTimer.ToString("0.0") + "S",
                17, TextAnchor.MiddleCenter, timerCol, skin.uiFont, false);

            // Bar tarik tambang panjang
            float shake = tugShake * 3.5f * Mathf.Sin(Time.unscaledTime * 65f);
            float barW = ww - 120f;
            float barH = 44f;
            float barX = cx - barW * 0.5f + shake;
            float barY = wy + 206f;

            // Label kiri (OJOL) dan kanan (POLISI)
            Ui.Text(new Rect(barX, barY - 30f, 180f, 26f), "OJOL", 16, TextAnchor.MiddleLeft, new Color(0.1f, 0.55f, 0.18f), skin.uiFont, false);
            Ui.Text(new Rect(barX + barW - 180f, barY - 30f, 180f, 26f), "POLISI", 16, TextAnchor.MiddleRight, new Color(0.15f, 0.25f, 0.8f), skin.uiFont, false);

            // Bingkai gelap bar
            Ui.Fill(new Rect(barX - 4f, barY - 4f, barW + 8f, barH + 8f), new Color(0.1f, 0.1f, 0.12f, 1f));

            // Sisi kiri = warna kita (Ojol), sisi kanan = Polisi
            float splitX = barX + barW * tugValue;
            Color ojolCol = tugValue > 0.5f ? ColGreen : new Color(0.22f, 0.68f, 0.25f);
            bool sirenRed = Mathf.Sin(Time.unscaledTime * 14f) > 0f;
            Color policeCol = sirenRed ? new Color(0.85f, 0.18f, 0.2f) : new Color(0.18f, 0.35f, 0.92f);

            Ui.Fill(new Rect(barX, barY, barW * tugValue, barH), ojolCol);
            Ui.Fill(new Rect(splitX, barY, barW * (1f - tugValue), barH), policeCol);

            // Penanda batas tarik tambang saat ini
            Ui.Fill(new Rect(splitX - 3f, barY - 6f, 6f, barH + 12f), ColYellow);

            // Garis tengah (target kemenangan)
            float midX = barX + barW * 0.5f;
            Ui.Fill(new Rect(midX - 2.5f, barY - 12f, 5f, barH + 24f), Color.white);
            Ui.Text(new Rect(midX - 90f, barY + barH + 14f, 180f, 22f), "GARIS TENGAH", 11, TextAnchor.MiddleCenter, Ui.ArmyGreen, skin.uiFont, false);

            bool winning = tugValue > 0.5f;
            Ui.Text(new Rect(wx + 48f, wy + 292f, ww - 96f, 30f),
                winning ? "LOLOS! TAHAN TERUS!" : "DORONG LEWATI GARIS TENGAH!",
                14, TextAnchor.MiddleCenter, winning ? new Color(0.1f, 0.55f, 0.18f) : ColRed, skin.uiFont, false);

            // Prompt tombol SPACE di bawah
            float pulse = 1f + tugShake * 0.12f;
            if (skin.uiSpace != null)
            {
                float sw = 18f * 6.5f * pulse, sh = 5f * 6.5f * pulse;
                Ui.Sprite(new Rect(cx - sw * 0.5f, wy + 344f - sh * 0.5f, sw, sh), skin.uiSpace);
            }
            else
            {
                Ui.Text(new Rect(cx - 140f, wy + 332f, 280f, 34f), "[ SPAM SPACE! ]", 18, TextAnchor.MiddleCenter, Ui.ArmyGreen, skin.uiFont, false);
            }
        }

        void DrawHud()
        {
            float W = Ui.W;

            if (police == PoliceState.Near && state == State.Playing)
            {
                bool red = Mathf.Sin(Time.unscaledTime * 12f) > 0f;
                Ui.Fill(new Rect(0, 0, W, Ui.H), red ? new Color(1, 0, 0, 0.18f) : new Color(0, 0.2f, 1, 0.18f));
            }

            float prog = Mathf.Clamp01(distance / cfg.targetDistance);
            float leftStatsY;
            if (skin.uiPhone != null)
            {
                float sc = 4.0f;
                float px = 20f, py = 16f;
                Ui.Sprite(new Rect(px, py, 35f * sc, 69f * sc), skin.uiPhone);

                Rect barR = new Rect(px + 12f * sc, py + 14f * sc, 7f * sc, 43f * sc);
                Ui.Sprite(barR, skin.uiBarTemplate);

                Rect fillFull = new Rect(px + 14f * sc, py + 16f * sc, 3f * sc, 39f * sc);
                float fh = fillFull.height * prog;
                Rect fillRect = new Rect(fillFull.x, fillFull.y + fillFull.height - fh, fillFull.width, fh);
                if (skin.uiPhoneBarFill != null) Ui.Sprite(fillRect, skin.uiPhoneBarFill);
                else Ui.Fill(fillRect, new Color(0.15f, 0.55f, 0.18f));

                Ui.Sprite(new Rect(px + 21f * sc, py + 13f * sc, 5f * sc, 10f * sc), skin.uiPhoneLocation);
                float ojolY = Mathf.Lerp(45f, 21f, prog);
                Ui.Sprite(new Rect(px + 19f * sc, py + ojolY * sc, 11f * sc, 12f * sc), skin.uiPhoneOjol);
                leftStatsY = py + 69f * sc + 14f;
            }
            else
            {
                float bw = 360f, bx = 20f, by = 16f;
                Ui.Fill(new Rect(bx - 3, by - 3, bw + 6, 24 + 6), new Color(0, 0, 0, 0.7f));
                Ui.Fill(new Rect(bx, by, bw, 24), new Color(0.25f, 0.25f, 0.25f));
                Ui.Fill(new Rect(bx, by, bw * prog, 24), ColGreen);
                Ui.Text(new Rect(bx, by + 26, 120, 24), "START", 16);
                Ui.Text(new Rect(bx + bw - 120, by + 26, 120, 24), "RS", 16, TextAnchor.MiddleRight);
                leftStatsY = 85f;
            }

            if (cfg.hasTimer)
            {
                int t = Mathf.CeilToInt(timeLeft);
                Color tc = t <= 20 ? ColRed : Color.white;
                Ui.Text(new Rect(W / 2f - 150, 16, 300, 40), "Kontraksi: " + (t / 60) + ":" + (t % 60).ToString("00"), 28, TextAnchor.MiddleCenter, tc);
            }

            // indikator lampu lalu lintas di kanan atas, di atas informasi lain
            for (int i = 0; i < ents.Count; i++)
            {
                var e = ents[i];
                if (e.kind != Kind.Light || e.passed) continue;
                bool blinkOn = Mathf.Sin(Time.time * 12f) > 0f;
                string msg; Color col;
                if (e.lightState == 0) { msg = "LAMPU\nLALU\nLINTAS"; col = ColGreen; }
                else if (e.lightState == 1) { msg = "AWAS!\nAMBIL\nBOOST!"; col = blinkOn ? ColYellow : ColYellowDim; }
                else { msg = "MERAH!\nTERABAS!"; col = ColRed; }
                float m = Mathf.Max(0f, e.t.position.y - PlayerY);

                if (skin.uiTrafficFrame != null)
                {
                    float tsc = 6.0f;
                    float tw = 21f * tsc, th = 41f * tsc;
                    float lx = W - tw - 20f, ly = 16f;

                    float ww = 185f, wx = lx - ww - 10f;
                    Ui.Fill(new Rect(wx - 8f, ly + 22f, ww + tw + 22f, th - 44f), new Color(0.08f, 0.08f, 0.09f, 0.78f));
                    Ui.Text(new Rect(wx, ly + 26f, ww, th - 52f), msg + "\n(" + m.ToString("0") + "M)", 20, TextAnchor.MiddleRight, col, skin.uiFont);

                    Ui.Sprite(new Rect(lx, ly, tw, th), skin.uiTrafficFrame);
                    Color dim = new Color(0.35f, 0.35f, 0.35f, 0.45f);
                    Ui.Sprite(new Rect(lx + 5.5f * tsc, ly + 6.5f * tsc, 10f * tsc, 10f * tsc), skin.uiTrafficGreen, e.lightState == 0 ? Color.white : dim);
                    Ui.Sprite(new Rect(lx + 5.5f * tsc, ly + 16.5f * tsc, 10f * tsc, 10f * tsc), skin.uiTrafficYellow, (e.lightState == 1 && blinkOn) ? Color.white : dim);
                    Ui.Sprite(new Rect(lx + 5.5f * tsc, ly + 26.5f * tsc, 10f * tsc, 10f * tsc), skin.uiTrafficRed, e.lightState == 2 ? Color.white : dim);
                }
                else
                {
                    float boxW = 340f, boxH = 86f, boxX = W - boxW - 20f, boxY = 72f;
                    Ui.Fill(new Rect(boxX - 3, boxY - 3, boxW + 6, boxH + 6), col);
                    Ui.Fill(new Rect(boxX, boxY, boxW, boxH), new Color(0.08f, 0.08f, 0.09f, 0.88f));
                    Ui.Fill(new Rect(boxX + 12, boxY + 18, 48, 48), col);
                    Ui.Text(new Rect(boxX + 70, boxY + 6, boxW - 80, boxH - 12), msg + "\n(" + m.ToString("0") + " m)", 24, TextAnchor.MiddleLeft, col, skin.uiFont);
                }
                break;
            }

            float y = leftStatsY;
            float bumil01 = Mathf.Clamp01(bumilTolerance / Mathf.Max(1f, cfg.bumilMax));
            if (skin.uiBumilTemplate != null)
            {
                float bsc = 4.0f;
                float bw = 45f * bsc, bh = 17f * bsc;
                Rect barRect = new Rect(20f + 14f * bsc, y + 10f * bsc, 29f * bsc, 3f * bsc);
                Ui.Sprite(barRect, skin.uiBumilNone);
                Ui.SpriteFillHorizontal(barRect, skin.uiBumilFill, bumil01);
                Ui.Sprite(new Rect(20f, y, bw, bh), skin.uiBumilTemplate);
                if (bumilFlash > 0f)
                    Ui.Text(new Rect(20f + bw + 10f, y + 14f, 220f, 36f), "-10s KONTRAKSI!", 22, TextAnchor.MiddleLeft, ColRed);
                y += bh + 12f;
            }
            else
            {
                Ui.Fill(new Rect(20f, y, 180f, 18f), new Color(0.2f, 0.2f, 0.2f, 0.8f));
                Ui.Fill(new Rect(20f, y, 180f * bumil01, 18f), ColRed);
                if (bumilFlash > 0f)
                    Ui.Text(new Rect(210f, y - 6f, 220f, 30f), "-10s KONTRAKSI!", 20, TextAnchor.MiddleLeft, ColRed);
                y += 28f;
            }
            if (cfg.hasWanted)
                Ui.Text(new Rect(20, y, 260, 30), "WANTED " + Ui.Stars(stars, 5), 24, TextAnchor.MiddleLeft, ColRed);

            float rx = W - 360;
            y = 276;
            if (callFriendsTimer > 0f) { Ui.Text(new Rect(rx, y, 340, 28), "CALL FRIENDS " + callFriendsTimer.ToString("0.0") + "s", 22, TextAnchor.MiddleRight, ColGreen); y += 30; }
            if (rageTimer > 0f) { Ui.Text(new Rect(rx, y, 340, 28), "RAGE + SHIELD " + rageTimer.ToString("0.0") + "s", 22, TextAnchor.MiddleRight, new Color(1f, 0.55f, 0.1f)); y += 30; }
            if (ambTimer > 0f) { Ui.Text(new Rect(rx, y, 340, 28), "AMBULANS " + ambTimer.ToString("0.0") + "s", 22, TextAnchor.MiddleRight, new Color(0.4f, 0.9f, 1f)); y += 30; }
            if (boostT > 0f) { Ui.Text(new Rect(rx, y, 340, 28), "BOOST " + boostT.ToString("0.0") + "s", 22, TextAnchor.MiddleRight, ColYellow); y += 30; }

            // Rage Bar di kanan bawah
            float rageFill = rageTimer > 0f ? (rageTimer / Mathf.Max(0.1f, cfg.rageDuration)) : rage;
            if (skin.uiRageTemplate != null)
            {
                float rsc = 4.2f;
                float rw = 30f * rsc, rh = 40f * rsc;
                float rbx = W - rw - 20f, rby = Ui.H - rh - 20f;
                Ui.Sprite(new Rect(rbx, rby, rw, rh), skin.uiRageTemplate);
                Ui.SpriteFillVertical(new Rect(rbx + 5.5f * rsc, rby + 3f * rsc, 23f * rsc, 32f * rsc), skin.uiRageBar, rageFill);
                if (rage >= 1f && rageTimer <= 0f)
                {
                    if (skin.uiSpace != null)
                        Ui.Sprite(new Rect(rbx + 8f * rsc, rby + 25f * rsc, 18f * rsc, 5f * rsc), skin.uiSpace);
                    else
                        Ui.Text(new Rect(rbx, rby - 32f, rw, 28f), "SPACE", 22, TextAnchor.MiddleCenter, ColYellow);
                }
            }
            else
            {
                float rbx = W - 180f, rby = Ui.H - 60f;
                if (rage >= 1f && rageTimer <= 0f)
                    Ui.Text(new Rect(rbx, rby - 30f, 160f, 28f), "SPACE", 22, TextAnchor.MiddleCenter, ColYellow);
                Ui.Fill(new Rect(rbx, rby, 160f, 22f), new Color(0.2f, 0.2f, 0.2f, 0.8f));
                Ui.Fill(new Rect(rbx, rby, 160f * rageFill, 22f), ColYellow);
            }

            Ui.Text(new Rect(20, Ui.H - 36, 760, 28), "A/D atau panah: pindah jalur   Space: aktifkan Rage   Esc: pause", 16, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.7f));
        }
    }
}
