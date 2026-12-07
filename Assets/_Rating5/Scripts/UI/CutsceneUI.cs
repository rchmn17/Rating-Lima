using UnityEngine;
using UnityEngine.SceneManagement;

namespace Rating5
{
    public class CutsceneUI : MonoBehaviour
    {
        [Tooltip("Urutan gambar Intro: scene1_A, scene1_B, scene2_A, scene2_B")]
        public Sprite[] introImages;
        [Tooltip("Urutan gambar Ending: scene3, bintang lima")]
        public Sprite[] endingImages;
        public Font uiFont;

        [Header("Audio Cutscene")]
        public AudioClip musicScene1;
        public AudioClip ambienceScene1;
        public AudioClip musicScene2;
        public AudioClip musicScene3;
        public AudioClip sfxNotification;
        public AudioClip sfxTancapGas;
        public AudioClip sfxNgosNgosan;
        public AudioClip sfxScream;
        public AudioClip sfxPolice;
        public AudioClip sfxStart;
        public AudioClip sfxVictory;
        public AudioClip sfxTyping;

        struct Slide
        {
            public Sprite img;
            public string[] lines;
            public AudioClip[] lineSfx;
            public AudioClip music;
            public AudioClip ambience;
            public string fallbackLabel;
        }

        Slide[] slides;
        int slideIdx, lineIdx;
        float fade = 1f;
        bool fadingOut, lineStarted, startingGameplay;
        float typeProgress, holdTimer, startDelay;
        const float CharsPerSec = 16f;
        const float HoldAfterLine = 2.0f;

        AudioSource musicSrc, ambSrc, sfxSrc, lineSfxSrc, typeSrc;
        AudioClip curMusic, curAmb;

