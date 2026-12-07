using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Rating5
{
    public class CreditsUI : MonoBehaviour
    {
        public Font uiFont;

        [System.NonSerialized]
        public string creditsText =
            "RATING LIMA\n" +
            "THEME \"LOSE TO WIN\"\n\n\n" +
            "CHARACTERS\n" +
            "MULYONO\n" +
            "SRI\n" +
            "POLISI\n\n\n" +
            "DEVELOPER\n" +
            "Team DPS'C\n\n" +
            "Game Designer\n" +
            "Zahwan Ardy Septian Ridwan\n\n" +
            "Game Artist\n" +
            "Mohammad Eka Faturachman\n\n" +
            "Game Program\n" +
            "Mohammad Eka Faturachman\n\n\n" +
            "ASSET\n\n" +
            "VISUAL\n" +
            "Cars - TMD Studios - itch.io\n\n" +
            "MUSIC\n" +
            "Drama - Leberch - Pixabay\n" +
            "Tension - Tension Music - YevhenAstafiev - Pixabay\n" +
            "Aesthetic Morning Routine - Bbibbilaaa - Pixabay\n" +
            "RPG Battle | Chiptune Video Game Music - NickPanek - Pixabay\n\n" +
            "SFX\n" +
            "Epic Hybrid Logo - Ivan_Luzan - Pixabay\n" +
            "8 Bit Video Game Fail - version 3 - Make_More_Sound - Pixabay\n" +
            "8 Bit Video Game Win Level Sound - Version 1 - Make_More_Sound - Pixabay\n" +
            "Noisy City Traffic Ambience - FadingEmbersAudio - Pixabay\n" +
            "FF scooter driving by - mycuppatea - Pixabay\n" +
            "Ambulance - sofialomba (Freesound) - Pixabay\n" +
            "Police Siren - DRAGON-STUDIO - Pixabay\n" +
            "Car Honk - DRAGON-STUDIO - Pixabay\n" +
            "Pregnant Woman Breathing_female - dmoran87 (Freesound) - Pixabay\n" +
            "Sound Effect - Car Crash - u_mgq59j5ayf - Pixabay\n" +
            "Car Horn 02 - Universfield - Pixabay\n" +
            "Automobile Horn 02 - Universfield - Pixabay\n" +
            "Coin recieved - RibhavAgrawal - Pixabay\n" +
            "8-Bit Menu Select - Chisper - Pixabay\n" +
            "Countdown Sound Effect 8-bit - Lesiakower - Pixabay\n" +
            "Nature Ambience - u_vr5icvkppa - Pixabay\n" +
            "Notification Sound Effect - DRAGON-STUDIO - Pixabay\n" +
            "Motorcycle Engine Rev - TanwerAman - Pixabay\n" +
            "20200620 Women out of breath, in woods - lekinggo (Freesound) - Pixabay\n" +
            "Woman scream - Vidrik (Freesound) - Pixabay\n" +
            "Keyboard Typing Sound Effect - Desastar - Pixabay\n\n\n" +
            "SPECIAL THANKS\n" +
            "TUHAN YME\n" +
            "gamitechgamejam\n" +
            "Kawan-kawan yang turut memberi saran & masukan\n\n\n" +
            "Terima kasih sudah bermain!";

        float t;

        void Start()
        {
#if UNITY_EDITOR
            if (uiFont == null)
                uiFont = UnityEditor.AssetDatabase.LoadAssetAtPath<Font>("Assets/art/ui/font/Early GameBoy.ttf");
#endif
        }

        void ExitToMenu()
        {
            if (CutsceneUI.PersistentBgm != null)
            {
                Destroy(CutsceneUI.PersistentBgm);
                CutsceneUI.PersistentBgm = null;
            }
            SceneManager.LoadScene(SceneNames.MainMenu);
        }

        void Update()
        {
            t += Time.deltaTime;
            var kb = Keyboard.current;
            var ms = Mouse.current;
            bool exit = (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) ||
                        (ms != null && ms.leftButton.wasPressedThisFrame);
            if (exit || t > 58f) ExitToMenu();
        }

        void OnGUI()
        {
            Ui.Begin();
            Ui.Fill(new Rect(0, 0, Ui.W, Ui.H), Color.black);
            float cx = Ui.W * 0.5f;
            Ui.Text(new Rect(cx - 520f, Ui.H - t * 55f, 1040f, 3200f), creditsText, 18, TextAnchor.UpperCenter, Color.white, uiFont);
        }
    }
}
