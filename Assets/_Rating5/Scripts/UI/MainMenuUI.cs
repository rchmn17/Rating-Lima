using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Rating5
{
    public class MainMenuUI : MonoBehaviour
    {
        [Header("Audio")]
        public AudioClip launchingClip;

        static readonly string[] Names = { "Mudah", "Sedang", "Sulit" };
        static readonly string[] Desc =
        {
            "Tanpa waktu. Polisi tetap mengejar.\nCocok untuk menikmati cerita.",
            "Ada batas waktu (kontraksi ibu).\nPolisi mengejar.",
            "Waktu + Wanted Level.\nMakin banyak pelanggaran, obstacle & polisi makin brutal."
        };

        void Start()
        {
#if UNITY_EDITOR
            if (launchingClip == null)
                launchingClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/audio/launching.mp3");
#endif
            if (launchingClip != null)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.clip = launchingClip;
                src.loop = true;
                src.volume = 0.7f;
                src.Play();
            }
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && (kb.enterKey.wasPressedThisFrame)) StartGame();
        }

        void StartGame()
        {
            GameSession.cutscene = CutsceneType.Intro;
            SceneManager.LoadScene(GameSession.skipCutscene ? SceneNames.Gameplay : SceneNames.Cutscene);
        }

        void OnGUI()
        {
            Ui.Begin();
            Ui.Fill(new Rect(0, 0, Ui.W, Ui.H), new Color(0.08f, 0.08f, 0.13f));
            float cx = Ui.W / 2f;
            Ui.Text(new Rect(cx - 400, 50, 800, 110), "RATING 5", 96, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.2f));
            Ui.Text(new Rect(cx - 400, 160, 800, 40), "Lose to Win", 28, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.7f));

            Ui.Text(new Rect(cx - 400, 240, 800, 36), "Pilih tingkat kesulitan:", 24, TextAnchor.MiddleCenter);
            for (int i = 0; i < 3; i++)
            {
                var r = new Rect(cx - 400 + i * 270, 285, 260, 70);
                bool sel = (int)GameSession.difficulty == i;
                if (sel) Ui.Fill(new Rect(r.x - 5, r.y - 5, r.width + 10, r.height + 10), new Color(1f, 0.85f, 0.2f));
                if (Ui.Button(r, Names[i], 30)) GameSession.difficulty = (Difficulty)i;
            }
            Ui.Text(new Rect(cx - 400, 370, 800, 80), Desc[(int)GameSession.difficulty], 22, TextAnchor.UpperCenter);

            if (Ui.Button(new Rect(cx - 150, 470, 300, 70), "MULAI (Enter)", 32)) StartGame();
            if (Ui.Button(new Rect(cx - 150, 555, 300, 44), "Lewati cutscene: " + (GameSession.skipCutscene ? "YA" : "TIDAK"), 20))
                GameSession.skipCutscene = !GameSession.skipCutscene;
            if (Ui.Button(new Rect(cx - 150, 610, 300, 44), "Keluar", 20)) Application.Quit();
        }
    }
}

