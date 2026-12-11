using System;
using System.Collections.Generic;
using UnityEngine;

namespace Rating5
{
    public enum TimelineEventType
    {
        RedLight,   // lampu merah (boost panah otomatis muncul sebelum lampu)
        Ambulance,  // bubble ambulans di jalan
        Boost       // boost panah tambahan (opsional)
    }

    [Serializable]
    public class TimelineEvent
    {
        [Tooltip("Detik sejak gameplay mulai (60 = menit 1:00)")]
        public float time;
        public TimelineEventType type;
        public TimelineEvent(float time, TimelineEventType type) { this.time = time; this.type = type; }
    }

    /// <summary>
    /// Semua angka balancing. Edit lewat Inspector di Assets/_Rating5/Data.
    /// </summary>
    [CreateAssetMenu(menuName = "Rating5/Difficulty Settings")]
    public class DifficultySettings : ScriptableObject
    {
        public string displayName = "Sedang";
        [TextArea] public string description = "";

        [Header("Level")]
        [Tooltip("Panjang lintasan sampai rumah sakit (unit). Target ~4 menit pada kecepatan normal, timer kontraksi tetap 5 menit.")]
        public float targetDistance = 2600f;
        public float baseSpeed = 8f;

        [Header("Timer (kontraksi)")]
        public bool hasTimer = true;
        public float timeLimit = 300f;

        [Header("Mobil penghalang (repetisi)")]
        [Tooltip("Jarak antar baris mobil (unit). KECIL = lebih sering/padat, BESAR = lebih jarang.")]
        public float spawnGap = 13f;
        [Tooltip("Peluang 1 mobil per baris (sisanya 2 mobil).")]
        [Range(0, 1)] public float singleCarChance = 0.75f;
        [Tooltip("Jarak aman di awal game tanpa mobil (unit)")]
        public float startSafeDistance = 20f;

        [Header("Makin lama makin ngebut")]
        [Tooltip("Detik sampai bonus mencapai maksimum")]
        public float rampDuration = 270f;
        [Tooltip("Tambahan kecepatan maksimum (0.8 = +80%)")]
        public float maxSpeedBonus = 0.8f;
        [Tooltip("Tambahan kepadatan mobil maksimum (1.2 = +120%)")]
        public float maxDensityBonus = 1.2f;

        [Header("Polisi")]
        public float startChaseTime = 3f;
        [Tooltip("Detik tanpa tabrakan agar polisi kembali JAUH")]
        public float policeRecoverTime = 4f;
        public float policeApproachSpeed = 6f;

        [Header("Senggolan")]
        public float invincibleTime = 1f;
        [Range(0.1f, 1f)] public float slowFactor = 0.35f;
        public float slowDuration = 1.2f;

        [Header("Wanted (Sulit)")]
        public bool hasWanted = false;
        public int violationsPerStar = 1;
        [Tooltip("Index = jumlah bintang (0-5)")]
        public float[] obstacleBonus = { 0f, 0.10f, 0.20f, 0.35f, 0.50f, 0.70f };
        public float[] policeSpeedBonus = { 0f, 0f, 0.10f, 0.20f, 0.30f, 0.40f };
        public float recoverExtraPerStar = 0.5f;
        public int wrongWayFromStar = 2;
        [Range(0, 1)] public float wrongWayChance = 0.2f;

        [Header("Lampu merah (detail event)")]
        [Tooltip("Lampu muncul sejauh ini di atas layar")]
        public float lightLead = 22f;
        [Tooltip("Boost panah selalu ada, sejauh ini di bawah lampu")]
        public float boostBeforeLight = 14f;
        [Tooltip("Lampu jadi merah saat garis berada di Y ini. Makin kecil = pemain makin sempat lewat.")]
        public float lightRedY = 3f;
        [Tooltip("Kecepatan mobil yang menyeberang")]
        public float crossCarSpeed = 18f;
        [Tooltip("Jarak awal (X) mobil penyeberang dari tengah. Makin besar = mobil baru masuk jalan lebih lama")]
        public float crossStartX = 16f;

