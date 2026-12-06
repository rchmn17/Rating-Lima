using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Rating5.EditorTools
{
    public static class Rating5SceneBuilder
    {
        const string Root = "Assets/_Rating5";

        [MenuItem("Rating5/Build Prototype Scenes")]
        public static void Build()
        {
            Directory.CreateDirectory(Root + "/Scenes");
            Directory.CreateDirectory(Root + "/Data");
            AssetDatabase.Refresh();

            // Data difficulty (tidak menimpa jika sudah ada)
            var settings = new DifficultySettings[3];
            for (int i = 0; i < 3; i++)
            {
                string path = Root + "/Data/Difficulty_" + (Difficulty)i + ".asset";
                var so = AssetDatabase.LoadAssetAtPath<DifficultySettings>(path);
                if (so == null)
                {
                    so = DifficultySettings.CreateDefault((Difficulty)i);
                    AssetDatabase.CreateAsset(so, path);
                }
                settings[i] = so;
            }

            MakeScene(SceneNames.MainMenu, new Color(0.08f, 0.08f, 0.13f), go =>
            {
                var menu = go.AddComponent<MainMenuUI>();
                menu.launchingClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/audio/launching.mp3");
            });
            MakeScene(SceneNames.Cutscene, Color.black, go => go.AddComponent<CutsceneUI>());
            MakeScene(SceneNames.Gameplay, new Color(0.08f, 0.08f, 0.09f), go =>
            {
                var skin = go.AddComponent<Skin>();
                skin.roadTile = FindSlice("Assets/art/map/ground.png", "ground_0");
                skin.streetLamps = LoadSlicesPrefix("Assets/art/map/lamp.png", "lamp_");
                const string veh = "Assets/art/character/vehicle.png";
                skin.player = FindSlice(veh, "main_character");
                skin.playerBuffed = FindSlice(veh, "buffed_mc");
                skin.shield = FindSlice(veh, "shield");
                skin.police = FindSlice(veh, "police");
                skin.ambulance = FindSlice(veh, "ambulance");
                skin.cars = LoadSlicesPrefix(veh, "vehicle_");
                skin.smoke = LoadSlicesPrefix(veh, "smoke");
                skin.nos = LoadSlicesPrefix(veh, "nos");

                const string ui = "Assets/art/ui/ui_gameplay_update.png";
                skin.boostPad = FindSlice(ui, "ui_boost");
                skin.ambulanceBubble = FindSlice(ui, "ui_ambulance");
                skin.rageItem = FindSlice(ui, "ui_rage");
                skin.uiPhone = FindSlice(ui, "ui_phone");
                skin.uiBarTemplate = FindSlice(ui, "ui_phone_template");
                skin.uiPhoneBarFill = FindSlice(ui, "ui_phone_bar");
                skin.uiPhoneLocation = FindSlice(ui, "ui_phone_location");
                skin.uiPhoneOjol = FindSlice(ui, "ui_phone_ojol");
                skin.uiRageTemplate = FindSlice(ui, "ui_rage_template");
                skin.uiRageBar = FindSlice(ui, "ui_rage_bar");
                skin.uiSpace = FindSlice(ui, "ui_rage_space");

                const string bm = "Assets/art/ui/ui_toleran_bumil.png";
                skin.uiBumilTemplate = FindSlice(bm, "ui_bumil_template");
                skin.uiBumilFill = FindSlice(bm, "ui_bumil_bar_fill");
                skin.uiBumilNone = FindSlice(bm, "ui_bumil_bar_none");

                const string tl = "Assets/art/ui/traffic_light.png";
                skin.uiTrafficFrame = FindSlice(tl, "traffic_light_0");
                skin.uiTrafficGreen = FindSlice(tl, "traffic_light_1");
                skin.uiTrafficYellow = FindSlice(tl, "traffic_light_2");
                skin.uiTrafficRed = FindSlice(tl, "traffic_light_3");
                skin.uiFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/art/ui/font/Early GameBoy.ttf");

                const string ch = "Assets/art/ui/chat.png";
                skin.chatHit = LoadSlicesPrefix(ch, "chat_");
                skin.chatNgantuk = FindSlice(ch, "ngantuk");
                skin.intersectionMap = FindSlice("Assets/art/map/map_traffic light.png", "map_traffic light_0");
                skin.trafficLightOverlay = FindSlice("Assets/art/map/traffic_light.png", "traffic_light_0");
                var gc = go.AddComponent<GameplayController>();
                gc.skin = skin;
                gc.settings = settings;
                gc.bgmGameplay = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/audio/bgm_gameplay.mp3");
                gc.ambientMotor = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/audio/ambient_motor.mp3");
                gc.looseClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/audio/loose.wav");
                gc.victoryClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/audio/victory.mp3");
                gc.ambulanceClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/audio/ambulance.mp3");
                gc.boostClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/audio/boost.wav");
                gc.crashClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/audio/nabrak.mp3");
                gc.policeClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/audio/police.wav");
                gc.contractionClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/audio/kontraksi.wav");
                gc.hornClips = new[]
                {
                    AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/audio/klakson1.mp3"),
                    AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/audio/klakson2.mp3"),
                    AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/audio/klakson3.mp3"),
                };
            });
            MakeScene(SceneNames.Credits, Color.black, go => go.AddComponent<CreditsUI>());

            string[] names = { SceneNames.MainMenu, SceneNames.Cutscene, SceneNames.Gameplay, SceneNames.Credits };
            var list = new EditorBuildSettingsScene[names.Length];
            for (int i = 0; i < names.Length; i++)
                list[i] = new EditorBuildSettingsScene(Root + "/Scenes/" + names[i] + ".unity", true);
            EditorBuildSettings.scenes = list;

            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(Root + "/Scenes/" + SceneNames.MainMenu + ".unity");
            Debug.Log("[Rating5] Scene prototype selesai dibuat. Buka MainMenu lalu tekan Play.");
        }

        static void MakeScene(string name, Color bg, System.Action<GameObject> setup)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = bg;
            camGo.transform.position = new Vector3(0, 0, -10);
            camGo.AddComponent<AudioListener>();

            var go = new GameObject(name == SceneNames.Gameplay ? "GameplayController" : name + "Controller");
            setup(go);

            EditorSceneManager.SaveScene(scene, Root + "/Scenes/" + name + ".unity");
        }

        static Sprite FindSlice(string path, string sliceName)
        {
            var all = AssetDatabase.LoadAllAssetsAtPath(path);
            for (int i = 0; i < all.Length; i++)
                if (all[i] is Sprite s && s.name == sliceName) return s;
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static Sprite[] LoadSlicesPrefix(string path, string prefix)
        {
            var all = AssetDatabase.LoadAllAssetsAtPath(path);
            var list = new List<Sprite>();
            for (int i = 0; i < all.Length; i++)
                if (all[i] is Sprite s && s.name.StartsWith(prefix)) list.Add(s);
            list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return list.ToArray();
        }
    }
}