        void Start()
        {
            LoadDefaultAssets();
            sfxSrc = gameObject.AddComponent<AudioSource>();
            lineSfxSrc = gameObject.AddComponent<AudioSource>();
            musicSrc = gameObject.AddComponent<AudioSource>(); musicSrc.loop = true;
            ambSrc = gameObject.AddComponent<AudioSource>(); ambSrc.loop = true;
            if (sfxTyping != null)
            {
                typeSrc = gameObject.AddComponent<AudioSource>();
                typeSrc.clip = sfxTyping;
                typeSrc.loop = true;
                typeSrc.volume = 0.1875f * GameSession.sfxVolume;
            }

            bool intro = GameSession.cutscene == CutsceneType.Intro;
            if (intro)
            {
                slides = new[]
                {
                    new Slide
                    {
                        img = GetImg(introImages, 0),
                        music = musicScene1,
                        ambience = ambienceScene1,
                        fallbackLabel = "[Scene 1 A - Mulyono menatap HP]",
                        lines = new[]
                        {
                            "Mulyono, seorang driver ojol yang setiap hari berjibaku di jalan.",
                            "Dulunya dia seorang berdasi yang sukses.",
                            "Namun, terlalu keras mengejar dunia...",
                            "Sampai tak sempat mengantar putranya ke rumah sakit.",
                            "Putranya meninggal... karena terlambat diobati..."
                        },
                        lineSfx = new AudioClip[5]
                    },
                    new Slide
                    {
                        img = GetImg(introImages, 1),
                        music = musicScene1,
                        ambience = ambienceScene1,
                        fallbackLabel = "[Scene 1 B - Notifikasi order masuk]",
                        lines = new[]
                        {
                            "[Notifikasi penumpang masuk!]",
                            "Lalu dia langsung menancap gas menuju lokasi penjemputan."
                        },
                        lineSfx = new[] { sfxNotification, sfxTancapGas }
                    },
                    new Slide
                    {
                        img = GetImg(introImages, 2),
                        music = musicScene2,
                        ambience = null,
                        fallbackLabel = "[Scene 2 A - Sri kesakitan kontraksi]",
                        lines = new[]
                        {
                            "Sri: \"Akhh... Pak, cepat ya pak ke rumah sakit!\"",
                            "Mulyono: \"Ya ampun, Mbae, udah kontraksi besar ini...\"",
                            "Mulyono: \"Saya bantu naik biar langsung ngebut ke rumah sakit.\""
                        },
                        lineSfx = new[] { sfxNgosNgosan, null, null }
                    },
                    new Slide
                    {
                        img = GetImg(introImages, 3),
                        music = musicScene2,
                        ambience = null,
                        fallbackLabel = "[Scene 2 B - Mulyono tancap gas]",
                        lines = new[]
                        {
                            "Sri mencengkeram keras dan terus berteriak kesakitan.",
                            "Mulyono langsung tancap gas ke rumah sakit...",
                            "Tanpa memedulikan padatnya lalu lintas dan lampu merah."
                        },
                        lineSfx = new[] { sfxScream, sfxTancapGas, null }
                    },
                    new Slide
                    {
                        img = null,
                        music = musicScene2,
                        ambience = null,
                        fallbackLabel = "",
                        lines = new[]
                        {
                            "Polisi yang sedang bersantai, melihat Mulyono yang sedang ngebut.",
                            "Polisi mengejar!!!"
                        },
                        lineSfx = new[] { null, sfxPolice }
                    }
                };
            }
            else
            {
                slides = new[]
                {
                    new Slide
                    {
                        img = GetImg(endingImages, 0),
                        music = musicScene3,
                        ambience = null,
                        fallbackLabel = "[Scene 3 - Di balik jeruji besi]",
                        lines = new[]
                        {
                            "Pak Mulyono berada di balik jeruji besi, dijenguk oleh Sri.",
                            "Sri: \"Saya tidak tahu harus berterima kasih seperti apa.\"",
                            "Sri: \"Tanpa bapak saya akan kehilangan bayi ini...\"",
                            "Sri: \"Jika itu terjadi, saya akan terus dihantui penyesalan...\"",
                            "Sri: \"Atas kegagalan, baik sebagai manusia maupun perempuan.\"",
                            "[Bayinya menangis...]",
                            "Sri: \"Ututututu... Dengan hadirnya bayi ini...\"",
                            "Sri: \"Saya punya kekuatan teguh untuk melanjutkan hidup.\"",
                            "Sri: \"Memberi tempat layak, makanan bergizi, dan pendidikan tinggi.\"",
                            "Mulyono tersenyum bahagia melihat momen tersebut.",
                            "Mulyono: \"Ya!!!\"",
                            "Mulyono: \"Jagalah dia baik-baik...\"",
                            "Mulyono: \"Dulu aku melepaskan satu tangan...\"",
                            "Mulyono: \"Dan aku menghabiskan sisa hidupku untuk menyesalinya...\""
                        },
                        lineSfx = new AudioClip[14]
                    },
                    new Slide
                    {
                        img = GetImg(endingImages, 1),
                        music = musicScene3,
                        ambience = null,
                        fallbackLabel = "[Bintang Lima]",
                        lines = new[]
                        {
                            "RATING 5 — Terima kasih, Pak Mulyono."
                        },
                        lineSfx = new AudioClip[1]
                    }
                };
            }

            ApplySlideAudio();
        }

        void ApplySlideAudio()
        {
            if (slides == null || slideIdx >= slides.Length) return;
            var s = slides[slideIdx];
            if (s.music != curMusic)
            {
                curMusic = s.music;
                if (curMusic != null) { musicSrc.clip = curMusic; musicSrc.volume = 0.55f * GameSession.musicVolume; musicSrc.Play(); }
                else musicSrc.Stop();
            }
            if (s.ambience != curAmb)
            {
                curAmb = s.ambience;
                if (curAmb != null) { ambSrc.clip = curAmb; ambSrc.volume = 0.4f * GameSession.sfxVolume; ambSrc.Play(); }
                else ambSrc.Stop();
            }
        }

