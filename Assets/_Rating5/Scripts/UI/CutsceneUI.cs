using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Rating5
{
    public class CutsceneUI : MonoBehaviour
    {
        [Tooltip("Opsional: gambar per slide (intro lalu ending). Kosong = kotak placeholder.")]
        public Sprite[] introImages;
        public Sprite[] endingImages;

        struct Slide { public string text; public Color bg; public string label; }
        Slide[] slides;
        Sprite[] images;
        int idx;

        void Start()
        {
            bool intro = GameSession.cutscene == CutsceneType.Intro;
            images = intro ? introImages : endingImages;
            if (intro)
            {
                slides = new[]
                {
                    new Slide { bg = new Color(0.05f, 0.05f, 0.15f), label = "[Ojol menerima order di malam hari]",
                        text = "Malam hari. Sebuah order masuk di aplikasi ojol..." },
                    new Slide { bg = new Color(0.15f, 0.05f, 0.1f), label = "[Ibu hamil memegangi perutnya]",
                        text = "\"Bang... ketuban saya pecah... tolong cepat ke rumah sakit...\"" },
                    new Slide { bg = new Color(0.2f, 0.05f, 0.05f), label = "[Lampu merah di depan, polisi di belakang]",
                        text = "Di depan, lampu merah menyala. Di belakang, sirene polisi meraung." },
                    new Slide { bg = new Color(0.1f, 0.1f, 0.1f), label = "[Motor melesat]",
                        text = "\"Maaf, Pak Polisi...\"\n\nBRRRMMMM!" },
                };
            }
            else
            {
                string stars = Ui.Stars(5, 5);
                slides = new[]
                {
                    new Slide { bg = new Color(0.05f, 0.15f, 0.12f), label = "[Rumah sakit, bayi lahir]",
                        text = "Di rumah sakit, sang ibu melahirkan dengan selamat. Bayinya sehat." },
                    new Slide { bg = new Color(0.05f, 0.05f, 0.2f), label = "[Polisi memborgol ojol]",
                        text = "Polisi tiba.\n\"Anda ditangkap karena melakukan " + GameSession.violations + " pelanggaran lalu lintas.\"" },
                    new Slide { bg = new Color(0.1f, 0.1f, 0.1f), label = "[Ojol di balik jeruji, tersenyum menatap HP]",
                        text = "Di balik jeruji, HP bergetar:\nRating 5.0 " + stars +
                               "\n\"Terima kasih Bang, anak saya namai seperti nama Abang.\"" },
                };
            }
        }

        void Next()
        {
            idx++;
            if (idx >= slides.Length) Finish();
        }

        void Finish()
        {
            if (GameSession.cutscene == CutsceneType.Intro) SceneManager.LoadScene(SceneNames.Gameplay);
            else SceneManager.LoadScene(SceneNames.Credits);
        }

        void Update()
        {
            var kb = Keyboard.current;
            var ms = Mouse.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) { Finish(); return; }
            bool adv = (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) ||
                       (ms != null && ms.leftButton.wasPressedThisFrame);
            if (adv) Next();
        }

        void OnGUI()
        {
            if (slides == null || idx >= slides.Length) return;
            Ui.Begin();
            var s = slides[idx];
            Ui.Fill(new Rect(0, 0, Ui.W, Ui.H), s.bg);
            float cx = Ui.W / 2f;
            var img = new Rect(cx - 360, 60, 720, 360);
            if (images != null && idx < images.Length && images[idx] != null)
                GUI.DrawTexture(img, images[idx].texture, ScaleMode.ScaleToFit);
            else
            {
                Ui.Fill(img, new Color(1, 1, 1, 0.12f));
                Ui.Text(img, s.label, 22, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.6f));
            }
            Ui.Text(new Rect(cx - 480, 440, 960, 170), s.text, 32, TextAnchor.UpperCenter);
            Ui.Text(new Rect(cx - 480, Ui.H - 50, 960, 30), "Klik / Space: lanjut     Esc: lewati", 18, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.6f));
        }
    }
}

