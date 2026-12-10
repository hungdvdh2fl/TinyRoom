using System.Collections.Generic;
using System.IO;
using System.Linq;
using TinyRoom.Core;
using TinyRoom.Data;
using TinyRoom.Gameplay;
using TinyRoom.Gameplay.Room;
using TinyRoom.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace TinyRoom.Editor
{
    public static class GameplaySceneBuilder
    {
        private const string Root = "Assets/_Project/";
        private const string RefGameRoot = Root + "RefGame/";
        private const string RipRoot = RefGameRoot + "RefRip/";
        private const string AudioFolder = RefGameRoot + "Audio/";
        private const string UiSpriteFolder = RefGameRoot + "Ref/UI";
        private const string ItemSpriteFolder = RefGameRoot + "Ref/Items";
        private const string BackgroundFolder = RefGameRoot + "Ref/Backgrounds";
        private const string LibraryPath = Root + "ScriptableObjects/RoomArtLibrary.asset";
        private const string ItemPrefabPath = Root + "Prefabs/RoomItem.prefab";
        private const string FlightPrefabPath = Root + "Prefabs/ItemFlight.prefab";
        private const string OutlineMaterialPath = Root + "Art/Shaders/ItemOutline.mat";
        private const string ScenePath = Root + "Scenes/Gameplay.unity";
        private const int DialogSortingOrder = 1000;

        private static Dictionary<string, Sprite> _uiSprites;

        [MenuItem("TinyRoom/Build Gameplay Scene")]
        public static void Build()
        {
            if (TMP_Settings.instance == null)
            {
                Debug.LogError("[GameplaySceneBuilder] TMP Essential Resources missing. Run Window > TextMeshPro > Import TMP Essential Resources first.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            ReimportRefSprites();
            EnsureFolders();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            _uiSprites = LoadSprites(UiSpriteFolder).ToDictionary(s => s.name, s => s);
            RoomArtLibrary library = EnsureLibrary();
            ClutterItemView itemPrefab = EnsureItemPrefab();
            SpriteRenderer flightPrefab = EnsureFlightPrefab();

            Camera camera = CreateCamera();
            SceneBoard room = CreateRoom(camera, itemPrefab);

            var ui = new GameObject("UI").transform;
            GameObject levelScene = InstantiateUnpacked(RipRoot + "Res/LevelScenePrefab.prefab", null);
            Transform top = levelScene.transform.Find("UI/Top");
            Transform boosterBar = levelScene.transform.Find("UI/BoosterBar");
            top.SetParent(ui, false);
            boosterBar.SetParent(ui, false);
            Object.DestroyImmediate(levelScene);
            DestroyChildren(top, "CoinCount", "RoomHud/EgoBucketView", "RoomHud/EgoBucketPopupView", "RoomHud/PhotoTarget");
            DestroyChildren(boosterBar, "MagicHandArmedText");

            HudView hud = SetupHud(top);
            PowerUpButtonView magnifier = SetupBooster(boosterBar.Find("MagnifierButton"));
            PowerUpButtonView magicWand = SetupBooster(boosterBar.Find("MagicWandButton"));
            PowerUpButtonView magicHand = SetupBooster(boosterBar.Find("MagicHandButton"));
            var barView = boosterBar.gameObject.AddComponent<PowerUpDock>();
            Set(barView, "_camera", camera);
            SetArray(barView, "_buttons", new Object[] { magnifier.transform, magicWand.transform, magicHand.transform });

            StageClearFx roomClear = SetupRoomClear(ui, camera, top, boosterBar);
            TutorialView tutorialView = SetupTutorialView(ui);
            TutorialHandView hintHand = SetupHintHand(ui);
            TrayTooltipView trayTooltipView = SetupTrayTooltip(ui, camera);

            var dialogs = new GameObject("Dialogs").transform;
            DialogView win = SetupWinDialog(InstantiateDialog("LevelWinDialog", dialogs, "Root/Particles", "Root/Reward", "Root/DialogMultiplierTag"));
            DialogView fail = SetupFailDialog(InstantiateDialog("LevelLoseDialog", dialogs, "Root/Panel/Icon/LightRays", "Root/Panel/Icon/InfiniteHeart"));
            DialogView pause = SetupPauseDialog(InstantiateDialog("LevelPauseDialog", dialogs, "Root/ButtonsFrame"));

            var game = new GameObject("Game");
            var flights = new GameObject("Flights").AddComponent<ItemFlights>();
            flights.transform.SetParent(game.transform, false);
            Set(flights, "_flightPrefab", flightPrefab);
            Set(flights, "_trailPrefab", LoadPrefabComponent<ParticleSystem>(Root + "Art/VFX/ItemFlyTrail.prefab"));
            Set(flights, "_enterStarsPrefab", LoadPrefabComponent<ParticleSystem>(RipRoot + "GameObject/ItemFlyEnterStars.prefab"));

            GameObject wandStar = InstantiateUnpacked(RipRoot + "GameObject/MagicWandStar.prefab", game.transform);
            wandStar.SetActive(false);

            AudioService audio = CreateAudio(game.transform);

            var input = game.AddComponent<GameInput>();
            Set(input, "_room", room);
            Set(input, "_camera", camera);

            var collect = game.AddComponent<CollectController>();
            Set(collect, "_room", room);
            Set(collect, "_hud", hud);
            Set(collect, "_flights", flights);
            Set(collect, "_library", library);

            var boosters = game.AddComponent<BoosterController>();
            Set(boosters, "_room", room);
            Set(boosters, "_collect", collect);
            Set(boosters, "_hud", hud);
            Set(boosters, "_magnifierButton", magnifier);
            Set(boosters, "_magicHandButton", magicHand);
            Set(boosters, "_magicWandButton", magicWand);
            Set(boosters, "_wandStar", wandStar.transform);

            var feedbackGo = new GameObject("Feedback");
            feedbackGo.transform.SetParent(game.transform, false);
            var feedback = feedbackGo.AddComponent<FeedbackController>();
            Set(feedback, "_collect", collect);
            Set(feedback, "_camera", camera);
            Set(feedback, "_font", AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RipRoot + "Res/textmaterials/Bango Pro SDF.asset"));
            SetArray(feedback, "_wordMaterials", new Object[]
            {
                LoadTextMaterial("Orange Gradient Outline"), LoadTextMaterial("Gold Gradient Outline"), LoadTextMaterial("Light Blue Outline Bold"),
                LoadTextMaterial("Pink Outline"), LoadTextMaterial("Dark Green Outline 1"), LoadTextMaterial("Purple Outline")
            });
            Set(feedback, "_onFireMaterial", LoadTextMaterial("Orange Gradient Outline"));
            Set(feedback, "_additiveMaterial", AssetDatabase.LoadAssetAtPath<Material>(RipRoot + "Material/ParticlesAdditive.mat"));
            Set(feedback, "_glow", LoadRipSprite("fx_glow_small"));
            Set(feedback, "_star", LoadRipSprite("add_sparkle"));
            Set(feedback, "_confetti", LoadRipSprite("ConfettiParticle"));
            Set(feedback, "_thumbsUp", LoadRipSprite("thumbs_up"));
            Set(feedback, "_clap", LoadRipSprite("clapping_hands"));
            Set(feedback, "_clapLines", LoadRipSprite("clap_lines"));
            Set(feedback, "_rewardHitPrefab", LoadPrefabComponent<ParticleSystem>(RipRoot + "Res/UIHitParticles.prefab"));
            var fbSo = new SerializedObject(feedback);
            SerializedProperty colors = fbSo.FindProperty("_confettiColors");
            Color[] confetti = { new Color(1f, 0.82f, 0.2f), new Color(0.36f, 0.8f, 0.36f), new Color(0.3f, 0.65f, 1f), new Color(1f, 0.45f, 0.6f), new Color(0.7f, 0.5f, 1f), new Color(1f, 0.6f, 0.25f) };
            colors.arraySize = confetti.Length;
            for (int i = 0; i < confetti.Length; i++) colors.GetArrayElementAtIndex(i).colorValue = confetti[i];
            fbSo.ApplyModifiedPropertiesWithoutUndo();

            var tutorial = game.AddComponent<TutorialController>();
            Set(tutorial, "_room", room);
            Set(tutorial, "_collect", collect);
            Set(tutorial, "_input", input);
            Set(tutorial, "_view", tutorialView);
            SetArray(tutorial, "_blockedButtons", new Object[] { magnifier.Button, magicWand.Button, magicHand.Button });

            var hint = game.AddComponent<HintController>();
            Set(hint, "_room", room);
            Set(hint, "_collect", collect);
            Set(hint, "_boosters", boosters);
            Set(hint, "_tutorial", tutorial);
            Set(hint, "_input", input);
            Set(hint, "_hand", hintHand);

            var trayTooltip = game.AddComponent<TrayTooltipController>();
            Set(trayTooltip, "_collect", collect);
            Set(trayTooltip, "_library", library);
            Set(trayTooltip, "_view", trayTooltipView);

            var controller = game.AddComponent<GameController>();
            Set(controller, "_library", library);
            Set(controller, "_room", room);
            Set(controller, "_collect", collect);
            Set(controller, "_boosters", boosters);
            Set(controller, "_input", input);
            Set(controller, "_hud", hud);
            Set(controller, "_boosterBar", barView);
            Set(controller, "_audio", audio);
            Set(controller, "_feedback", feedback);
            Set(controller, "_tutorial", tutorial);
            Set(controller, "_hint", hint);
            Set(controller, "_trayTooltip", trayTooltip);
            Set(controller, "_roomClear", roomClear);
            Set(controller, "_winDialog", win);
            Set(controller, "_failDialog", fail);
            Set(controller, "_pauseDialog", pause);
            SetArray(controller, "_difficultyThemes", SetupDifficultyThemes(top, pause.transform));

            RenameSceneObjects(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuild();
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            AssetDatabase.SaveAssets();
            Debug.Log("[GameplaySceneBuilder] Built " + ScenePath);
        }

        private static readonly (SfxType type, string clip, float volume, float pitchMin, float pitchMax)[] SfxTable =
        {
            (SfxType.BasketAppear, "ObstacleLayeredCarpetAppear1SFX", 1f, 0f, 0f),
            (SfxType.BasketComplete, "RewardClaimSFX", 0.78f, 0f, 0f),
            (SfxType.BasketLeave, "ObstacleShrinkSFX", 0.31f, -0.03f, 0.03f),
            (SfxType.BoosterWandHit, "BoosterWandHitSFX", 1f, 0f, 0f),
            (SfxType.BoosterWandStart, "BoosterWandStartSFX", 1f, 0f, 0f),
            (SfxType.BoosterWandSwoosh, "BoosterWandSwooshSFX", 1f, 0f, 0f),
            (SfxType.ButtonClick, "ButtonClickSFX", 1f, 0f, 0f),
            (SfxType.Deny, "ShooterMisclickSFX", 0.75f, -0.04f, 0.04f),
            (SfxType.ItemLandBasket, "PixelHitSFX", 1f, -0.04f, 0.04f),
            (SfxType.ItemLandTray, "PixelHitSFX", 0.72f, -0.25f, -0.19f),
            (SfxType.ItemTapBasket, "ShooterClickSFX", 1f, 0.06f, 0.16f),
            (SfxType.ItemTapTray, "ShooterClickSFX", 0.86f, -0.06f, 0.04f),
            (SfxType.ItemsFlyOut, "ObstacleCapeRemoveSFX", 0.76f, -0.1f, 0.1f),
            (SfxType.LevelFail, "LevelFailSFX", 0.53f, 0f, 0f),
            (SfxType.LevelLose, "LevelLoseSFX", 1f, 0f, 0f),
            (SfxType.LevelWin, "LevelWinSFX", 0.75f, 0f, 0f),
            (SfxType.TapMiss, "ShooterMisclickSFX", 0.47f, -0.04f, 0.04f),
            (SfxType.TrayWarning, "ShooterMisclickSFX", 0.97f, -0.3f, -0.25f),
            (SfxType.Unlock, "ObstacleKeyUnlockSFX", 1f, 0f, 0f),
            (SfxType.LevelEndWinRewardShimmer, "LevelEndRewardsScreenShimmerSFX", 0.61f, 0f, 0f)
        };

        private static AudioService CreateAudio(Transform parent)
        {
            var go = new GameObject("Audio");
            go.transform.SetParent(parent, false);
            var audio = go.AddComponent<AudioService>();
            var so = new SerializedObject(audio);
            SerializedProperty entries = so.FindProperty("_entries");
            entries.arraySize = SfxTable.Length;
            for (int i = 0; i < SfxTable.Length; i++)
            {
                var row = SfxTable[i];
                SerializedProperty e = entries.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("Type").intValue = (int)row.type;
                SerializedProperty clips = e.FindPropertyRelative("Clips");
                clips.arraySize = 1;
                clips.GetArrayElementAtIndex(0).objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioFolder + row.clip + ".ogg");
                e.FindPropertyRelative("Volume").floatValue = row.volume;
                e.FindPropertyRelative("PitchDeviation").vector2Value = new Vector2(row.pitchMin, row.pitchMax);
            }
            so.FindProperty("_music").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioFolder + "InGameMusic.ogg");
            so.ApplyModifiedPropertiesWithoutUndo();
            return audio;
        }

        private static Material LoadTextMaterial(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Material>(RipRoot + "Res/textmaterials/Bango Pro SDF - " + name + ".mat");
        }

        private static Sprite LoadRipSprite(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(RipRoot + "Sprite/" + name + ".asset");
        }

        private static StageClearFx SetupRoomClear(Transform ui, Camera camera, Transform top, Transform boosterBar)
        {
            GameObject go = InstantiateUnpacked(RipRoot + "Res/RoomClear.prefab", ui);
            if (!go.TryGetComponent(out SortingGroup group))
            {
                group = go.AddComponent<SortingGroup>();
            }
            group.sortingOrder = 900;
            var view = go.AddComponent<StageClearFx>();
            Set(view, "_camera", camera);
            Set(view, "_title", go.transform.Find("Title"));
            foreach (TextMeshPro text in go.transform.Find("Title").GetComponentsInChildren<TextMeshPro>(true))
            {
                text.text = "ALL CLEAR";
            }
            SetArray(view, "_hudTop", new Object[] { top.Find("LevelNumber"), top.Find("PauseButton"), top.Find("RoomHud") });
            SetArray(view, "_hudBottom", new Object[] { boosterBar });
            var so = new SerializedObject(view);
            SerializedProperty emitters = so.FindProperty("_emitters");
            var systems = new[] { go.transform.Find("ScreenFit/Twinkles"), go.transform.Find("ScreenFit/BigGlints") };
            float[] delays = { 0.3f, 0.45f };
            int[] counts = { 130, 16 };
            emitters.arraySize = 2;
            for (int i = 0; i < 2; i++)
            {
                SerializedProperty e = emitters.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("Particles").objectReferenceValue = systems[i] != null ? systems[i].GetComponent<ParticleSystem>() : null;
                e.FindPropertyRelative("StartDelay").floatValue = delays[i];
                e.FindPropertyRelative("Amount").intValue = counts[i];
                e.FindPropertyRelative("UseTint").boolValue = true;
                e.FindPropertyRelative("Tint").colorValue = new Color(1f, 0.85f, 0.42f, 0.7f);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static TutorialHandView SetupHand(Transform hand)
        {
            var view = hand.gameObject.AddComponent<TutorialHandView>();
            Set(view, "_root", hand.Find("Root"));
            Set(view, "_base", hand.Find("Root/Base").GetComponent<SpriteRenderer>());
            Set(view, "_shadow", hand.Find("Root/Shadow").GetComponent<SpriteRenderer>());
            return view;
        }

        private static TutorialView SetupTutorialView(Transform ui)
        {
            GameObject go = InstantiateUnpacked(RipRoot + "Res/LevelTutorialView.prefab", ui);
            go.AddComponent<SortingGroup>().sortingOrder = 550;
            var view = go.AddComponent<TutorialView>();
            Set(view, "_tapHand", SetupHand(go.transform.Find("TapHand")));
            Set(view, "_pinchHandA", SetupHand(go.transform.Find("PinchHandA")));
            Set(view, "_pinchHandB", SetupHand(go.transform.Find("PinchHandB")));
            Transform bubble = go.transform.Find("Bubble");
            Set(view, "_bubble", bubble);
            Set(view, "_bubbleText", bubble.Find("Root/Background/Text").GetComponent<TextMeshPro>());
            Transform ok = bubble.Find("Root/PopUpButtonBig");
            if (ok != null)
            {
                Set(view, "_okButton", AddButton(ok.gameObject, ok.Find("Button")));
            }
            go.SetActive(false);
            return view;
        }

        private static TutorialHandView SetupHintHand(Transform ui)
        {
            GameObject go = InstantiateUnpacked(RipRoot + "Res/TutorialHand.prefab", ui);
            go.name = "HintHand";
            go.AddComponent<SortingGroup>().sortingOrder = 550;
            TutorialHandView view = SetupHand(go.transform);
            go.SetActive(false);
            return view;
        }

        private static readonly Dictionary<string, string> SceneObjectNames = new Dictionary<string, string>
        {
            { "Top", "TopBar" }, { "RoomHud", "OrderPanel" }, { "Baskets", "OrderBoxes" },
            { "Basket0", "OrderBox0" }, { "Basket1", "OrderBox1" }, { "Basket2", "OrderBox2" },
            { "Tray", "HoldBar" }, { "Slot0", "HoldSlot0" }, { "Slot1", "HoldSlot1" }, { "Slot2", "HoldSlot2" }, { "Slot3", "HoldSlot3" },
            { "Slot4", "HoldSlot4" }, { "Slot5", "HoldSlot5" }, { "Slot6", "HoldSlot6" },
            { "BoosterBar", "PowerUpDock" }, { "MagnifierButton", "LensButton" }, { "MagicWandButton", "WandButton" },
            { "MagicHandButton", "GrabButton" }, { "MagicWandStar", "WandStar" },
            { "LevelNumber", "StageLabel" }, { "PauseButton", "MenuButton" }, { "ToastRoot", "NoticeRoot" }, { "CoveredToast", "Notice" },
            { "TimerView", "TimerPanel" }, { "NewTimerSetup", "TimerSetup" }, { "FreezeTimerFrame", "TimerFreezeFrame" },
            { "FreezeTimerBackground", "TimerFreezeBack" }, { "TimerBase", "TimerBack" }, { "TimerBaseLeft", "TimerBackLeft" },
            { "TimerBaseRight", "TimerBackRight" }, { "TimerFill", "TimerBar" }, { "TimerFreezeFill", "TimerFreezeBar" },
            { "TimerInnerFiller", "TimerInner" }, { "MinuteText", "MinutesLabel" }, { "SecondsText", "SecondsLabel" },
            { ":", "Colon" }, { "TextParent", "TextGroup" },
            { "Room", "SceneBoard" }, { "Items", "Pieces" }, { "RoomClear", "StageClearFx" },
            { "LevelWinDialog", "WinPopup" }, { "LevelLoseDialog", "LosePopup" }, { "LevelPauseDialog", "PausePopup" },
            { "LevelTutorialView", "GuidePanel" }, { "LevelWinTitle", "WinTitle" }, { "LevelWinLogo", "WinLogo" },
            { "Logo", "Emblem" }, { "Logo-T", "EmblemLetterA" }, { "Logo-I", "EmblemLetterB" }, { "Logo-D", "EmblemLetterC" },
            { "Logo-Y", "EmblemLetterD" }, { "Logo-Basket", "EmblemBox" }, { "Logo-BasketDropShadow", "EmblemBoxShadow" },
            { "Logo-WordBG", "EmblemWordBack" },
            { "LateRewardSpinner", "RewardSpinner" }, { "AdIcon", "VideoIcon" }, { "AdRoot", "VideoRoot" },
            { "CoinRoot", "CurrencyRoot" }, { "CoinIcon", "CurrencyIcon" }, { "Coin", "Currency" }, { "Price", "Cost" },
            { "FreeBadge", "FreeTag" }, { "DoubleRewardButton", "BonusButton" }, { "DoubleReward", "Bonus" },
            { "ContinueButton", "NextButton" }, { "TryAgainButton", "RetryButton" }, { "QuitButton", "ExitButton" },
            { "PopUpButtonBig", "PopupButtonLarge" }, { "PressDownTransform", "PressPivot" }, { "PointTarget", "PointAnchor" },
            { "Mouth", "Opening" }, { "MouthMask", "OpeningMask" }, { "LidHolder", "CoverHolder" }, { "Lid", "Cover" },
            { "ItemTarget", "DropPoint" }, { "CountBadge", "AmountBadge" }, { "AddBadge", "PlusBadge" }, { "ArmedDisc", "ActiveDisc" },
            { "InputBlocker", "TouchBlocker" }, { "TapHand", "TapPointer" }, { "PinchHandA", "PinchPointerA" },
            { "PinchHandB", "PinchPointerB" }, { "HintHand", "HintPointer" }, { "Blackout", "Dimmer" },
            { "HeaderYellow", "HeaderGold" }, { "GoldenRibbon", "GoldBanner" }, { "Ribbon", "Banner" }, { "GoldTrail", "GoldStreak" },
            { "HitBurst", "ImpactBurst" }, { "BigGlints", "LargeSparkles" }, { "Small Stars", "SmallSparkles" },
            { "StarGlow", "SparkleGlow" }, { "StarGlowThin", "SparkleGlowThin" }, { "Twinkles", "Sparkles" }, { "Spikes", "Rays" },
            { "Explosion", "Burst" }, { "LoseText", "LoseLabel" }, { "LoseImage", "LoseArt" }, { "InfoText", "InfoLabel" },
            { "BaseText", "LabelBase" }, { "BaseText (1)", "LabelBase (1)" }, { "BaseTopLeft", "CapLeft" }, { "BaseTopRight", "CapRight" },
            { "ScreenFit", "ScreenFitter" }
        };

        private static void RenameSceneObjects(Scene scene)
        {
            int renamed = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (SceneObjectNames.TryGetValue(t.name, out string newName))
                    {
                        t.name = newName;
                        renamed++;
                    }
                }
            }
            Debug.Log("[GameplaySceneBuilder] Renamed " + renamed + " scene objects");
        }

        private static TrayTooltipView SetupTrayTooltip(Transform ui, Camera camera)
        {
            GameObject go = InstantiateUnpacked(RipRoot + "GameObject/TooltipView.prefab", ui);
            go.name = "TrayTooltip";
            DestroyChildren(go.transform, "Root/SideArrow", "Root/BottomArrow", "Root/RewardContent");
            Transform body = go.transform.Find("Root");
            Transform arrow = body.Find("TopArrow");
            arrow.gameObject.SetActive(true);
            SpriteRenderer baseLeft = body.Find("BaseLeft").GetComponent<SpriteRenderer>();
            const float frameScale = 0.45f;
            const float frameHeight = 0.7f;
            const float arrowOverlap = 89f / 278f * frameScale;
            foreach (string half in new[] { "BaseLeft", "BaseRight" })
            {
                SpriteRenderer sr = body.Find(half).GetComponent<SpriteRenderer>();
                sr.transform.localScale = new Vector3(frameScale, frameScale, 1f);
                sr.size = new Vector2(sr.size.x, frameHeight / frameScale);
            }
            arrow.localScale = new Vector3(frameScale, frameScale, 1f);
            arrow.localPosition = new Vector3(0f, frameHeight * 0.5f - arrowOverlap, 0f);
            TextMeshPro label = body.Find("Text").GetComponent<TextMeshPro>();
            label.enableAutoSizing = false;
            label.fontSize = 2.2f;
            label.rectTransform.anchoredPosition = new Vector2(0f, 0.01f);
            if (!go.TryGetComponent(out SortingGroup group))
            {
                group = go.AddComponent<SortingGroup>();
                group.sortingLayerID = baseLeft.sortingLayerID;
            }
            group.sortingOrder = 540;
            go.transform.localScale = Vector3.one * 0.6f;
            var view = go.AddComponent<TrayTooltipView>();
            Set(view, "_camera", camera);
            Set(view, "_body", body);
            Set(view, "_baseLeft", baseLeft);
            Set(view, "_baseRight", body.Find("BaseRight").GetComponent<SpriteRenderer>());
            Set(view, "_arrow", arrow.GetComponent<SpriteRenderer>());
            Set(view, "_text", body.Find("Text").GetComponent<TextMeshPro>());
            go.SetActive(false);
            return view;
        }

        private static GameObject InstantiateUnpacked(string path, Transform parent)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                Debug.LogError("[GameplaySceneBuilder] Missing prefab " + path);
                return new GameObject("Missing " + Path.GetFileNameWithoutExtension(path));
            }
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            if (parent != null)
            {
                instance.transform.SetParent(parent, false);
            }
            return instance;
        }

        private static Transform InstantiateDialog(string name, Transform parent, params string[] remove)
        {
            GameObject dialog = InstantiateUnpacked(RipRoot + "GameObject/" + name + ".prefab", parent);
            DestroyChildren(dialog.transform, remove);
            return dialog.transform;
        }

        private static void DestroyChildren(Transform root, params string[] paths)
        {
            foreach (string path in paths)
            {
                Transform child = root.Find(path);
                if (child != null)
                {
                    Object.DestroyImmediate(child.gameObject);
                }
            }
        }

        private static T LoadPrefabComponent<T>(string path) where T : Component
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                Debug.LogError("[GameplaySceneBuilder] Missing prefab " + path);
                return null;
            }
            return prefab.GetComponent<T>();
        }

        private static void ReimportRefSprites()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { RefGameRoot + "Ref" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer != null && importer.textureType != TextureImporterType.Sprite)
                {
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                }
            }
        }

        private static void EnsureFolders()
        {
            foreach (string folder in new[] { "Prefabs", "Scenes", "ScriptableObjects" })
            {
                if (!AssetDatabase.IsValidFolder(Root + folder))
                {
                    AssetDatabase.CreateFolder(Root.TrimEnd('/'), folder);
                }
            }
        }

        private static List<Sprite> LoadSprites(string folder)
        {
            var result = new List<Sprite>();
            foreach (string guid in AssetDatabase.FindAssets("t:Sprite", new[] { folder }))
            {
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guid));
                if (sprite != null)
                {
                    result.Add(sprite);
                }
            }
            return result;
        }

        private static Sprite GetSprite(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return null;
            }
            if (_uiSprites.TryGetValue(name, out Sprite sprite))
            {
                return sprite;
            }
            Debug.LogWarning("[GameplaySceneBuilder] Missing UI sprite " + name);
            return null;
        }

        private static RoomArtLibrary EnsureLibrary()
        {
            var library = AssetDatabase.LoadAssetAtPath<RoomArtLibrary>(LibraryPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<RoomArtLibrary>();
                AssetDatabase.CreateAsset(library, LibraryPath);
            }
            var so = new SerializedObject(library);
            SetArray(so.FindProperty("_items"), LoadSprites(ItemSpriteFolder).OrderBy(s => s.name).ToArray());
            SetArray(so.FindProperty("_backgrounds"), LoadSprites(BackgroundFolder).OrderBy(s => s.name).ToArray());
            so.FindProperty("_shapes").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "Data/item_shapes.json");
            so.FindProperty("_names").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "Data/item_names.json");
            SetArray(so.FindProperty("_levels"), LoadLevels());
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(library);
            return library;
        }

        private static Object[] LoadLevels()
        {
            var levels = new List<(int number, TextAsset asset)>();
            foreach (string guid in AssetDatabase.FindAssets("t:TextAsset", new[] { Root + "Data/Levels" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string name = Path.GetFileNameWithoutExtension(path);
                if (name.StartsWith("level_") && int.TryParse(name.Substring(6), out int number))
                {
                    levels.Add((number, AssetDatabase.LoadAssetAtPath<TextAsset>(path)));
                }
            }
            return levels.OrderBy(l => l.number).Select(l => (Object)l.asset).ToArray();
        }

        private static ClutterItemView EnsureItemPrefab()
        {
            var go = new GameObject("RoomItem");
            var sr = go.AddComponent<SpriteRenderer>();
            var view = go.AddComponent<ClutterItemView>();
            Set(view, "_renderer", sr);
            Set(view, "_outlineMaterial", EnsureOutlineMaterial());
            PrefabUtility.SaveAsPrefabAsset(go, ItemPrefabPath);
            Object.DestroyImmediate(go);
            return AssetDatabase.LoadAssetAtPath<GameObject>(ItemPrefabPath).GetComponent<ClutterItemView>();
        }

        private static Material EnsureOutlineMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(OutlineMaterialPath);
            if (material != null)
            {
                return material;
            }
            Shader shader = Shader.Find("TinyRoom/ItemOutline");
            if (shader == null)
            {
                Debug.LogError("[GameplaySceneBuilder] Missing shader TinyRoom/ItemOutline");
                return null;
            }
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, OutlineMaterialPath);
            return material;
        }

        private static SpriteRenderer EnsureFlightPrefab()
        {
            var go = new GameObject("ItemFlight");
            go.AddComponent<SpriteRenderer>().sortingOrder = 150;
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, FlightPrefabPath);
            Object.DestroyImmediate(go);
            return prefab.GetComponent<SpriteRenderer>();
        }

        private static Camera CreateCamera()
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            go.transform.position = new Vector3(0f, 0f, -10f);
            var camera = go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.93f, 0.89f, 0.82f, 1f);
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 50f;
            return camera;
        }

        private static SceneBoard CreateRoom(Camera camera, ClutterItemView itemPrefab)
        {
            var roomGo = new GameObject("Room");
            var content = new GameObject("Content").transform;
            content.SetParent(roomGo.transform, false);
            var group = content.gameObject.AddComponent<SortingGroup>();
            group.sortingOrder = -100;

            var bgGo = new GameObject("Background");
            bgGo.transform.SetParent(content, false);
            var bg = bgGo.AddComponent<SpriteRenderer>();
            bg.sortingOrder = -10;

            var items = new GameObject("Items").transform;
            items.SetParent(content, false);

            var room = roomGo.AddComponent<SceneBoard>();
            Set(room, "_camera", camera);
            Set(room, "_content", content);
            Set(room, "_background", bg);
            Set(room, "_itemParent", items);
            Set(room, "_itemPrefab", itemPrefab);
            return room;
        }

        private static HudView SetupHud(Transform top)
        {
            top.Find("TimerView").gameObject.SetActive(false);

            Transform pauseButton = top.Find("PauseButton");
            pauseButton.gameObject.SetActive(true);
            SpriteButton pause = AddButton(pauseButton.gameObject, pauseButton.Find("Root"));

            Transform roomHud = top.Find("RoomHud");
            Transform toastRoot = roomHud.Find("ToastRoot");
            GameObject toast = InstantiateUnpacked(RipRoot + "GameObject/CoveredToast.prefab", toastRoot);
            toast.transform.localPosition = Vector3.zero;
            SpriteRenderer toastBg = toast.transform.Find("Background").GetComponent<SpriteRenderer>();
            TextMeshPro toastText = toast.transform.Find("Text").GetComponent<TextMeshPro>();

            var baskets = new OrderBoxView[3];
            for (int i = 0; i < baskets.Length; i++)
            {
                baskets[i] = SetupBasket(roomHud.Find("Baskets/Basket" + i));
            }
            var slots = new HoldSlotView[7];
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i] = SetupSlot(roomHud.Find("Tray/Slot" + i));
            }

            var hud = top.gameObject.AddComponent<HudView>();
            Set(hud, "_levelText", top.Find("LevelNumber/Root/Text").GetComponent<TextMeshPro>());
            Set(hud, "_pauseButton", pause);
            Set(hud, "_toastRoot", toastRoot);
            Set(hud, "_toastBackground", toastBg);
            Set(hud, "_toastText", toastText);
            Set(hud, "_toastIcon", toast.transform.Find("Icon").gameObject);
            Set(hud, "_correctSprite", AssetDatabase.LoadAssetAtPath<Sprite>(RipRoot + "Sprite/CheckmarkIconGreenBig.asset"));
            SetArray(hud, "_baskets", baskets);
            SetArray(hud, "_slots", slots);
            return hud;
        }

        private static OrderBoxView SetupBasket(Transform basket)
        {
            Transform root = basket.Find("Root");
            root.gameObject.SetActive(true);
            root.Find("Info/FillButton").gameObject.SetActive(false);
            Transform locked = basket.Find("Locked");
            Transform adRoot = locked.Find("Button/Root/AdRoot");
            adRoot.Find("AdIcon").gameObject.SetActive(false);
            TextMeshPro unlockText = adRoot.Find("Text").GetComponent<TextMeshPro>();
            unlockText.rectTransform.anchoredPosition = new Vector2(0f, unlockText.rectTransform.anchoredPosition.y);
            SpriteButton unlock = AddButton(locked.gameObject, locked.Find("Button"));

            var view = basket.gameObject.AddComponent<OrderBoxView>();
            Set(view, "_root", root.gameObject);
            Set(view, "_itemTarget", root.Find("ItemTarget"));
            Set(view, "_nameText", root.Find("Info/Name").GetComponent<TextMeshPro>());
            Set(view, "_countText", root.Find("Info/Count/Text").GetComponent<TextMeshPro>());
            Set(view, "_lid", root.Find("LidHolder/Lid").gameObject);
            Set(view, "_lidHolder", root.Find("LidHolder"));
            Set(view, "_lockedRoot", locked.gameObject);
            Set(view, "_unlockButton", unlock);
            Set(view, "_unlockText", unlockText);
            Set(view, "_mouth", root.Find("Mouth"));
            Set(view, "_stampSprite", AssetDatabase.LoadAssetAtPath<Sprite>(RipRoot + "Sprite/CheckmarkIconGreenBig.asset"));
            Set(view, "_twinkleSprite", AssetDatabase.LoadAssetAtPath<Sprite>(RipRoot + "Sprite/add_sparkle.asset"));
            Set(view, "_additiveMaterial", AssetDatabase.LoadAssetAtPath<Material>(RipRoot + "Material/ParticlesAdditive.mat"));
            Set(view, "_burstPrefab", LoadPrefabComponent<ParticleSystem>(RipRoot + "GameObject/BasketCompleteBurst.prefab"));
            Set(view, "_rewardHitPrefab", LoadPrefabComponent<ParticleSystem>(RipRoot + "Res/UIHitParticles.prefab"));
            return view;
        }

        private static HoldSlotView SetupSlot(Transform slot)
        {
            Transform root = slot.Find("Root");
            Transform locked = slot.Find("Locked");
            Transform lockedButton = locked.Find("Root/Button");
            Transform coinRoot = lockedButton.Find("CoinRoot");
            if (coinRoot != null)
            {
                coinRoot.gameObject.SetActive(false);
            }
            var plusGo = new GameObject("Plus");
            plusGo.transform.SetParent(lockedButton, false);
            var plus = plusGo.AddComponent<SpriteRenderer>();
            plus.sprite = GetSprite("PlusIcon");
            plus.sortingOrder = 23;
            if (plus.sprite != null)
            {
                float s = 0.14f / Mathf.Max(plus.sprite.bounds.size.x, plus.sprite.bounds.size.y);
                plusGo.transform.localScale = new Vector3(s, s, 1f);
            }
            SpriteButton unlock = AddButton(locked.gameObject, locked);

            var view = slot.gameObject.AddComponent<HoldSlotView>();
            Set(view, "_root", root.gameObject);
            Set(view, "_icon", root.Find("Icon").GetComponent<SpriteRenderer>());
            SetArray(view, "_backgrounds", root.Find("Background").GetComponentsInChildren<SpriteRenderer>(true));
            Set(view, "_iconMaxSize", 0.23728834f);
            Set(view, "_lockedRoot", locked.gameObject);
            Set(view, "_unlockButton", unlock);
            return view;
        }

        private static PowerUpButtonView SetupBooster(Transform button)
        {
            Transform slide = button.Find("Slide");
            SpriteButton spriteButton = AddButton(button.gameObject, slide);
            var view = button.gameObject.AddComponent<PowerUpButtonView>();
            Set(view, "_button", spriteButton);
            Set(view, "_countBadge", slide.Find("Badge/CountBadge").gameObject);
            Set(view, "_countText", slide.Find("Badge/CountBadge/Text").GetComponent<TextMeshPro>());
            Set(view, "_addBadge", slide.Find("Badge/AddBadge").gameObject);
            Set(view, "_armedGlow", slide.Find("Body/Glow").gameObject);
            Set(view, "_disc", slide.Find("Body/Disc").gameObject);
            Set(view, "_armedDisc", slide.Find("Body/ArmedDisc").gameObject);
            Set(view, "_icon", slide.Find("Body/Icon"));
            return view;
        }

        private static DialogView SetupWinDialog(Transform dialog)
        {
            PrepareDialogRoot(dialog);
            Transform root = dialog.Find("Root");
            root.Find("DoubleReward").gameObject.SetActive(false);
            Transform single = root.Find("Single");
            single.gameObject.SetActive(true);
            Transform button = single.Find("ContinueButton");
            var view = dialog.gameObject.AddComponent<DialogView>();
            Set(view, "_blackout", dialog.Find("Blackout").GetComponent<SpriteRenderer>());
            Set(view, "_root", root);
            Set(view, "_titleText", root.Find("LevelWinTitle/Main").GetComponent<TextMeshPro>());
            Set(view, "_primaryButton", AddButton(button.gameObject, button.Find("Button")));
            Set(view, "_primaryText", FindText(button, "BaseText"));
            return view;
        }

        private static DialogView SetupFailDialog(Transform dialog)
        {
            PrepareDialogRoot(dialog);
            Transform root = dialog.Find("Root");
            Transform button = root.Find("TryAgainButton");
            EnsureCollider(button.gameObject, new Vector3(2.4f, 1.1f, 0.1f));
            Transform close = root.Find("CloseButton");
            EnsureCollider(close.gameObject, new Vector3(0.6f, 0.6f, 0.1f));
            var view = dialog.gameObject.AddComponent<DialogView>();
            Set(view, "_blackout", dialog.Find("Blackout").GetComponent<SpriteRenderer>());
            Set(view, "_root", root);
            Set(view, "_titleText", root.Find("LoseText").GetComponent<TextMeshPro>());
            Set(view, "_infoText", root.Find("Panel/InfoText/Main").GetComponent<TextMeshPro>());
            Set(view, "_primaryButton", AddButton(button.gameObject, button.Find("Button")));
            Set(view, "_primaryText", FindText(button, "BaseText"));
            Set(view, "_closeButton", AddButton(close.gameObject, close.Find("Button")));
            return view;
        }

        private static DialogView SetupPauseDialog(Transform dialog)
        {
            PrepareDialogRoot(dialog);
            Transform root = dialog.Find("Root");
            Transform primary = root.Find("ContinueButton");
            Transform secondary = root.Find("QuitButton");
            Transform close = root.Find("CloseButton");
            var view = dialog.gameObject.AddComponent<DialogView>();
            Set(view, "_blackout", dialog.Find("Blackout").GetComponent<SpriteRenderer>());
            Set(view, "_root", root);
            Set(view, "_titleText", root.Find("Ribbon/Text").GetComponent<TextMeshPro>());
            Set(view, "_primaryButton", AddButton(primary.gameObject, primary.Find("Button")));
            Set(view, "_primaryText", FindText(primary, "BaseText"));
            Set(view, "_secondaryButton", AddButton(secondary.gameObject, secondary.Find("Button")));
            Set(view, "_secondaryText", FindText(secondary, "BaseText"));
            Set(view, "_closeButton", AddButton(close.gameObject, close.Find("Button")));
            return view;
        }

        private static Object[] SetupDifficultyThemes(Transform top, Transform pauseDialog)
        {
            Transform levelBase = top.Find("PauseButton/Background");
            Transform root = pauseDialog.Find("Root");
            return new Object[]
            {
                AddTheme(levelBase, new[] { levelBase.Find("Left"), levelBase.Find("Right") },
                    "LevelNumberBaseDefault", "LevelNumberBasePurple", "LevelNumberBaseRed"),
                AddTheme(root, new[] { root.Find("BaseLeft"), root.Find("BaseRight") },
                    "PopUpBackground", "PopUpBackgroundPurple", "PopUpBackgroundPurple"),
                AddRibbonTheme(root.Find("Ribbon"))
            };
        }

        private static DifficultyThemeView AddTheme(Transform host, Transform[] targets, params string[] sprites)
        {
            var theme = host.gameObject.AddComponent<DifficultyThemeView>();
            SetArray(theme, "_renderers", targets.Select(t => (Object)t.GetComponent<SpriteRenderer>()).ToArray());
            SetArray(theme, "_sprites", sprites.Select(s => (Object)LoadRipSprite(s)).ToArray());
            return theme;
        }

        private static DifficultyThemeView AddRibbonTheme(Transform ribbon)
        {
            DifficultyThemeView theme = AddTheme(ribbon, new[] { ribbon.Find("BaseLeft"), ribbon.Find("BaseRight") },
                "PopUpHeader", "PopupHeaderSuperHardLevel", "PopupHeaderSuperHardLevel");
            SetArray(theme, "_texts", new Object[] { ribbon.Find("Text").GetComponent<TextMeshPro>() });
            SetArray(theme, "_fontMaterials", new Object[] { LoadTextMaterial("Pop Up Base"), LoadTextMaterial("Pop Up Hard"), LoadTextMaterial("Pop Up Hard") });
            return theme;
        }

        private static void PrepareDialogRoot(Transform dialog)
        {
            if (!dialog.TryGetComponent(out SortingGroup group))
            {
                group = dialog.gameObject.AddComponent<SortingGroup>();
            }
            group.sortingOrder = DialogSortingOrder;
            Transform blackout = dialog.Find("Blackout");
            blackout.localScale = new Vector3(20f, 20f, 1f);
            var sr = blackout.GetComponent<SpriteRenderer>();
            Color c = sr.color;
            sr.color = new Color(0f, 0f, 0f, c.a > 0.01f ? c.a : 0.86f);
            EnsureCollider(blackout.gameObject, Vector3.one);
            dialog.gameObject.SetActive(false);
        }

        private static TextMeshPro FindText(Transform root, string name)
        {
            foreach (TextMeshPro text in root.GetComponentsInChildren<TextMeshPro>(true))
            {
                if (text.name == name)
                {
                    return text;
                }
            }
            return null;
        }

        private static void EnsureCollider(GameObject go, Vector3 size)
        {
            if (!go.TryGetComponent(out BoxCollider box))
            {
                box = go.AddComponent<BoxCollider>();
                box.size = size;
            }
        }

        private static SpriteButton AddButton(GameObject go, Transform pressTarget)
        {
            EnsureCollider(go, new Vector3(0.5f, 0.5f, 0.1f));
            var button = go.AddComponent<SpriteButton>();
            Set(button, "_pressTarget", pressTarget != null ? pressTarget : go.transform);
            return button;
        }

        private static void AddSceneToBuild()
        {
            List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            SerializedProperty property = so.FindProperty(field);
            if (property == null)
            {
                Debug.LogError($"[GameplaySceneBuilder] Field {field} not found on {target.GetType().Name}");
                return;
            }
            property.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Set(Object target, string field, float value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArray(Object target, string field, Object[] values)
        {
            var so = new SerializedObject(target);
            SetArray(so.FindProperty(field), values);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArray(SerializedProperty property, Object[] values)
        {
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }

    }
}