        void LoadDefaultAssets()
        {
#if UNITY_EDITOR
            if (introImages == null || introImages.Length < 4)
            {
                introImages = new[]
                {
                    LoadSprite("Assets/art/cutscene/scene1_A.png"),
                    LoadSprite("Assets/art/cutscene/scene1_B.png"),
                    LoadSprite("Assets/art/cutscene/scene2_A.png"),
                    LoadSprite("Assets/art/cutscene/scene2_B.png"),
                };
            }
            if (endingImages == null || endingImages.Length < 2)
            {
                endingImages = new[]
                {
                    LoadSprite("Assets/art/cutscene/scene3.png"),
                    LoadSprite("Assets/art/cutscene/bintang lima.png"),
                };
            }
            if (uiFont == null)
                uiFont = UnityEditor.AssetDatabase.LoadAssetAtPath<Font>("Assets/art/ui/font/Early GameBoy.ttf");

            const string na = "Assets/audio/new/";
            if (musicScene1 == null) musicScene1 = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(na + "00-25 scoring opengin custscene morning.mp3");
            if (ambienceScene1 == null) ambienceScene1 = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(na + "ambiyence cutscene.mp3");
            if (musicScene2 == null) musicScene2 = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(na + "scoring opening cutscene tegang.mp3");
            if (musicScene3 == null) musicScene3 = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(na + "scoring closing cutscene 3 (dramamelankolis).mp3");
            if (sfxNotification == null) sfxNotification = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(na + "notification.mp3");
            if (sfxTancapGas == null) sfxTancapGas = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(na + "tancap gas cutscene.mp3");
            if (sfxNgosNgosan == null) sfxNgosNgosan = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(na + "suara wanita ngos-ngosan cutscene.mp3");
            if (sfxScream == null) sfxScream = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(na + "suara woman scream kareka kontraksi.mp3");
            if (sfxPolice == null) sfxPolice = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/audio/police.wav");
            if (sfxStart == null) sfxStart = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(na + "Start.mp3");
            if (sfxVictory == null) sfxVictory = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/audio/victory.mp3");
            if (sfxTyping == null) sfxTyping = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(na + "typing dialog.wav");
#endif
        }

#if UNITY_EDITOR
        static Sprite LoadSprite(string path)
        {
            var all = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path);
            for (int i = 0; i < all.Length; i++)
                if (all[i] is Sprite s) return s;
            return UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
#endif

        static Sprite GetImg(Sprite[] arr, int idx)
        {
            return (arr != null && idx >= 0 && idx < arr.Length) ? arr[idx] : null;
        }

        public static GameObject PersistentBgm;

