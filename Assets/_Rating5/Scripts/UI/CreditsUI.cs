using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Rating5
{
    public class CreditsUI : MonoBehaviour
    {
        [TextArea(5, 20)]
        public string creditsText =
            "RATING 5\n\nTema: Lose to Win\n\n\nGame Design\n[Nama Anda]\n\nProgramming\n[Nama Anda]\n\nArt\n[Nama Anda]\n\nMusic & SFX\n[Nama Anda]\n\n\nTerima kasih sudah bermain!\n\n(Bayi itu diberi nama seperti nama Abang ojol.)";
        float t;

        void Update()
        {
            t += Time.deltaTime;
            var kb = Keyboard.current;
            var ms = Mouse.current;
            bool exit = (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) ||
                        (ms != null && ms.leftButton.wasPressedThisFrame);
            if (exit || t > 40f) SceneManager.LoadScene(SceneNames.MainMenu);
        }

        void OnGUI()
        {
            Ui.Begin();
            Ui.Fill(new Rect(0, 0, Ui.W, Ui.H), Color.black);
            float cx = Ui.W / 2f;
            Ui.Text(new Rect(cx - 400, Ui.H - t * 50f, 800, 1200), creditsText, 32, TextAnchor.UpperCenter);
            Ui.Text(new Rect(cx - 480, Ui.H - 40, 960, 30), "Klik / Space / Esc: kembali ke menu", 16, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.5f));
        }
    }
}

