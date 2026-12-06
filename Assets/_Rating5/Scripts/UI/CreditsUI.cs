using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Rating5
{
    public class CreditsUI : MonoBehaviour
    {
        public Font uiFont;

        [TextArea(8, 30)]
        public string creditsText =
            "RATING 5\nTema: Lose to Win\n\n\n" +
            "DEVELOPER\nTeam DPS'C\n\n" +
            "Game Designer\nZahwan Ardy Septian Ridwan\n\n" +
            "Game Artist\nMuh. Faturachman\n\n" +
            "Game Program\nMuh. Faturachman\n\n\n" +
            "MUSIC & SOUND\nPixabay & Freesound\n\n\n" +
            "SPECIAL THANKS\nTUHAN YME\ngamitechgamejam\nKawan-kawan yang turut memberi saran & masukan\n\n\n" +
            "Terima kasih sudah bermain!";

        float t;

        void Start()
        {
#if UNITY_EDITOR
            if (uiFont == null)
                uiFont = UnityEditor.AssetDatabase.LoadAssetAtPath<Font>("Assets/art/ui/font/Early GameBoy.ttf");
#endif
        }

        void Update()
        {
            t += Time.deltaTime;
            var kb = Keyboard.current;
            var ms = Mouse.current;
            bool exit = (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) ||
                        (ms != null && ms.leftButton.wasPressedThisFrame);
            if (exit || t > 35f) SceneManager.LoadScene(SceneNames.MainMenu);
        }

        void OnGUI()
        {
            Ui.Begin();
            Ui.Fill(new Rect(0, 0, Ui.W, Ui.H), Color.black);
            float cx = Ui.W * 0.5f;
            Ui.Text(new Rect(cx - 460f, Ui.H - t * 55f, 920f, 1600f), creditsText, 22, TextAnchor.UpperCenter, Color.white, uiFont);
            Ui.Text(new Rect(cx - 480f, Ui.H - 36f, 960f, 28f), "KLIK / SPACE / ESC: KEMBALI KE MENU", 13, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.5f), uiFont);
        }
    }
}