        void Finish()
        {
            if (typeSrc != null) typeSrc.Stop();
            if (GameSession.cutscene == CutsceneType.Intro)
            {
                if (musicSrc != null) musicSrc.Stop();
                if (ambSrc != null) ambSrc.Stop();
                if (sfxSrc != null && sfxStart != null)
                {
                    startingGameplay = true;
                    sfxSrc.PlayOneShot(sfxStart, GameSession.sfxVolume);
                    startDelay = Mathf.Clamp(sfxStart.length, 0.8f, 3.0f);
                }
                else
                {
                    SceneManager.LoadScene(SceneNames.Gameplay);
                }
            }
            else
            {
                // biarkan BGM Scene 3 terus berlanjut sampai Credit Scene
                if (musicSrc != null && musicSrc.isPlaying)
                {
                    var keeper = new GameObject("CutsceneBgmKeeper");
                    var ks = keeper.AddComponent<AudioSource>();
                    ks.clip = musicSrc.clip;
                    ks.loop = true;
                    ks.volume = musicSrc.volume;
                    ks.time = musicSrc.time;
                    ks.Play();
                    DontDestroyOnLoad(keeper);
                    PersistentBgm = keeper;
                    musicSrc.Stop();
                }
                SceneManager.LoadScene(SceneNames.Credits);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (startingGameplay)
            {
                startDelay -= dt;
                if (startDelay <= 0f) SceneManager.LoadScene(SceneNames.Gameplay);
                return;
            }
            if (slides == null || slideIdx >= slides.Length) return;
            bool typingNow = false;

            if (fadingOut)
            {
                fade = Mathf.Min(1f, fade + dt * 2.2f);
                if (fade >= 1f)
                {
                    if (lineSfxSrc != null && lineSfxSrc.isPlaying) lineSfxSrc.Stop();
                    fadingOut = false;
                    slideIdx++;
                    lineIdx = 0;
                    lineStarted = false;
                    typeProgress = 0f;
                    holdTimer = 0f;
                    if (slideIdx >= slides.Length) { Finish(); return; }
                    ApplySlideAudio();
                }
            }
            else
            {
                fade = Mathf.Max(0f, fade - dt * 1.8f);
                if (fade <= 0.15f && lineIdx < slides[slideIdx].lines.Length)
                {
                    if (!lineStarted)
                    {
                        lineStarted = true;
                        var ls = slides[slideIdx].lineSfx;
                        if (ls != null && lineIdx < ls.Length && ls[lineIdx] != null && lineSfxSrc != null)
                        {
                            lineSfxSrc.clip = ls[lineIdx];
                            lineSfxSrc.volume = GameSession.sfxVolume;
                            lineSfxSrc.Play();
                        }
                    }

                    int len = slides[slideIdx].lines[lineIdx].Length;
                    if (typeProgress < len)
                    {
                        typeProgress = Mathf.Min(len, typeProgress + CharsPerSec * dt);
                        bool isBintangLima = GameSession.cutscene == CutsceneType.Ending && slideIdx == 1;
                        if (!isBintangLima) typingNow = true;
                    }
                    else
                    {
                        holdTimer += dt;
                        if (holdTimer >= HoldAfterLine)
                        {
                            holdTimer = 0f;
                            typeProgress = 0f;
                            lineStarted = false;
                            lineIdx++;
                            if (lineIdx >= slides[slideIdx].lines.Length)
                                fadingOut = true;
                        }
                    }
                }
            }

            if (typeSrc != null)
            {
                if (typingNow && !typeSrc.isPlaying) typeSrc.Play();
                else if (!typingNow && typeSrc.isPlaying) typeSrc.Stop();
            }
        }

        void OnGUI()
        {
            if (slides == null || slideIdx >= slides.Length) return;
            Ui.Begin();
            Ui.Fill(new Rect(0, 0, Ui.W, Ui.H), Color.black);

            var s = slides[slideIdx];
            float cx = Ui.W * 0.5f;

            if (s.img != null)
            {
                float asp = s.img.textureRect.width / s.img.textureRect.height;
                float fitH = Ui.H, fitW = fitH * asp;
                if (fitW > Ui.W) { fitW = Ui.W; fitH = fitW / asp; }
                Ui.Sprite(new Rect(cx - fitW * 0.5f, (Ui.H - fitH) * 0.5f, fitW, fitH), s.img);
            }
            else if (!string.IsNullOrEmpty(s.fallbackLabel))
            {
                float fw = Ui.H * (4f / 3f);
                Rect imgR = new Rect(cx - fw * 0.5f, 0f, fw, Ui.H);
                Ui.Fill(imgR, new Color(1, 1, 1, 0.08f));
                Ui.Text(imgR, s.fallbackLabel, 22, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.5f));
            }

            if (fade < 0.7f && lineIdx < s.lines.Length)
            {
                float alpha = Mathf.Clamp01(1f - fade * 1.4f);
                string full = s.lines[lineIdx];
                int count = Mathf.Clamp(Mathf.FloorToInt(typeProgress), 0, full.Length);
                string shown = full.Substring(0, count);

                // beri warna pada nama pembicara (Mulyono = hijau, Sri = merah muda)
                string speaker = full.StartsWith("Mulyono:") ? "Mulyono:" : (full.StartsWith("Sri:") ? "Sri:" : null);
                if (speaker != null && shown.Length > 0)
                {
                    string hex = speaker == "Mulyono:" ? "#52EB6B" : "#FF85B8";
                    int pre = Mathf.Min(shown.Length, speaker.Length);
                    shown = "<color=" + hex + ">" + shown.Substring(0, pre) + "</color>" + shown.Substring(pre);
                }

                float frameW = Mathf.Min(Ui.W, Ui.H * (4f / 3f));
                float frameX = cx - frameW * 0.5f;
                if (s.img == null)
                {
                    Ui.Text(new Rect(frameX + 60f, Ui.H * 0.5f - 110f, frameW - 120f, 220f), shown, 24, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, alpha), uiFont);
                }
                else
                {
                    Ui.Fill(new Rect(frameX + 24f, Ui.H - 122f, frameW - 48f, 96f), new Color(0.05f, 0.05f, 0.06f, 0.82f * alpha));
                    Ui.Text(new Rect(frameX + 44f, Ui.H - 114f, frameW - 88f, 80f), shown, 17, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, alpha), uiFont);
                }
            }

            if (fade > 0.01f)
                Ui.Fill(new Rect(0, 0, Ui.W, Ui.H), new Color(0, 0, 0, fade));
        }
    }
}
