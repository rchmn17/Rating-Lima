using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Rating5
{
    public class MainMenuUI : MonoBehaviour
    {
        [Header("Audio")]
        public AudioClip launchingClip;
        public AudioClip menuBgmClip;
        public AudioClip clickClip;

        [Header("UI Art")]
        public Sprite logoDps;
        public Sprite background;
        public Sprite uiWindow;
        public Sprite uiButton;
        public Sprite uiBar;
        public Sprite uiWheel;
        public Font uiFont;

        AudioSource musicSrc, sfxSrc;
        bool showSettings;
        float splashTime, launchDuration = 6f, menuFade = 1f;
        const float LogoAppearTime = 4.0f;
        const float FadeTime = 0.6f;

        void Start()
        {
            GameSession.difficulty = Difficulty.Medium;
            LoadDefaultAssets();

            sfxSrc = gameObject.AddComponent<AudioSource>();
            Ui.SetClick(sfxSrc, clickClip);

            musicSrc = gameObject.AddComponent<AudioSource>();
            musicSrc.clip = menuBgmClip;
            musicSrc.loop = true;
            musicSrc.volume = 0.55f * GameSession.musicVolume;

            if (!GameSession.logoShown)
            {
                if (launchingClip != null)
                {
                    launchDuration = Mathf.Max(LogoAppearTime + FadeTime * 2f + 0.5f, launchingClip.length);
                    sfxSrc.PlayOneShot(launchingClip, GameSession.sfxVolume);
                }
                else launchDuration = 6f;
            }
            else
            {
                menuFade = 0f;
                if (menuBgmClip != null) musicSrc.Play();
            }
        }

        void LoadDefaultAssets()
        {
#if UNITY_EDITOR
            if (launchingClip == null)
                launchingClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/audio/launching.mp3");
            if (menuBgmClip == null)
                menuBgmClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/audio/bgm_gameplay.mp3");
            if (clickClip == null)
                clickClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/audio/click_EDITED.wav");
            if (logoDps == null)
                logoDps = LoadSprite("Assets/art/ui/logo DPS.png");
            if (background == null)
                background = LoadSprite("Assets/art/cutscene/main menu.png");
            const string win = "Assets/art/ui/window.png";
            if (uiWindow == null) uiWindow = FindSlice(win, "window");
            if (uiButton == null) uiButton = FindSlice(win, "button");
            if (uiBar == null) uiBar = FindSlice(win, "bar");
            if (uiWheel == null) uiWheel = FindSlice(win, "wheel");
            if (uiFont == null)
                uiFont = UnityEditor.AssetDatabase.LoadAssetAtPath<Font>("Assets/art/ui/font/Early GameBoy.ttf");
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

        static Sprite FindSlice(string path, string sliceName)
        {
            var all = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path);
            for (int i = 0; i < all.Length; i++)
                if (all[i] is Sprite s && s.name == sliceName) return s;
            return LoadSprite(path);
        }
#endif

        void Update()
        {
            if (!GameSession.logoShown)
            {
                splashTime += Time.deltaTime;
                if (splashTime >= launchDuration)
                {
                    GameSession.logoShown = true;
                    menuFade = 1f;
                    if (menuBgmClip != null && !musicSrc.isPlaying) musicSrc.Play();
                }
                return;
            }
            if (menuFade > 0f) menuFade = Mathf.Max(0f, menuFade - Time.deltaTime / FadeTime);

            if (musicSrc != null) musicSrc.volume = 0.55f * GameSession.musicVolume;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (showSettings && kb.escapeKey.wasPressedThisFrame) showSettings = false;
                else if (!showSettings && kb.enterKey.wasPressedThisFrame) StartGame();
            }
        }

        void StartGame()
        {
            GameSession.difficulty = Difficulty.Medium;
            GameSession.cutscene = CutsceneType.Intro;
            SceneManager.LoadScene(SceneNames.Cutscene);
        }

        void OnGUI()
        {
            Ui.Begin();

            if (!GameSession.logoShown)
            {
                Ui.Fill(new Rect(0, 0, Ui.W, Ui.H), Color.black);
                if (splashTime >= LogoAppearTime && logoDps != null)
                {
                    float fadeAlpha = 0f;
                    if (splashTime < LogoAppearTime + FadeTime)
                        fadeAlpha = 1f - (splashTime - LogoAppearTime) / FadeTime;
                    else if (splashTime > launchDuration - FadeTime)
                        fadeAlpha = (splashTime - (launchDuration - FadeTime)) / FadeTime;

                    float asp = logoDps.textureRect.width / logoDps.textureRect.height;
                    float h = 360f, w = h * asp;
                    if (w > Ui.W - 80f) { w = Ui.W - 80f; h = w / asp; }
                    Ui.Sprite(new Rect((Ui.W - w) * 0.5f, (Ui.H - h) * 0.5f, w, h), logoDps);
                    if (fadeAlpha > 0.01f)
                        Ui.Fill(new Rect(0, 0, Ui.W, Ui.H), new Color(0, 0, 0, Mathf.Clamp01(fadeAlpha)));
                }
                return;
            }

            Ui.Fill(new Rect(0, 0, Ui.W, Ui.H), new Color(0.08f, 0.08f, 0.09f));

            if (background != null)
            {
                float imgAspect = background.textureRect.width / background.textureRect.height;
                float fitH = Ui.H, fitW = fitH * imgAspect;
                if (fitW > Ui.W) { fitW = Ui.W; fitH = fitW / imgAspect; }
                Rect bgR = new Rect((Ui.W - fitW) * 0.5f, (Ui.H - fitH) * 0.5f, fitW, fitH);
                Ui.Sprite(bgR, background);
            }

            float cx = Ui.W * 0.5f;
            float posterRight = cx + (Ui.H * (4f / 3f)) * 0.5f;
            float bw = 86f * 3.0f, bh = 25f * 3.0f;
            float bx = Mathf.Min(Ui.W - bw - 32f, posterRight - bw - 44f);

            if (!showSettings)
            {
                if (Ui.SpriteButton(new Rect(bx, 495f, bw, bh), uiButton, "NARIK", 22, Ui.ArmyGreen, uiFont))
                    StartGame();
                if (Ui.SpriteButton(new Rect(bx, 585f, bw, bh), uiButton, "PENGATURAN", 18, Ui.ArmyGreen, uiFont))
                    showSettings = true;
            }
            else
            {
                Ui.Fill(new Rect(0, 0, Ui.W, Ui.H), new Color(0, 0, 0, 0.65f));
                float ww = 181f * 3.5f, wh = 132f * 3.5f;
                float wx = cx - ww * 0.5f, wy = (Ui.H - wh) * 0.5f;

                if (uiWindow != null) Ui.Sprite(new Rect(wx, wy, ww, wh), uiWindow);
                else Ui.Fill(new Rect(wx, wy, ww, wh), new Color(0.85f, 0.85f, 0.8f));

                Ui.Text(new Rect(wx, wy + 34f, ww, 50f), "PENGATURAN", 28, TextAnchor.MiddleCenter, Ui.ArmyGreen, uiFont, false);

                float barW = 85f * 3.4f, barH = 16f * 3.0f;
                float lx = wx + 62f;
                float barX = wx + ww - barW - 62f;

                Ui.Text(new Rect(lx, wy + 130f, 160f, 48f), "MUSIC", 20, TextAnchor.MiddleLeft, Ui.ArmyGreen, uiFont, false);
                GameSession.musicVolume = Ui.VolumeSlider(new Rect(barX, wy + 130f, barW, barH), uiBar, uiWheel, GameSession.musicVolume);

                Ui.Text(new Rect(lx, wy + 215f, 160f, 48f), "SFX", 20, TextAnchor.MiddleLeft, Ui.ArmyGreen, uiFont, false);
                GameSession.sfxVolume = Ui.VolumeSlider(new Rect(barX, wy + 215f, barW, barH), uiBar, uiWheel, GameSession.sfxVolume);

                float cbw = 86f * 2.6f, cbh = 25f * 2.6f;
                if (Ui.SpriteButton(new Rect(cx - cbw - 14f, wy + wh - cbh - 42f, cbw, cbh), uiButton, "TUTUP", 18, Ui.ArmyGreen, uiFont))
                    showSettings = false;
                if (Ui.SpriteButton(new Rect(cx + 14f, wy + wh - cbh - 42f, cbw, cbh), uiButton, "KELUAR", 18, Ui.ArmyGreen, uiFont))
                    Application.Quit();
            }

            if (menuFade > 0.01f)
                Ui.Fill(new Rect(0, 0, Ui.W, Ui.H), new Color(0, 0, 0, menuFade));
        }
    }
}
