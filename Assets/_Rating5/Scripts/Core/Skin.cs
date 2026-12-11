using UnityEngine;

namespace Rating5
{
    /// <summary>
    /// Taruh sprite buatan Anda di sini (di scene Gameplay, objek "GameplayController").
    /// Kosong = pakai kotak placeholder.
    /// </summary>
    public class Skin : MonoBehaviour
    {
        [Header("Latar (opsional: tile jalan yang di-loop, ukuran dipaksa 8 x 12 unit)")]
        public Sprite roadTile;
        public Sprite sidewalk;
        public Sprite[] streetLamps;

        [Header("Event lampu merah & finish")]
        public Sprite intersectionMap;      // peta perempatan (198x162), menggantikan 1 tile ground
        public Sprite trafficLightOverlay;  // overlay tiang lampu (slice 32x57 pada kanvas 198x162)
        public Sprite endMap;               // peta rumah sakit / akhir (198x162)

        [Header("Objek")]
        public Sprite player;
        public Sprite playerBuffed;
        public Sprite shield;
        public Sprite police;
        public Sprite ambulance;
        public Sprite[] cars;
        public Sprite[] motorcycles;
        public Sprite[] smoke;
        public Sprite[] nos;
        public Sprite boostPad;
        public Sprite ambulanceBubble;
        public Sprite rageItem;
        public Sprite crossCar;
        public Sprite stopLine;
        public Sprite trafficLamp;

        [Header("UI Gameplay")]
        public Sprite uiPhone;
        public Sprite uiBarTemplate;
        public Sprite uiPhoneBarFill;
        public Sprite uiPhoneLocation;
        public Sprite uiPhoneOjol;
        public Sprite uiRageTemplate;
        public Sprite uiRageBar;
        public Sprite uiSpace;
        public Sprite uiBumilTemplate;
        public Sprite uiBumilFill;
        public Sprite uiBumilNone;
        public Sprite uiTrafficFrame;
        public Sprite uiTrafficGreen;
        public Sprite uiTrafficYellow;
        public Sprite uiTrafficRed;
        public Font uiFont;
        public Sprite uiWindow;
        public Sprite uiButton;
        public Sprite uiBar;
        public Sprite uiWheel;
        public Sprite[] chatHit;
        public Sprite chatNgantuk;
    }
}