        [Header("Buff")]
        public float boostMultiplier = 1.7f;
        public float boostDuration = 1f;
        public float ambulanceDuration = 10f;

        [Header("Kemunculan Random Boost & Ambulans")]
        public float boostUnlockTime = 15f;
        public float boostMinInterval = 18f;
        public float boostMaxInterval = 32f;
        public float ambulanceUnlockTime = 60f;
        public float ambulanceMinInterval = 35f;
        public float ambulanceMaxInterval = 55f;

        [Header("Rage")]
        [Tooltip("Detik antar kemunculan item rage di jalan")]
        public float rageSpawnInterval = 2.5f;
        [Tooltip("Isi rage per item (0.1 = 10 item penuh)")]
        [Range(0.05f, 1f)] public float ragePerPickup = 0.1f;
        [Tooltip("Durasi mode Rage + Shield (detik)")]
        public float rageDuration = 6f;
        [Tooltip("Pengali kecepatan saat Rage aktif (1 = tanpa boost)")]
        public float rageSpeedMultiplier = 1f;

        [Header("Call Friends")]
        [Tooltip("Minimal progress jarak (0.5 = 50%) agar skill Call Friends bisa muncul saat tertabrak")]
        [Range(0f, 1f)] public float callFriendsMinProgress = 0.5f;
        [Tooltip("Durasi minigame tarik tambang tekan Space (detik)")]
        public float callFriendsQteDuration = 5f;
        [Tooltip("Durasi formasi panah 3 baris ojol (detik)")]
        public float callFriendsDuration = 10f;

        [Header("Toleransi Bumil")]
        [Tooltip("Poin maksimal bar toleransi bumil")]
        public float bumilMax = 30f;
        [Tooltip("Tambahan poin saat tersenggol (10 = 1/3 dari 30)")]
        public float bumilHitPoints = 10f;
        [Tooltip("Tambahan poin saat belok terlalu sering/zig-zag")]
        public float bumilSwervePoints = 2.5f;
        [Tooltip("Pengurangan poin per detik saat normal")]
        public float bumilDecayPerSec = 0.5f;
        [Tooltip("Pengurangan waktu kontraksi saat bar penuh (detik)")]
        public float bumilTimePenalty = 10f;

        [Header("TIMELINE kemunculan (detik sejak mulai) - sesuai GAME_JEM.md")]
        public List<TimelineEvent> timeline = DefaultTimeline();

        public static List<TimelineEvent> DefaultTimeline()
        {
            return new List<TimelineEvent>
            {
                new TimelineEvent(60f,  TimelineEventType.RedLight),   // 1:00 lampu #1 + panah
                new TimelineEvent(150f, TimelineEventType.RedLight),   // 2:30 lampu #2 + panah
                new TimelineEvent(210f, TimelineEventType.RedLight),   // 3:30 lampu #3 + panah
                new TimelineEvent(240f, TimelineEventType.RedLight),   // 4:00 lampu #4 + panah
            };
        }

        public static DifficultySettings CreateDefault(Difficulty d)
        {
            var s = CreateInstance<DifficultySettings>();
            switch (d)
            {
                case Difficulty.Easy:
                    s.displayName = "Mudah";
                    s.description = "Tanpa waktu. Polisi tetap mengejar.";
                    s.hasTimer = false;
                    s.spawnGap = 15f;
                    s.policeRecoverTime = 3f;
                    break;
                case Difficulty.Medium:
                    s.displayName = "Sedang";
                    s.description = "Ada batas waktu (kontraksi ibu).";
                    s.hasTimer = true;
                    s.timeLimit = 300f;
                    s.spawnGap = 13f;
                    s.policeRecoverTime = 4f;
                    break;
                case Difficulty.Hard:
                    s.displayName = "Sulit";
                    s.description = "Waktu + Wanted Level.";
                    s.hasTimer = true;
                    s.timeLimit = 300f;
                    s.hasWanted = true;
                    s.spawnGap = 11.5f;
                    s.policeRecoverTime = 4.5f;
                    break;
            }
            return s;
        }
    }
}
