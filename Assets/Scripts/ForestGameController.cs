using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ForestGuardians
{
public sealed partial class ForestGameController : MonoBehaviour
    {
        private const float DesignWidth = 1280f;
        private const float DesignHeight = 720f;
        private const int Rows = 5;
        private const int Columns = 10;

        private readonly List<GuardianUnit> guardians = new();
        private readonly List<EnemyUnit> enemies = new();
        private readonly List<ProjectileUnit> projectiles = new();
        private readonly List<EnergyOrb> energyOrbs = new();
        private readonly List<SpawnOrder> spawnOrders = new();
        private readonly List<ImpactEffect> impactEffects = new();
        private readonly GuardianUnit[,] grid = new GuardianUnit[Rows, Columns];

        private readonly Rect[,] tileRects = new Rect[Rows, Columns];
        private readonly Rect[] cardRects = new Rect[6];
        private readonly GuardianType[] cardTypes = { GuardianType.EnergyFlower, GuardianType.PoisonMushroom, GuardianType.WindOwl, GuardianType.SoulStone, GuardianType.Vine, GuardianType.ThunderFlower };
        private readonly string[] guardianNames = { "Hoa Năng Lượng", "Nấm Độc", "Cú Gió", "Đá Linh Hồn", "Dây Leo", "Hoa Sấm Sét" };
        private readonly int[] guardianCosts = { 50, 75, 100, 25, 90, 125 };
        private readonly string[] levelNames = { "BÌA RỪNG", "ĐẦM LẦY SƯƠNG MÙ", "HANG ĐÁ LINH HỒN", "RỪNG CỔ THỤ", "TRÁI TIM KHU RỪNG" };
        private readonly string[] levelDescriptions =
        {
            "Làm quen với đội hình cơ bản. Robot xuất hiện chậm, ít và dễ bị tiêu diệt.",
            "Cú Gió gia nhập đội hình. Robot Khiên bắt đầu xuất hiện ở các đợt sau.",
            "Đá Linh Hồn mở khóa phòng thủ. Drone và Robot Laser gây sức ép từ tuyến sau.",
            "Dây Leo giúp khống chế đội robot tấn công đồng thời trên nhiều hàng.",
            "Bảo vệ Trái Tim Khu Rừng trước toàn bộ robot và Boss Máy Khoan."
        };
        private readonly string[] levelDifficulty = { "Dễ", "Trung bình", "Khó", "Rất khó", "Thử thách cuối" };
        private readonly string[] levelEnemyText =
        {
            "Khai Thác, Cưa Máy",
            "Khai Thác, Cưa Máy, Khiên",
            "Khai Thác, Khiên, Drone, Laser",
            "Cưa Máy, Khiên, Drone, Laser",
            "Toàn bộ robot + Boss Máy Khoan"
        };

        private Texture2D background;
        private readonly Texture2D[] levelBackgrounds = new Texture2D[5];
        private Texture2D menuBackground;
        private Texture2D chapterMap;
        private Texture2D exactMainMenu;
        private Texture2D exactLoading;
        private Texture2D exactLevelSelect;
        private Texture2D pausePanel;
        private Texture2D dialogPanel;
        private Texture2D woodButtonTexture;
        private Texture2D speedButtonTexture;
        private Texture2D settingsPanel;
        private Texture2D titleScreen;
        private Texture2D spiritTree;
        private Texture2D windOwlDown;
        private Texture2D vineTexture;
        private Texture2D chainsawWalkSheet;
        private Texture2D guardianAtlas;
        private Texture2D enemyAtlas;
        private readonly Dictionary<GuardianType, Texture2D> guardianTextures = new();
        private readonly Dictionary<EnemyType, Texture2D> enemyTextures = new();
        private Texture2D whiteTexture;
        private Texture2D radialGlowTexture;
        private Texture2D musicIcon;
        private Texture2D soundIcon;
        private Texture2D redSlashTexture;
        private Font titleFont;
        private Font uiBoldFont;
        private Font bodyFont;
        private GUIStyle titleStyle;
        private GUIStyle hudStyle;
        private GUIStyle smallStyle;
        private GUIStyle tinyStyle;
        private GUIStyle tinyCenterStyle;
        private GUIStyle centerStyle;
        private GUIStyle buttonStyle;
        private GUIStyle overlayTitleStyle;
        private GUIStyle levelTitleStyle;
        private GUIStyle menuBodyStyle;
        private GUIStyle logoStyle;
        private GUIStyle logoShadowStyle;
        private GUIStyle loadingTitleStyle;
        private GUIStyle mapTitleStyle;
        private GUIStyle mapBodyStyle;
        private GUIStyle mapMetaStyle;
        private GUIStyle rewardNameStyle;
        private GUIStyle modalTitleStyle;
        private GUIStyle modalButtonStyle;
        private GUIStyle parchmentBodyStyle;
        private GUIStyle parchmentTitleStyle;

        private AudioSource musicSource;
        private AudioSource sfxSource;
        private readonly Dictionary<string, AudioClip> sfxClips = new();
        private bool musicEnabled = true;
        private bool sfxEnabled = true;
        private float sfxGate;
        private MatchState settingsReturnState = MatchState.MainMenu;
        private GuardianType rewardGuardian;
        private string rewardTitle;
private int guardianScrollIndex;
        private float guardianScroll;
        private bool draggingTray;
        private bool trayDragged;
        private Vector2 trayPress;

        private MatchState state = MatchState.MainMenu;
        private GuardianType selectedGuardian = GuardianType.EnergyFlower;
        private int energy = 100;
        private int treeLives = 5;
        private int currentLevel = 1;
        private int wave;
        private float waveTime;
        private float nextWaveTimer;
        private float gameSpeed = 1f;
        private float messageTimer;
        private string message = "Chọn một Vệ Binh rồi đặt lên thảm đá";
        private float treeHitFlash;
        private float hudEnergyPulse;
        private readonly List<LaserBeam> laserBeams = new();
        private float loadingTime;
        private int pendingLevel;
        private int selectedMapLevel = 1;
        private static readonly Rect LaserSpriteUv = new(.455f, .61f, .145f, .39f);
        private System.Random random;

        private readonly Rect boardRect = new(276, 180, 865, 495);
        private readonly Rect treeRect = new(-175, 92, 390, 500);

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            QualitySettings.antiAliasing = 4;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            random = new System.Random(2026);
            LoadCampaignProgress();
            musicEnabled = PlayerPrefs.GetInt("MusicEnabledV3", 1) == 1;
            sfxEnabled = PlayerPrefs.GetInt("SfxEnabledV3", 1) == 1;
            LoadArt();
            SetupAudio();
            StartCoroutine(StartAudioWhenReady());
            BuildLayout();
            string[] arguments = Environment.GetCommandLineArgs();
            previewMode = Array.Exists(arguments, argument => argument.StartsWith("-capture"));
            bool captureProgress = Array.Exists(arguments, argument => argument == "-captureProgressQA");
            bool captureAnimation = Array.Exists(arguments, argument => argument == "-captureAnimation");
            bool captureLaser = Array.Exists(arguments, argument => argument == "-captureLaserQA");
            bool capturePlacement = Array.Exists(arguments, argument => argument == "-capturePlacementQA");
            if (captureLaser || captureAnimation)
                StartLevel(3);
            else if (Array.Exists(arguments, argument => argument == "-captureLoading"))
                BeginLoading(2);
            else if (Array.Exists(arguments, argument => argument == "-captureLevelSelect"))
                state = MatchState.LevelSelect;
            else if (Array.Exists(arguments, argument => argument == "-captureSettings"))
                OpenSettings(MatchState.MainMenu);
            else if (Array.Exists(arguments, argument => argument == "-capturePause"))
            {
                StartLevel(1);
                state = MatchState.Paused;
            }
            else if (Array.Exists(arguments, argument => argument == "-captureGameplayScroll"))
            {
                StartLevel(5);
                guardianScrollIndex = 2;
            }
            else if (Array.Exists(arguments, argument => argument == "-captureLevel2"))
                StartLevel(2);
            else if (Array.Exists(arguments, argument => argument == "-captureLevel4"))
                StartLevel(4);
            else if (Array.Exists(arguments, argument => argument == "-captureReward"))
            {
                currentLevel = 1;
                rewardGuardian = GuardianType.WindOwl;
                rewardTitle = "CÚ GIÓ";
                state = MatchState.Reward;
            }
            else if (Array.Exists(arguments, argument => argument == "-captureDefeat"))
            {
                StartLevel(1);
                state = MatchState.Defeat;
            }
            else if (Array.Exists(arguments, argument => argument == "-captureVictory"))
            {
                StartLevel(5);
                state = MatchState.Victory;
            }
            else if (Array.Exists(arguments, argument => argument == "-captureSpeed"))
            {
                StartLevel(1);
                gameSpeed = 2f;
            }
            else if (Array.Exists(arguments, argument => argument == "-captureSettingsOff"))
            {
                OpenSettings(MatchState.MainMenu);
                musicEnabled = false;
                sfxEnabled = false;
                musicSource.mute = true;
                sfxSource.mute = true;
            }
            else if (Array.Exists(arguments, argument => argument == "-captureGameplay"))
                StartLevel(1);
            if (captureProgress)
                StartCoroutine(VerifyCampaignPreview());
            else if (capturePlacement)
                StartCoroutine(VerifyPlacementPreview());
            else if (captureLaser)
                StartCoroutine(VerifyLaserPreview());
            else if (captureAnimation)
                StartCoroutine(CaptureAnimationPreview());
            else if (Array.Exists(arguments, argument => argument.StartsWith("-capture")))
                StartCoroutine(CapturePreview());
        }

        private IEnumerator CapturePreview()
        {
            yield return new WaitForSeconds(1.5f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(Application.dataPath, "../ForestGuardians-preview.png"));
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }

        private IEnumerator CaptureAnimationPreview()
        {
            yield return new WaitForSeconds(0.15f);
            spawnOrders.Clear();
            enemies.Clear();
            energy = 999;

            selectedGuardian = GuardianType.EnergyFlower;
            PlaceGuardian(0, 1);
            selectedGuardian = GuardianType.PoisonMushroom;
            PlaceGuardian(1, 2);
            selectedGuardian = GuardianType.SoulStone;
            PlaceGuardian(2, 2);
            selectedGuardian = GuardianType.WindOwl;
            PlaceGuardian(3, 1);

            SpawnEnemy(EnemyType.Miner, 0);
            enemies[^1].x = 835;
            UpdateEnemyRect(enemies[^1]);
            SpawnEnemy(EnemyType.Shield, 1);
            enemies[^1].x = 900;
            UpdateEnemyRect(enemies[^1]);
            SpawnEnemy(EnemyType.Chainsaw, 2);
            GuardianUnit blocker = grid[2, 2];
            enemies[^1].x = blocker.rect.xMax + 42;
            UpdateEnemyRect(enemies[^1]);
            SpawnEnemy(EnemyType.Laser, 3);
            enemies[^1].x = 945;
            UpdateEnemyRect(enemies[^1]);
            SpawnEnemy(EnemyType.Drone, 4);
            enemies[^1].x = 865;
            UpdateEnemyRect(enemies[^1]);

            yield return new WaitForSeconds(0.42f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(Application.dataPath, "../preview-animation-step-1.png"));
            yield return new WaitForSeconds(0.30f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(Application.dataPath, "../preview-animation-step-2.png"));
            yield return new WaitForSeconds(0.30f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(Application.dataPath, "../preview-animation-step-3.png"));
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        private void LoadArt()
        {
            background = Resources.Load<Texture2D>("Art/gameplay-board-exact-v4");
            levelBackgrounds[0] = background;
            levelBackgrounds[1] = Resources.Load<Texture2D>("Art/gameplay-level2-swamp-v1");
            levelBackgrounds[2] = Resources.Load<Texture2D>("Art/gameplay-level3-crystal-v1");
            levelBackgrounds[3] = Resources.Load<Texture2D>("Art/gameplay-level4-ancient-v1");
            levelBackgrounds[4] = Resources.Load<Texture2D>("Art/gameplay-level5-heart-v1");
            menuBackground = Resources.Load<Texture2D>("Art/forest-menu-v3");
            chapterMap = Resources.Load<Texture2D>("Art/chapter-map-v3");
            exactMainMenu = Resources.Load<Texture2D>("Art/ui/main-menu-exact");
            exactLoading = Resources.Load<Texture2D>("Art/ui/loading-exact");
            exactLevelSelect = Resources.Load<Texture2D>("Art/ui/level-select-clean-v2");
            pausePanel = Resources.Load<Texture2D>("Art/ui/pause-panel-soft-v2");
            dialogPanel = Resources.Load<Texture2D>("Art/ui/dialog-panel-clean-v3");
            woodButtonTexture = Resources.Load<Texture2D>("Art/ui/wood-button-clean-v3");
            speedButtonTexture = Resources.Load<Texture2D>("Art/ui/speed-button-clean-v3");
            settingsPanel = Resources.Load<Texture2D>("Art/ui/settings-panel-soft-v2");
            musicIcon = Resources.Load<Texture2D>("Art/ui/icon-music-soft-v1");
            soundIcon = Resources.Load<Texture2D>("Art/ui/icon-sound-soft-v1");
            titleFont = Resources.Load<Font>("Fonts/ForestTitle");
            uiBoldFont = Resources.Load<Font>("Fonts/ForestUIBold");
            bodyFont = Resources.Load<Font>("Fonts/ForestBody");
            titleScreen = Resources.Load<Texture2D>("Art/title-screen-v2");
            spiritTree = Resources.Load<Texture2D>("Art/spirit-tree-v2");
            guardianAtlas = Resources.Load<Texture2D>("Art/guardian-atlas-v3");
            enemyAtlas = Resources.Load<Texture2D>("Art/enemy-atlas-v3");
            guardianTextures[GuardianType.EnergyFlower] = Resources.Load<Texture2D>("Art/guardians/energy-flower");
            guardianTextures[GuardianType.PoisonMushroom] = Resources.Load<Texture2D>("Art/guardians/poison-mushroom");
            guardianTextures[GuardianType.WindOwl] = Resources.Load<Texture2D>("Art/guardians/wind-owl");
            guardianTextures[GuardianType.SoulStone] = Resources.Load<Texture2D>("Art/guardians/soul-stone");
            guardianTextures[GuardianType.Vine] = Resources.Load<Texture2D>("Art/guardians/vine");
            guardianTextures[GuardianType.ThunderFlower] = Resources.Load<Texture2D>("Art/guardians/energy-flower");
            vineTexture = guardianTextures[GuardianType.Vine];
            windOwlDown = Resources.Load<Texture2D>("Art/guardians/wind-owl-down");
            chainsawWalkSheet = Resources.Load<Texture2D>("Art/enemies/chainsaw-robot-walk-sheet");
            enemyTextures[EnemyType.Miner] = Resources.Load<Texture2D>("Art/enemies/miner-robot");
            enemyTextures[EnemyType.Chainsaw] = Resources.Load<Texture2D>("Art/enemies/chainsaw-robot");
            enemyTextures[EnemyType.Shield] = Resources.Load<Texture2D>("Art/enemies/shield-robot");
            enemyTextures[EnemyType.Laser] = Resources.Load<Texture2D>("Art/enemies/laser-robot");
            enemyTextures[EnemyType.DrillBoss] = Resources.Load<Texture2D>("Art/enemies/drill-boss");
            enemyTextures[EnemyType.Drone] = Resources.Load<Texture2D>("Art/enemies/drone");
            ConfigureRuntimeTextures();
            whiteTexture = Texture2D.whiteTexture;
            radialGlowTexture = CreateRadialGlowTexture(64);
            redSlashTexture = CreateRedSlashTexture(128);
        }

        private void SetupAudio()
        {
            if (FindFirstObjectByType<Camera>() == null)
            {
                Camera gameCamera = gameObject.AddComponent<Camera>();
                gameCamera.orthographic = true;
                gameCamera.cullingMask = 0;
                gameCamera.clearFlags = CameraClearFlags.SolidColor;
                gameCamera.backgroundColor = Color.black;
            }
            if (FindFirstObjectByType<AudioListener>() == null)
                gameObject.AddComponent<AudioListener>();
            musicSource = gameObject.AddComponent<AudioSource>();
            sfxSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.spatialBlend = 0f;
            musicSource.priority = 0;
            musicSource.ignoreListenerPause = true;
            musicSource.bypassEffects = true;
            musicSource.volume = 0.95f;
            musicSource.mute = false;
            sfxSource.spatialBlend = 0f;
            sfxSource.priority = 0;
            sfxSource.ignoreListenerPause = true;
            sfxSource.volume = 1f;
            sfxSource.mute = false;
            AudioListener.pause = false;
            AudioListener.volume = 1f;
            musicSource.clip = Resources.Load<AudioClip>("Audio/forest-theme") ?? CreateForestMusic();
            sfxClips["ui"] = Resources.Load<AudioClip>("Audio/ui-click") ?? CreateToneClip("ui", 0.12f, 620f, 980f, 0.55f, false);
            sfxClips["place"] = Resources.Load<AudioClip>("Audio/place") ?? CreateToneClip("place", 0.26f, 280f, 620f, 0.60f, true);
            sfxClips["shot"] = Resources.Load<AudioClip>("Audio/shot") ?? CreateToneClip("shot", 0.13f, 480f, 820f, 0.50f, false);
            sfxClips["hit"] = Resources.Load<AudioClip>("Audio/hit") ?? CreateToneClip("hit", 0.15f, 190f, 82f, 0.58f, true);
            sfxClips["impact"] = Resources.Load<AudioClip>("Audio/impact") ?? CreateToneClip("impact", 0.20f, 240f, 58f, 0.72f, true);
            sfxClips["warning"] = Resources.Load<AudioClip>("Audio/warning") ?? CreateToneClip("warning", 0.38f, 580f, 300f, 0.68f, false);
            sfxClips["reward"] = Resources.Load<AudioClip>("Audio/reward") ?? CreateArpeggioClip("reward", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.17f, 0.62f);
            sfxClips["victory"] = Resources.Load<AudioClip>("Audio/victory") ?? CreateArpeggioClip("victory", new[] { 392f, 523.25f, 659.25f, 783.99f }, 0.22f, 0.62f);
            ApplyAudioSettings();
        }

        private IEnumerator StartAudioWhenReady()
        {
            yield return null;
            yield return new WaitForSecondsRealtime(0.15f);
            AudioListener.pause = false;
            AudioListener.volume = 1f;
            ApplyAudioSettings();
            if (musicEnabled && musicSource != null && musicSource.clip != null)
            {
                musicSource.Stop();
                musicSource.Play();
            }
            yield return new WaitForSecondsRealtime(1f);
            float[] output = new float[512];
            AudioListener.GetOutputData(output, 0);
            float power = 0f;
            foreach (float sample in output) power += sample * sample;
            Debug.Log($"AUDIO_READY listener={(FindFirstObjectByType<AudioListener>() != null)} music={musicEnabled} sfx={sfxEnabled} clip={(musicSource != null && musicSource.clip != null)} playing={(musicSource != null && musicSource.isPlaying)} volume={(musicSource != null ? musicSource.volume : 0f):0.00} outputRms={Mathf.Sqrt(power / output.Length):0.0000}");
        }

        private AudioClip CreateForestMusic()
        {
            const int sampleRate = 22050;
            const float duration = 16f;
            int sampleCount = Mathf.RoundToInt(sampleRate * duration);
            float[] data = new float[sampleCount];
            float[] melody = { 261.63f, 329.63f, 392f, 329.63f, 293.66f, 349.23f, 440f, 392f, 261.63f, 329.63f, 392f, 523.25f, 440f, 392f, 329.63f, 293.66f };
            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleRate;
                int beat = Mathf.FloorToInt(t / 1f) % melody.Length;
                float beatT = Mathf.Repeat(t, 1f);
                float envelope = Mathf.SmoothStep(0, 1, Mathf.Min(beatT * 8f, (1f - beatT) * 2.2f));
                float note = melody[beat];
                float pad = Mathf.Sin(2 * Mathf.PI * (beat < 8 ? 130.81f : 146.83f) * t) * 0.12f;
                float flute = (Mathf.Sin(2 * Mathf.PI * note * t) + Mathf.Sin(2 * Mathf.PI * note * 2f * t) * 0.18f) * envelope * 0.18f;
                float shimmer = Mathf.Sin(2 * Mathf.PI * 1046.5f * t) * (0.022f + Mathf.Sin(t * 0.7f) * 0.006f);
                data[i] = pad + flute + shimmer;
            }
            AudioClip clip = AudioClip.Create("Forest Guardians Theme", sampleCount, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateToneClip(string name, float duration, float startFrequency, float endFrequency, float volume, bool noisy)
        {
            const int sampleRate = 22050;
            int count = Mathf.RoundToInt(duration * sampleRate);
            float[] data = new float[count];
            uint noise = 2463534242u;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float frequency = Mathf.Lerp(startFrequency, endFrequency, t);
                float envelope = Mathf.Sin(t * Mathf.PI) * (1f - t * 0.35f);
                float sample = Mathf.Sin(2 * Mathf.PI * frequency * (i / (float)sampleRate));
                if (noisy)
                {
                    noise ^= noise << 13; noise ^= noise >> 17; noise ^= noise << 5;
                    sample = sample * 0.72f + ((noise & 65535) / 32767.5f - 1f) * 0.28f;
                }
                data[i] = sample * envelope * volume;
            }
            AudioClip clip = AudioClip.Create(name, count, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateArpeggioClip(string name, float[] notes, float noteDuration, float volume)
        {
            const int sampleRate = 22050;
            int count = Mathf.RoundToInt(notes.Length * noteDuration * sampleRate);
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float time = i / (float)sampleRate;
                int noteIndex = Mathf.Min(notes.Length - 1, Mathf.FloorToInt(time / noteDuration));
                float local = Mathf.Repeat(time, noteDuration) / noteDuration;
                float envelope = Mathf.Sin(local * Mathf.PI);
                data[i] = Mathf.Sin(2 * Mathf.PI * notes[noteIndex] * time) * envelope * volume;
            }
            AudioClip clip = AudioClip.Create(name, count, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private void PlaySfx(string key, bool gated = false)
        {
            if (!sfxEnabled || sfxSource == null || !sfxClips.TryGetValue(key, out AudioClip clip)) return;
            if (gated && sfxGate > 0) return;
            sfxSource.PlayOneShot(clip);
            if (gated) sfxGate = 0.08f;
        }

        private void ApplyAudioSettings()
        {
            if (musicSource != null)
            {
                musicSource.enabled = true;
                musicSource.mute = !musicEnabled;
                if (musicEnabled && musicSource.clip != null && !musicSource.isPlaying) musicSource.Play();
            }
            if (sfxSource != null)
            {
                sfxSource.enabled = true;
                sfxSource.mute = !sfxEnabled;
            }
            PlayerPrefs.SetInt("MusicEnabledV3", musicEnabled ? 1 : 0);
            PlayerPrefs.SetInt("SfxEnabledV3", sfxEnabled ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void ConfigureRuntimeTextures()
        {
            if (background != null) background.filterMode = FilterMode.Bilinear;
            foreach (Texture2D levelBackground in levelBackgrounds)
                if (levelBackground != null) levelBackground.filterMode = FilterMode.Bilinear;
            if (menuBackground != null) menuBackground.filterMode = FilterMode.Bilinear;
            if (chapterMap != null) chapterMap.filterMode = FilterMode.Bilinear;
            if (exactMainMenu != null) exactMainMenu.filterMode = FilterMode.Bilinear;
            if (exactLoading != null) exactLoading.filterMode = FilterMode.Bilinear;
            if (exactLevelSelect != null) exactLevelSelect.filterMode = FilterMode.Bilinear;
            if (pausePanel != null) pausePanel.filterMode = FilterMode.Bilinear;
            if (settingsPanel != null) settingsPanel.filterMode = FilterMode.Bilinear;
            if (musicIcon != null)
            {
                musicIcon.filterMode = FilterMode.Bilinear;
                musicIcon.wrapMode = TextureWrapMode.Clamp;
            }
            if (soundIcon != null)
            {
                soundIcon.filterMode = FilterMode.Bilinear;
                soundIcon.wrapMode = TextureWrapMode.Clamp;
            }
            if (guardianAtlas != null) guardianAtlas.filterMode = FilterMode.Bilinear;
            if (enemyAtlas != null) enemyAtlas.filterMode = FilterMode.Bilinear;
            if (titleScreen != null) titleScreen.filterMode = FilterMode.Bilinear;
            if (spiritTree != null) spiritTree.filterMode = FilterMode.Bilinear;
            if (windOwlDown != null)
            {
                windOwlDown.filterMode = FilterMode.Bilinear;
                windOwlDown.wrapMode = TextureWrapMode.Clamp;
            }
            if (chainsawWalkSheet != null)
            {
                chainsawWalkSheet.filterMode = FilterMode.Bilinear;
                chainsawWalkSheet.wrapMode = TextureWrapMode.Clamp;
            }
            foreach (Texture2D texture in guardianTextures.Values)
            {
                if (texture == null) continue;
                texture.filterMode = FilterMode.Bilinear;
                texture.wrapMode = TextureWrapMode.Clamp;
            }
            foreach (Texture2D texture in enemyTextures.Values)
            {
                if (texture == null) continue;
                texture.filterMode = FilterMode.Bilinear;
                texture.wrapMode = TextureWrapMode.Clamp;
            }
        }

        private void BuildLayout()
        {
            BuildPaintedBoardLayout();
            for (int i = 0; i < cardRects.Length; i++)
                cardRects[i] = new Rect(218 + i * 56, 30, 50, 65);
        }

        private void Update()
        {
            sfxGate = Mathf.Max(0, sfxGate - Time.unscaledDeltaTime);
            if (state == MatchState.Loading)
            {
                loadingTime += Time.deltaTime;
                if (loadingTime >= 1.65f)
                {
                    if (pendingLevel <= 0) state = MatchState.LevelSelect;
                    else StartLevel(pendingLevel);
                }
                return;
            }
            if (state != MatchState.Playing) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f) * gameSpeed;
            waveTime += dt;
            messageTimer = Mathf.Max(0, messageTimer - dt);
            treeHitFlash = Mathf.Max(0, treeHitFlash - dt);
            UpdateLaserBeams(dt);
            hudEnergyPulse = Mathf.Max(0, hudEnergyPulse - dt);

            SpawnScheduledEnemies();
            UpdateGuardians(dt);
            UpdateEnemies(dt);
            UpdateProjectiles(dt);
            UpdateEnergyOrbs(dt);
            UpdateImpactEffects(dt);
            CleanupUnits();
            CheckWaveState(dt);
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus || !musicEnabled || musicSource == null || musicSource.isPlaying) return;
            musicSource.Play();
        }

        private void SpawnScheduledEnemies()
        {
            for (int i = spawnOrders.Count - 1; i >= 0; i--)
            {
                if (spawnOrders[i].time > waveTime) continue;
                SpawnEnemy(spawnOrders[i].type, spawnOrders[i].row);
                spawnOrders.RemoveAt(i);
            }
        }

        private void UpdateGuardians(float dt)
        {
            foreach (GuardianUnit unit in guardians)
            {
                unit.animationTime += dt;
                unit.flashTime = Mathf.Max(0, unit.flashTime - dt);
                unit.hitTime = Mathf.Max(0, unit.hitTime - dt);
                unit.cooldown -= dt;

                if (unit.type == GuardianType.EnergyFlower && unit.cooldown <= 0)
                {
                    energyOrbs.Add(new EnergyOrb
                    {
                        start = new Vector2(unit.rect.center.x, unit.rect.y + 12),
                        position = new Vector2(unit.rect.center.x, unit.rect.y + 12),
                        end = new Vector2(125, 52),
                        amount = 20
                    });
                    unit.cooldown = 5.5f;
                    unit.flashTime = 1.1f;
                    ShowMessage("Hoa Năng Lượng tạo ra 20 năng lượng");
                    continue;
                }

                if (unit.type == GuardianType.SoulStone || unit.cooldown > 0) continue;
                EnemyUnit target = FindTarget(unit.row, unit.rect.center.x);
                if (target == null) continue;

                float damage = unit.type switch
                {
                    GuardianType.WindOwl => 42.5f,
                    GuardianType.Vine => 22f,
                    GuardianType.ThunderFlower => 58f,
                    _ => 18f
                };
                float interval = unit.type switch
                {
                    GuardianType.WindOwl => 1.7f,
                    GuardianType.Vine => 1.25f,
                    GuardianType.ThunderFlower => 1.45f,
                    _ => 1.55f
                };
                projectiles.Add(new ProjectileUnit
                {
                    sourceType = unit.type,
                    row = unit.row,
                    x = unit.rect.xMax - 6,
                    y = unit.rect.center.y,
                    speed = unit.type == GuardianType.WindOwl ? 155f : unit.type == GuardianType.ThunderFlower ? 560f : 350f,
                    damage = damage,
                    poisonDamage = unit.type == GuardianType.PoisonMushroom ? 16f : unit.type == GuardianType.Vine ? 10f : 0f,
                    color = unit.type == GuardianType.WindOwl ? new Color(0.55f, 0.92f, 1f) : unit.type == GuardianType.ThunderFlower ? new Color(0.72f, 0.48f, 1f) : new Color(0.45f, 0.92f, 0.25f),
                    target = target
                });
                unit.cooldown = interval;
                unit.flashTime = 0.18f;
                PlaySfx("shot", true);
            }
        }

        private void UpdateEnemies(float dt)
        {
            foreach (EnemyUnit enemy in enemies)
            {
                enemy.animationTime += dt;
                enemy.hitFlash = Mathf.Max(0, enemy.hitFlash - dt);
                enemy.actionTime = Mathf.Max(0, enemy.actionTime - dt);
                enemy.attackTimer -= dt;
                enemy.skillTimer -= dt;

                if (enemy.type == EnemyType.DrillBoss)
                {
                    if (!enemy.burrowed && enemy.skillTimer <= 0)
                    {
                        enemy.burrowed = true;
                        enemy.burrowTimer = 5f;
                        enemy.skillTimer = 15f;
                        ShowMessage("Boss Mũi Khoan đào xuống đất: miễn nhiễm 5 giây!");
                        foreach (ProjectileUnit projectile in projectiles)
                            if (projectile.target == enemy) projectile.target = null;
                    }
                    if (enemy.burrowed)
                    {
                        enemy.moving = true;
                        enemy.blocked = false;
                        enemy.burrowTimer -= dt;
                        enemy.x -= enemy.speed * 2.6f * dt;
                        if (enemy.burrowTimer <= 0) enemy.burrowed = false;
                        UpdateEnemyRect(enemy);
                        continue;
                    }
                }

                if (enemy.type == EnemyType.Laser && enemy.skillTimer <= 0)
                {
                    FireLaser(enemy);
                    enemy.skillTimer = 3f;

                }

                GuardianUnit blocker = FindBlocker(enemy);
                if (blocker != null)
                {
                    enemy.moving = false;
                    enemy.blocked = true;
                    if (enemy.attackTimer <= 0)
                    {
                        blocker.hp -= enemy.damage;
                        blocker.hitTime = 0.25f;
                        AddImpact(blocker.rect.center, new Color(1f, 0.24f, 0.12f), 30f);
                        PlaySfx("impact");
                        enemy.actionTime = enemy.type == EnemyType.Chainsaw ? 0.50f : 0.30f;
                        enemy.attackTimer = enemy.type == EnemyType.Chainsaw ? 0.72f : 1f;
                    }
                }
                else if (enemy.attackTimer <= 0)
                {
                    enemy.moving = true;
                    enemy.blocked = false;
                    enemy.x -= enemy.speed * dt;
                }
                else
                {
                    enemy.moving = false;
                    enemy.blocked = false;
                }

                UpdateEnemyRect(enemy);
                if (!enemy.warningPlayed && enemy.rect.xMin <= boardRect.xMax - boardRect.width * 0.18f)
                {
                    enemy.warningPlayed = true;
                    PlaySfx("warning", true);
                }
                if (enemy.x < treeRect.xMax - 10)
                {
                    enemy.hp = 0;
                    DamageTree();
                }
            }
        }

        private void FireLaser(EnemyUnit laser)
        {
            laser.moving = false;
            Vector2 muzzle = GetLaserMuzzle(laser);
            GuardianUnit target = null;
            float bestX = float.MinValue;
            foreach (GuardianUnit guardian in guardians)
            {
                if (guardian.hp <= 0 || guardian.row != laser.row || guardian.rect.center.x >= muzzle.x) continue;
                if (guardian.rect.center.x > bestX)
                {
                    bestX = guardian.rect.center.x;
                    target = guardian;
                }
            }
            float targetX = target != null ? target.rect.center.x : Mathf.Min(treeRect.xMax - 20, muzzle.x);
            LaserBeam beam = new()
            {
                source = laser,
                target = target,
                origin = muzzle,
                targetX = targetX,
                travelTime = Mathf.Max(.15f, Mathf.Abs(muzzle.x - targetX) / LaserBeam.Speed)
            };
            laserBeams.Add(beam);
            laser.attackTimer = beam.travelTime + LaserBeam.Afterglow;
            laser.actionTime = laser.attackTimer;
            PlaySfx("shot", true);
        }

        private void UpdateProjectiles(float dt)
        {
            for (int i = projectiles.Count - 1; i >= 0; i--)
            {
                ProjectileUnit projectile = projectiles[i];
                if (projectile.target == null || projectile.target.hp <= 0 || projectile.target.burrowed)
                {
                    projectiles.RemoveAt(i);
                    continue;
                }

                projectile.x += projectile.speed * dt;
                if (projectile.x < projectile.target.rect.center.x - 22) continue;
                projectile.target.hp -= projectile.damage;
                projectile.target.hitFlash = 0.15f;
                if (projectile.poisonDamage > 0) projectile.target.hp -= projectile.poisonDamage;
                AddImpact(projectile.target.rect.center, projectile.color, 24f);
                PlaySfx("impact");
                projectiles.RemoveAt(i);
            }
        }

        private void UpdateEnergyOrbs(float dt)
        {
            for (int i = energyOrbs.Count - 1; i >= 0; i--)
            {
                EnergyOrb orb = energyOrbs[i];
                orb.progress += dt / 1.15f;
                float t = Mathf.SmoothStep(0, 1, Mathf.Clamp01(orb.progress));
                Vector2 control = new(orb.start.x + 60, Mathf.Min(orb.start.y, orb.end.y) - 105);
                orb.position = Bezier(orb.start, control, orb.end, t);
                if (orb.progress < 1) continue;
                energy += orb.amount;
                hudEnergyPulse = 0.45f;
                energyOrbs.RemoveAt(i);
            }
        }

        private static Vector2 Bezier(Vector2 a, Vector2 b, Vector2 c, float t)
        {
            float u = 1 - t;
            return u * u * a + 2 * u * t * b + t * t * c;
        }

        private void UpdateImpactEffects(float dt)
        {
            for (int i = impactEffects.Count - 1; i >= 0; i--)
            {
                impactEffects[i].age += dt;
                if (impactEffects[i].age >= impactEffects[i].duration)
                    impactEffects.RemoveAt(i);
            }
        }

        private void AddImpact(Vector2 position, Color color, float radius)
        {
            if (impactEffects.Count >= 48) impactEffects.RemoveAt(0);
            impactEffects.Add(new ImpactEffect
            {
                position = position,
                color = color,
                radius = radius,
                duration = 0.34f
            });
        }

        private void CleanupUnits()
        {
            for (int i = guardians.Count - 1; i >= 0; i--)
            {
                if (guardians[i].hp > 0) continue;
                grid[guardians[i].row, guardians[i].column] = null;
                guardians.RemoveAt(i);
            }
            enemies.RemoveAll(enemy => enemy.hp <= 0);
        }

        private void CheckWaveState(float dt)
        {
            if (state != MatchState.Playing || treeLives <= 0) return;
            if (spawnOrders.Count > 0 || enemies.Count > 0) return;
            if (wave >= 3)
            {
                PrepareReward();
                return;
            }
            nextWaveTimer += dt;
            if (nextWaveTimer >= 4f) StartWave(wave + 1);
        }

        private void StartWave(int number)
        {
            wave = number;
            waveTime = 0;
            nextWaveTimer = 0;
            spawnOrders.Clear();
            BuildWave(number);
            state = MatchState.Playing;
            ShowMessage(number == 3 && currentLevel == 5 ? "ĐỢT CUỐI: BOSS MŨI KHOAN SẮP XUẤT HIỆN" : "Đợt " + number + " bắt đầu");
        }

        private void BuildWave(int number)
        {
            EnemyType[] pool = currentLevel switch
            {
                1 => new[] { EnemyType.Miner, EnemyType.Chainsaw },
                2 => new[] { EnemyType.Miner, EnemyType.Chainsaw, EnemyType.Shield },
                3 => new[] { EnemyType.Miner, EnemyType.Shield, EnemyType.Drone, EnemyType.Laser },
                4 => new[] { EnemyType.Miner, EnemyType.Chainsaw, EnemyType.Shield, EnemyType.Drone, EnemyType.Laser },
                _ => new[] { EnemyType.Miner, EnemyType.Chainsaw, EnemyType.Shield, EnemyType.Drone, EnemyType.Laser }
            };
            int count = currentLevel switch
            {
                1 => number == 1 ? 2 : 2 + number,
                2 => number == 1 ? 3 : 3 + number,
                3 => number == 1 ? 4 : 4 + number,
                4 => number == 1 ? 5 : 5 + number,
                _ => number == 1 ? 6 : number == 2 ? 9 : 12
            };
            for (int i = 0; i < count; i++)
            {
                EnemyType type = pool[random.Next(0, pool.Length)];
                float laserThreshold = number == 2 ? 0.80f : 0.30f;
                bool lateLaserPhase = currentLevel >= 3 && number >= 2 && i >= Mathf.CeilToInt(count * laserThreshold);
                if (lateLaserPhase && (i == count - 1 || random.NextDouble() < 0.30))
                    type = EnemyType.Laser;

                float spacing = number == 1 ? Mathf.Max(3.1f, 4.2f - currentLevel * 0.15f) : Mathf.Max(1.65f, 3.25f - currentLevel * 0.22f);
                float openingDelay = number == 1 ? 5.2f : 3.2f;
                spawnOrders.Add(new SpawnOrder(openingDelay + i * spacing, random.Next(0, Rows), type));
            }
            if (currentLevel == 5 && number == 3)
                spawnOrders.Add(new SpawnOrder(3f + count * 1.8f, 2, EnemyType.DrillBoss));
        }

        private void SpawnEnemy(EnemyType type, int row)
        {
            (float hp, float speed, float damage) stats = type switch
            {
                EnemyType.Miner => (130f, 24f, 18f),
                EnemyType.Chainsaw => (185f, 22f, 35f),
                EnemyType.Shield => (310f, 15f, 20f),
                EnemyType.Laser => (220f, 18f, 16f),
                EnemyType.Drone => (100f, 32f, 16f),
                _ => (1800f, 10f, 48f)
            };
            float hpScale = wave == 1 ? 0.70f : wave == 2 ? 0.88f : 1f;
            float speedScale = wave == 1 ? 0.72f : wave == 2 ? 0.88f : 1f;
            float damageScale = wave == 1 ? 0.62f : wave == 2 ? 0.82f : 1f;
            EnemyUnit enemy = new()
            {
                type = type,
                row = row,
                x = 1190,
                hp = stats.hp * hpScale,
                maxHp = stats.hp * hpScale,
                speed = stats.speed * speedScale,
                damage = stats.damage * damageScale,
                skillTimer = type == EnemyType.Laser ? 1.5f : type == EnemyType.DrillBoss ? 6f : 99f
            };
            UpdateEnemyRect(enemy);
            enemies.Add(enemy);
            PlaySfx("warning", true);
        }

        private void UpdateEnemyRect(EnemyUnit enemy)
        {
            float width = enemy.type == EnemyType.DrillBoss ? 168 : enemy.type == EnemyType.Shield ? 94 : 84;
            float height = enemy.type == EnemyType.DrillBoss ? 100 : 84;
            enemy.rect = new Rect(enemy.x - width * 0.5f, RowCenter(enemy.row) - height * 0.58f, width, height);
        }

        private GuardianUnit FindBlocker(EnemyUnit enemy)
        {
            GuardianUnit best = null;
            float bestDistance = 9999;
            foreach (GuardianUnit guardian in guardians)
            {
                if (guardian.hp <= 0 || guardian.row != enemy.row) continue;
                float distance = enemy.rect.xMin - guardian.rect.xMax;
                if (distance >= -12 && distance < 18 && distance < bestDistance)
                {
                    bestDistance = distance;
                    best = guardian;
                }
            }
            return best;
        }

        private EnemyUnit FindTarget(int row, float originX)
        {
            EnemyUnit best = null;
            float bestX = float.MaxValue;
            foreach (EnemyUnit enemy in enemies)
            {
                if (enemy.hp <= 0 || enemy.row != row || enemy.burrowed || enemy.x <= originX || enemy.x >= bestX) continue;
                best = enemy;
                bestX = enemy.x;
            }
            return best;
        }

        private void PlaceGuardian(int row, int col)
        {
            if (row < 0 || row >= Rows || col < 0 || col >= Columns || tileRects[row, col].width <= 0 || grid[row, col] != null) return;
            int cardIndex = Array.IndexOf(cardTypes, selectedGuardian);
            int cost = guardianCosts[cardIndex];
            if (energy < cost)
            {
                ShowMessage("Không đủ Năng Lượng Tự Nhiên");
                return;
            }

            float hp = selectedGuardian switch
            {
                GuardianType.EnergyFlower => 160f,
                GuardianType.PoisonMushroom => 130f,
                GuardianType.SoulStone => 470f,
                GuardianType.Vine => 190f,
                GuardianType.ThunderFlower => 145f,
                _ => 120f
            };
            Rect cell = tileRects[row, col];
            GuardianUnit guardian = new()
            {
                type = selectedGuardian,
                row = row,
                column = col,
                hp = hp,
                maxHp = hp,
                cooldown = selectedGuardian == GuardianType.EnergyFlower ? 3.5f : 0.4f,
                rect = GetGuardianPlacementRect(cell, selectedGuardian)
            };
            energy -= cost;
            grid[row, col] = guardian;
            guardians.Add(guardian);
            PlaySfx("place");
        }

        private static Rect GetGuardianPlacementRect(Rect cell, GuardianType type)
        {
            float width = cell.width * .76f;
            float height = cell.height * .76f;
            return new Rect(cell.center.x - width * .5f, cell.center.y - height * .5f, width, height);
        }

        private void DamageTree()
        {
            if (state != MatchState.Playing) return;
            treeLives--;
            treeHitFlash = 0.45f;
            AddImpact(new Vector2(treeRect.xMax - 18, treeRect.center.y), new Color(1f, 0.16f, 0.08f), 54f);
            PlaySfx("impact");
            if (treeLives <= 0)
            {
                treeLives = 0;
                state = MatchState.Defeat;
            }
        }

        private void StartLevel(int level)
        {
            if (!previewMode && !IsLevelUnlocked(level))
            {
                selectedMapLevel = Mathf.Clamp(selectedMapLevel, 1, HighestUnlockedLevel);
                state = MatchState.LevelSelect;
                return;
            }
            currentLevel = Mathf.Clamp(level, 1, 5);
            BuildLayout();
            guardians.Clear();
            enemies.Clear();
            projectiles.Clear();
            laserBeams.Clear();
            energyOrbs.Clear();
            impactEffects.Clear();
            spawnOrders.Clear();
            Array.Clear(grid, 0, grid.Length);
            energy = currentLevel <= 2 ? 120 : currentLevel == 3 ? 110 : currentLevel == 4 ? 100 : 90;
            treeLives = 5;
            wave = 0;
            gameSpeed = 1f;
            selectedGuardian = GuardianType.EnergyFlower;
            PlayerPrefs.SetInt("SelectedMapLevel", currentLevel);
            StartWave(1);
        }

        private void BeginLoading(int level)
        {
            if (level > 0 && !previewMode && !IsLevelUnlocked(level))
            {
                selectedMapLevel = Mathf.Clamp(selectedMapLevel, 1, HighestUnlockedLevel);
                state = MatchState.LevelSelect;
                return;
            }
            pendingLevel = level;
            loadingTime = 0;
            state = MatchState.Loading;
        }

        private void RestartGame() => StartLevel(currentLevel);

        private bool IsGuardianUnlocked(GuardianType type)
        {
            if (type == GuardianType.EnergyFlower || type == GuardianType.PoisonMushroom) return true;
            if (type == GuardianType.WindOwl) return currentLevel >= 2;
            if (type == GuardianType.SoulStone) return currentLevel >= 3;
            if (type == GuardianType.Vine) return currentLevel >= 4;
            return currentLevel >= 5;
        }

        private void PrepareReward()
        {
            RecordCampaignVictory(currentLevel);
            rewardGuardian = currentLevel switch
            {
                1 => GuardianType.WindOwl,
                2 => GuardianType.SoulStone,
                3 => GuardianType.Vine,
                4 => GuardianType.ThunderFlower,
                _ => GuardianType.EnergyFlower
            };
            rewardTitle = currentLevel == 5 ? "MẦM CỔ THỤ" : guardianNames[Array.IndexOf(cardTypes, rewardGuardian)];
            state = MatchState.Reward;
            PlaySfx("reward");
        }

        private void ShowMessage(string value)
        {
            message = value;
            messageTimer = 2.2f;
        }

        private float RowCenter(int row) => tileRects[row, 0].center.y;

        private void OnGUI()
        {
            float scale = Mathf.Min(Screen.width / DesignWidth, Screen.height / DesignHeight);
            float offsetX = (Screen.width - DesignWidth * scale) * 0.5f;
            float offsetY = (Screen.height - DesignHeight * scale) * 0.5f;
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(offsetX, offsetY, 0), Quaternion.identity, new Vector3(scale, scale, 1));
            EnsureStyles();

            DrawBackground();
            if (state == MatchState.MainMenu)
            {
                DrawMainMenu();
            }
            else if (state == MatchState.Loading)
            {
                DrawLoadingScreen();
            }
            else if (state == MatchState.LevelSelect)
            {
                DrawLevelSelect();
            }
            else if (state == MatchState.Settings)
            {
                if (settingsReturnState == MatchState.MainMenu)
                {
                    if (exactMainMenu != null) GUI.DrawTexture(new Rect(0, 0, DesignWidth, DesignHeight), exactMainMenu, ScaleMode.StretchToFill, true);
                    DrawReferenceEffects(false);
                }
                else if (settingsReturnState == MatchState.LevelSelect)
                {
                    if (exactLevelSelect != null) GUI.DrawTexture(new Rect(0, 0, DesignWidth, DesignHeight), exactLevelSelect, ScaleMode.StretchToFill, true);
                    DrawReferenceEffects(false);
                }
                else
                {
                    DrawBoard();
                    DrawTree();
                    DrawUnits();
                    DrawProjectiles();
                    DrawEnergyOrbs();
                    DrawHud(false);
                }
                DrawSettings();
            }
            else
            {
                DrawBoard();
                DrawTree();
                DrawUnits();
                DrawProjectiles();
                DrawImpactEffects();
                DrawEnergyOrbs();
                DrawHud(state == MatchState.Playing);
                HandleBoardClicks();
                DrawOverlay();
            }

            GUI.matrix = previous;
        }

        private void DrawBackground()
        {
            Texture2D activeBackground = levelBackgrounds[Mathf.Clamp(currentLevel - 1, 0, levelBackgrounds.Length - 1)];
            if (activeBackground == null) activeBackground = background;
            if (activeBackground != null)
                GUI.DrawTexture(new Rect(0, 0, DesignWidth, DesignHeight), activeBackground, ScaleMode.StretchToFill, true);
        }

        private void DrawMovingFoliage()
        {
            for (int i = 0; i < 26; i++)
            {
                float x = 8 + i * 50f;
                float height = 16 + (i * 13 % 23);
                float sway = Mathf.Sin(Time.time * (1.15f + i % 4 * 0.08f) + i * 0.71f) * (4 + i % 3);
                float baseY = 704;
                Color color = i % 2 == 0 ? new Color(0.18f, 0.48f, 0.25f, 0.42f) : new Color(0.28f, 0.60f, 0.30f, 0.32f);
                DrawLine(new Vector2(x, baseY), new Vector2(x + sway, baseY - height), 2.2f, color);
                DrawLine(new Vector2(x + sway * 0.55f, baseY - height * 0.55f), new Vector2(x + sway + 6, baseY - height * 0.72f), 1.4f, color);
            }
        }

        private void DrawBoard()
        {
            // The painted grid is intentionally left unobstructed. Placement snaps by cell in HandleBoardClicks.
        }

        private void DrawMainMenu()
        {
            if (exactMainMenu != null) GUI.DrawTexture(new Rect(0, 0, DesignWidth, DesignHeight), exactMainMenu, ScaleMode.StretchToFill, true);
            DrawReferenceEffects(false);

            if (ReferenceHotspot(new Rect(482, 292, 318, 106)))
            {
                PlaySfx("ui");
                BeginLoading(1);
            }
            if (ReferenceHotspot(new Rect(520, 407, 240, 78)))
            {
                PlaySfx("ui");
                state = MatchState.LevelSelect;
            }
            if (ReferenceHotspot(new Rect(520, 493, 240, 78))) OpenSettings(MatchState.MainMenu);
            if (ReferenceHotspot(new Rect(520, 579, 240, 78))) Application.Quit();
            if (ReferenceHotspot(new Rect(1174, 648, 78, 65))) OpenSettings(MatchState.MainMenu);
        }

        private void DrawLoadingScreen()
        {
            if (exactLoading != null) GUI.DrawTexture(new Rect(0, 0, DesignWidth, DesignHeight), exactLoading, ScaleMode.StretchToFill, true);
            DrawReferenceEffects(true);
            float progress = Mathf.Clamp01(loadingTime / 1.65f);
            Rect track = new(405, 590, 470, 36);
            DrawColor(track, new Color(0.05f, 0.20f, 0.08f, 0.86f));
            Rect fill = new(track.x + 4, track.y + 4, (track.width - 8) * progress, track.height - 8);
            DrawColor(fill, new Color(0.49f, 1f, 0.28f, 0.90f));
            DrawTintedTexture(new Rect(fill.xMax - 32, fill.y - 15, 64, fill.height + 30), radialGlowTexture, new Color(0.80f, 1f, 0.58f, 0.72f));
            DrawBorder(track, 2, new Color(0.76f, 1f, 0.45f, 0.92f));
        }

        private void DrawLevelSelect()
        {
            if (exactLevelSelect != null) GUI.DrawTexture(new Rect(0, 0, DesignWidth, DesignHeight), exactLevelSelect, ScaleMode.StretchToFill, true);
            DrawReferenceEffects(false);

            Rect[] levelAreas =
            {
                new(174, 251, 154, 145),
                new(376, 251, 154, 145),
                new(579, 251, 154, 145),
                new(782, 251, 154, 145),
                new(985, 251, 154, 145)
            };
            for (int i = 0; i < levelAreas.Length; i++)
            {
                int level = i + 1;
                Rect area = levelAreas[i];
                bool unlocked = IsLevelUnlocked(level);
                if (unlocked && selectedMapLevel == level)
                {
                    float pulse = 0.24f + (Mathf.Sin(Time.time * 3f) + 1f) * 0.045f;
                    DrawTintedTexture(new Rect(area.x - 34, area.y - 32, area.width + 68, area.height + 64), radialGlowTexture, new Color(0.30f, 1f, 0.72f, pulse));
                    for (int spark = 0; spark < 4; spark++)
                    {
                        float angle = Time.time * 0.8f + spark * Mathf.PI * 0.5f;
                        Vector2 p = area.center + new Vector2(Mathf.Cos(angle) * 88f, Mathf.Sin(angle) * 72f);
                        DrawTintedTexture(new Rect(p.x - 5, p.y - 5, 10, 10), radialGlowTexture, new Color(0.55f, 1f, 0.78f, 0.82f));
                    }
                }
                FittedLabel(new Rect(area.x - 12, area.y - 35, area.width + 24, 28), "MÀN " + level, mapTitleStyle);
                if (!unlocked) DrawChapterLock(area);
                if (unlocked && GUI.Button(area, GUIContent.none, GUIStyle.none))
                {
                    TrySelectCampaignLevel(level);
                }
            }

            int index = selectedMapLevel - 1;
            GUI.BeginGroup(new Rect(390, 515, 393, 144));
            FittedLabel(new Rect(8, 0, 377, 28), "MÀN " + selectedMapLevel + ": " + levelNames[index], levelTitleStyle);
            FittedLabel(new Rect(8, 33, 377, 39), levelDescriptions[index], mapBodyStyle);
            FittedLabel(new Rect(8, 78, 377, 18), "Độ khó: " + levelDifficulty[index], mapMetaStyle);
            FittedLabel(new Rect(8, 100, 377, 18), "Kẻ địch: " + levelEnemyText[index], mapMetaStyle);
            FittedLabel(new Rect(8, 122, 377, 18), "Vệ binh: " + GetLevelGuardianText(selectedMapLevel), mapMetaStyle);
            GUI.EndGroup();
            FittedLabel(new Rect(813, 571, 151, 44), "BẮT ĐẦU", modalButtonStyle);
            if (ReferenceHotspot(new Rect(802, 551, 171, 72)))
            {
                BeginLoading(selectedMapLevel);
            }
            if (ReferenceHotspot(new Rect(22, 20, 86, 76)))
            {
                PlaySfx("ui");
                state = MatchState.MainMenu;
            }
            if (ReferenceHotspot(new Rect(1197, 650, 56, 52))) OpenSettings(MatchState.LevelSelect);
        }

        private string GetLevelGuardianText(int level) => level switch
        {
            1 => "Hoa Năng Lượng, Nấm Độc",
            2 => "+ Cú Gió",
            3 => "+ Đá Linh Hồn",
            4 => "+ Dây Leo",
            _ => "+ Hoa Sấm Sét"
        };

        private void DrawLevelPreview(Rect rect, int index, bool unlocked)
        {
            if (titleScreen == null) return;
            Rect uv = index switch
            {
                0 => new Rect(0f, 0.08f, 0.38f, 0.80f),
                1 => new Rect(0.30f, 0.08f, 0.40f, 0.80f),
                _ => new Rect(0.62f, 0.08f, 0.38f, 0.80f)
            };
            Color previous = GUI.color;
            GUI.color = unlocked ? Color.white : new Color(0.22f, 0.25f, 0.24f);
            GUI.DrawTextureWithTexCoords(rect, titleScreen, uv, true);
            GUI.color = previous;
        }

        private void DrawTree()
        {
            float pulse = 1f + Mathf.Sin(Time.time * 1.8f) * 0.045f;
            float glowSize = 230f * pulse;
            Color glow = treeHitFlash > 0 ? new Color(1f, 0.16f, 0.08f, 0.44f) : new Color(0.18f, 1f, 0.62f, 0.25f);
            DrawTintedTexture(new Rect(-40, 230, glowSize, glowSize), radialGlowTexture, glow);

            for (int i = 0; i < 7; i++)
            {
                float angle = Time.time * (0.34f + i * 0.018f) + i * 0.9f;
                Vector2 light = new(92 + Mathf.Cos(angle) * (58 + i * 3), 360 + Mathf.Sin(angle * 1.35f) * (138 + i * 3));
                float size = 5 + Mathf.Sin(Time.time * 4f + i) * 1.5f;
                DrawTintedTexture(new Rect(light.x - size, light.y - size, size * 2, size * 2), radialGlowTexture, new Color(0.45f, 1f, 0.72f, 0.78f));
            }

            for (int i = 0; i < 5; i++)
            {
                Color heart = i < treeLives ? new Color(0.35f, 1f, 0.68f) : new Color(0.18f, 0.22f, 0.20f);
                GUI.color = heart;
                GUI.Label(new Rect(24 + i * 27, 126, 27, 27), "♥", titleStyle);
            }
            GUI.color = Color.white;
        }

        private void DrawUnits()
        {
            foreach (GuardianUnit unit in guardians) DrawGuardian(unit);
            foreach (EnemyUnit enemy in enemies) DrawEnemy(enemy);
        }

        private void DrawGuardian(GuardianUnit unit)
        {
            Rect rect = unit.rect;
            float phase = unit.animationTime + unit.column * 0.37f + unit.row * 0.19f;
            float rotation = 0;
            float scaleX = 1f;
            float scaleY = 1f;

            switch (unit.type)
            {
                case GuardianType.EnergyFlower:
                    rotation = Mathf.Sin(phase * 1.75f) * 0.7f;
                    scaleX = 1f + Mathf.Sin(phase * 2.1f) * 0.012f;
                    scaleY = 1f - Mathf.Sin(phase * 2.1f) * 0.008f;
                    if (unit.flashTime > 0)
                    {
                        float bloom = Mathf.Sin(Mathf.Clamp01(unit.flashTime / 1.1f) * Mathf.PI);
                        scaleX += bloom * 0.035f;
                        scaleY += bloom * 0.08f;
                    }
                    break;
                case GuardianType.PoisonMushroom:
                    rect.y += Mathf.Sin(phase * 2.2f) * 1.1f;
                    rotation = Mathf.Sin(phase * 1.45f) * 0.8f;
                    if (unit.flashTime > 0)
                    {
                        float puff = Mathf.Sin(Mathf.Clamp01(unit.flashTime / 0.18f) * Mathf.PI);
                        scaleX += puff * 0.10f;
                        scaleY -= puff * 0.08f;
                        rect.x += puff * 4f;
                    }
                    break;
                case GuardianType.SoulStone:
                    rect.y += Mathf.Sin(phase * 1.8f) * 0.25f;
                    scaleX = scaleY = 1f + Mathf.Sin(phase * 2.4f) * 0.012f;
                    break;
                case GuardianType.WindOwl:
                    float wingBeat = Mathf.Sin(phase * (unit.flashTime > 0 ? 15f : 9f));
                    rect.y -= 1f + Mathf.Abs(wingBeat) * 1.2f;
                    if (unit.flashTime > 0) rect.x += 4f;
                    break;
                case GuardianType.Vine:
                    rotation = Mathf.Sin(phase * 1.3f) * 1.4f;
                    scaleY = 1f + Mathf.Sin(phase * 1.8f) * 0.025f;
                    if (unit.flashTime > 0) scaleX += 0.08f;
                    break;
                case GuardianType.ThunderFlower:
                    rotation = Mathf.Sin(phase * 2.1f) * 1.2f;
                    scaleX = scaleY = 1f + Mathf.Sin(phase * 3.1f) * 0.018f;
                    break;
            }

            rect = ScaleRectAroundCenter(rect, scaleX, scaleY);
            Matrix4x4 old = GUI.matrix;
            if (Mathf.Abs(rotation) > 0.01f)
                GUIUtility.RotateAroundPivot(rotation, new Vector2(rect.center.x, rect.yMax));

            if (unit.type == GuardianType.EnergyFlower && unit.flashTime > 0)
            {
                float pulse = 12 + Mathf.Sin(Time.time * 18) * 5;
                DrawTintedTexture(new Rect(rect.x - pulse, rect.y - pulse, rect.width + pulse * 2, rect.height + pulse * 2), radialGlowTexture, new Color(1f, 0.86f, 0.16f, 0.48f));
            }
            GUI.color = unit.hitTime > 0 ? new Color(1f, 0.52f, 0.52f) : Color.white;
            int guardianColumn = unit.type switch
            {
                GuardianType.EnergyFlower => 0,
                GuardianType.PoisonMushroom => 1,
                GuardianType.WindOwl => 2,
                _ => 3
            };
            float frameSpeed = 3.5f;
            int guardianRow = unit.type == GuardianType.WindOwl ? Mathf.FloorToInt(unit.animationTime * frameSpeed) % 2 : 0;
            if (unit.type == GuardianType.Vine && vineTexture != null)
                GUI.DrawTexture(rect, vineTexture, ScaleMode.ScaleToFit, true);
            else if (guardianAtlas != null)
            {
                if (unit.type == GuardianType.ThunderFlower) GUI.color *= new Color(0.72f, 0.58f, 1f, 1f);
                DrawCenteredGuardianFrame(rect, guardianColumn, guardianRow);
            }
            else
                GUI.DrawTexture(rect, guardianTextures[unit.type], ScaleMode.ScaleToFit, true);
            GUI.color = Color.white;
            GUI.matrix = old;

            if (unit.type == GuardianType.PoisonMushroom && unit.flashTime > 0)
            {
                float alpha = Mathf.Clamp01(unit.flashTime / 0.18f);
                Vector2 puff = new(unit.rect.xMax - 4, unit.rect.center.y - 4);
                for (int i = 0; i < 3; i++)
                {
                    float size = 12 + i * 7;
                    DrawTintedTexture(new Rect(puff.x + i * 7 - size * 0.5f, puff.y - i * 5 - size * 0.5f, size, size), radialGlowTexture, new Color(0.48f, 1f, 0.24f, alpha * (0.54f - i * 0.10f)));
                }
            }

            if (unit.type == GuardianType.ThunderFlower && unit.flashTime > 0)
            {
                Vector2 origin = new(unit.rect.xMax - 5, unit.rect.center.y);
                DrawLine(origin, origin + new Vector2(17, -10), 3, new Color(0.82f, 0.66f, 1f, 0.95f));
                DrawLine(origin + new Vector2(17, -10), origin + new Vector2(30, 8), 3, new Color(0.56f, 0.84f, 1f, 0.90f));
            }
            DrawHealthBar(new Rect(unit.rect.x + 8, unit.rect.yMax - 5, unit.rect.width - 16, 5), unit.hp / unit.maxHp, new Color(0.25f, 0.95f, 0.45f));
        }

        private void DrawEnemy(EnemyUnit enemy)
        {
            Rect rect = enemy.rect;
            float tilt = 0f;
            float trackPhase = enemy.animationTime * Mathf.Max(2f, enemy.speed * 0.12f);
            switch (enemy.type)
            {
                case EnemyType.Miner:
                    if (enemy.moving)
                    {
                        rect.y -= Mathf.Abs(Mathf.Sin(enemy.animationTime * 7.2f)) * 1f;
                        tilt = Mathf.Sin(enemy.animationTime * 7.2f) * 0.3f;
                    }
                    break;
                case EnemyType.Chainsaw:
                    if (enemy.moving)
                        rect.y -= Mathf.Abs(Mathf.Sin(enemy.animationTime * 5.4f)) * 1.5f;
                    if (enemy.blocked)
                    {
                        float lunge = enemy.actionTime > 0 ? Mathf.Sin(Mathf.Clamp01(enemy.actionTime / 0.50f) * Mathf.PI) : 0;
                        rect.x -= lunge * 6f;
                        tilt = -lunge * 0.5f;
                    }
                    break;
                case EnemyType.Shield:
                    if (enemy.moving) rect.y += Mathf.Sin(enemy.animationTime * 9f) * 0.6f;
                    break;
                case EnemyType.Laser:
                    rect = GetLaserRenderRect(enemy);
                    break;
                case EnemyType.Drone:
                    rect.y += Mathf.Sin(enemy.animationTime * 4.2f) * 2f;
                    tilt = Mathf.Sin(enemy.animationTime * 3.1f) * 2.2f;
                    break;
                case EnemyType.DrillBoss:
                    if (enemy.moving)
                    {
                        rect.y -= Mathf.Abs(Mathf.Sin(enemy.animationTime * 3.8f)) * 1.4f;
                        rect.x += Mathf.Sin(enemy.animationTime * 9f) * 0.7f;
                    }
                    break;
            }
            if (enemy.burrowed)
            {
                rect.y += 58;
                GUI.color = new Color(1, 1, 1, 0.28f);
            }
            else GUI.color = enemy.hitFlash > 0 ? new Color(1f, 0.55f, 0.55f) : Color.white;

            Matrix4x4 old = GUI.matrix;
            if (Mathf.Abs(tilt) > 0.01f) GUIUtility.RotateAroundPivot(tilt, new Vector2(rect.center.x, rect.yMax));
            int enemyColumn = enemy.type switch
            {
                EnemyType.Miner => 0,
                EnemyType.Chainsaw => 1,
                EnemyType.Shield => 2,
                EnemyType.Laser => 3,
                EnemyType.Drone => 4,
                _ => 5
            };
            int enemyRow = enemy.actionTime > 0 || enemy.blocked ? 2 : enemy.moving ? Mathf.FloorToInt(enemy.animationTime * 4.2f) % 2 : 0;
            if (enemy.type == EnemyType.Laser && enemyAtlas != null)
                DrawSpriteFrame(rect, enemyAtlas, LaserSpriteUv);
            else if (enemyAtlas != null)
                DrawEnemyAtlasFrame(rect, enemyColumn, enemyRow);
            else
                DrawTexture(rect, enemyTextures[enemy.type], enemy.type == EnemyType.Miner || enemy.type == EnemyType.Chainsaw || enemy.type == EnemyType.Laser);
            GUI.matrix = old;
            GUI.color = Color.white;

            if (enemy.moving && (enemy.type == EnemyType.Miner || enemy.type == EnemyType.Laser || enemy.type == EnemyType.Chainsaw))
                DrawFootstepDust(rect, enemy.animationTime, enemy.type == EnemyType.Laser ? 5.8f : 7.6f);

            if (enemy.moving && enemy.type == EnemyType.DrillBoss)
                DrawTrackMotion(rect, trackPhase, enemy.type == EnemyType.DrillBoss);

            DrawHealthBar(new Rect(rect.x + 7, rect.y - 8, rect.width - 14, enemy.type == EnemyType.DrillBoss ? 8 : 5), enemy.hp / enemy.maxHp, new Color(1f, 0.23f, 0.18f));
        }

        private void DrawTrackMotion(Rect rect, float phase, bool boss)
        {
            int count = boss ? 8 : 6;
            float y = rect.yMax - rect.height * (boss ? 0.17f : 0.13f);
            float left = rect.x + rect.width * 0.18f;
            float width = rect.width * 0.64f;
            float spacing = width / count;
            float offset = Mathf.Repeat(phase * 5f, spacing);
            DrawColor(new Rect(left, y - 2, width, 6), new Color(0.04f, 0.06f, 0.08f, 0.38f));
            for (int i = -1; i <= count; i++)
            {
                float x = left + i * spacing + offset;
                if (x < left || x > left + width) continue;
                DrawColor(new Rect(x - 4, y - 1, 8, 4), new Color(0.76f, 0.86f, 0.88f, 0.68f));
            }
        }

        private void DrawFootstepDust(Rect rect, float animationTime, float frequency)
        {
            float stride = Mathf.Sin(animationTime * frequency);
            float impact = Mathf.Clamp01((Mathf.Abs(stride) - 0.76f) / 0.24f);
            if (impact <= 0.02f) return;
            bool leftFoot = stride > 0;
            float x = rect.center.x + (leftFoot ? -rect.width * 0.14f : rect.width * 0.14f);
            float y = rect.yMax - 3;
            float radius = 7f + impact * 5f;
            DrawTintedTexture(new Rect(x - radius, y - radius * 0.45f, radius * 2, radius), radialGlowTexture, new Color(0.62f, 0.67f, 0.72f, impact * 0.24f));
        }

        private void DrawProjectiles()
        {
            foreach (ProjectileUnit projectile in projectiles)
            {
                if (projectile.sourceType == GuardianType.WindOwl)
                {
                    DrawWindCyclone(new Vector2(projectile.x, projectile.y));
                }
                else if (projectile.sourceType == GuardianType.ThunderFlower)
                {
                    Vector2 start = new(projectile.x - 18, projectile.y);
                    Vector2 middle = new(projectile.x, projectile.y - 8);
                    Vector2 end = new(projectile.x + 18, projectile.y + 3);
                    DrawLine(start, middle, 4, new Color(0.80f, 0.62f, 1f, 0.95f));
                    DrawLine(middle, end, 3, new Color(0.48f, 0.88f, 1f, 0.92f));
                }
                else
                {
                    DrawTintedTexture(new Rect(projectile.x - 12, projectile.y - 12, 24, 24), radialGlowTexture, new Color(projectile.color.r, projectile.color.g, projectile.color.b, 0.48f));
                    DrawTintedTexture(new Rect(projectile.x - 7, projectile.y - 7, 14, 14), radialGlowTexture, projectile.color);
                    if (projectile.sourceType == GuardianType.PoisonMushroom)
                        DrawTintedTexture(new Rect(projectile.x - 14, projectile.y - 15, 5, 5), radialGlowTexture, new Color(0.66f, 1f, 0.32f, 0.80f));
                }
            }
            DrawLaserBeams();
        }

        private void DrawEnergyOrbs()
        {
            foreach (EnergyOrb orb in energyOrbs)
            {
                float pulse = 1 + Mathf.Sin(Time.time * 14 + orb.progress * 9) * 0.15f;
                float radius = 18 * pulse;
                DrawTintedTexture(new Rect(orb.position.x - radius * 1.8f, orb.position.y - radius * 1.8f, radius * 3.6f, radius * 3.6f), radialGlowTexture, new Color(1f, 0.72f, 0.05f, 0.42f));
                DrawTintedTexture(new Rect(orb.position.x - radius, orb.position.y - radius, radius * 2, radius * 2), radialGlowTexture, new Color(1f, 0.82f, 0.12f, 0.94f));
                DrawTintedTexture(new Rect(orb.position.x - 7, orb.position.y - 7, 14, 14), radialGlowTexture, new Color(1f, 1f, 0.74f, 1f));
                for (int i = 0; i < 4; i++)
                {
                    float angle = Time.time * 4 + i * Mathf.PI * 0.5f;
                    Vector2 spark = orb.position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (radius + 7);
                    DrawColor(new Rect(spark.x - 2, spark.y - 2, 4, 4), new Color(1f, 0.95f, 0.45f, 0.9f));
                }
            }
        }

        private void DrawHud(bool interactive)
        {
            FittedLabel(new Rect(76, 32, 128, 35), "Energy: " + energy, centerStyle);
            FittedLabel(new Rect(835, 31, 254, 35), "Màn " + currentLevel + " · Đợt " + wave + "/3", centerStyle);
            if (interactive && ReferenceHotspot(new Rect(1115, 15, 66, 77)))
            {
                PlaySfx("ui");
                state = MatchState.Paused;
            }
            if (interactive && ReferenceHotspot(new Rect(1183, 15, 76, 77)))
            {
                gameSpeed = gameSpeed > 1 ? 1 : 2;
                PlaySfx("ui");
            }
            if (speedButtonTexture != null)
                GUI.DrawTextureWithTexCoords(new Rect(1193, 18, 68, 70), speedButtonTexture, new Rect(.052f, .09f, .878f, .85f), true);
            FittedLabel(new Rect(1206, 35, 40, 32), gameSpeed > 1 ? "×2" : "×1", modalButtonStyle);
            if (interactive && ReferenceHotspot(new Rect(1195, 104, 72, 70))) OpenSettings(MatchState.Paused);
            DrawGuardianTray(interactive);
            if (messageTimer > 0)
            {
                DrawColor(new Rect(426, 143, 430, 31), new Color(0.15f, 0.07f, 0.02f, 0.72f));
                FittedLabel(new Rect(436, 146, 410, 24), message, centerStyle);
            }
        }

        private void ShiftGuardianTray(int direction)
        {
            int next = Mathf.Clamp(guardianScrollIndex + direction, 0, cardTypes.Length - 4);
            if (next == guardianScrollIndex) return;
            guardianScrollIndex = next;
            PlaySfx("ui");
        }

        private void HandleBoardClicks()
        {
            if (state != MatchState.Playing || Event.current.type != EventType.MouseDown || Event.current.button != 0) return;
            if (!TryGetBoardCell(Event.current.mousePosition, out int row, out int col)) return;
            PlaceGuardian(row, col);
            Event.current.Use();
        }

        private void DrawOverlay()
        {
            if (state != MatchState.Victory && state != MatchState.Defeat && state != MatchState.Paused && state != MatchState.Reward) return;
            DrawColor(new Rect(0, 0, DesignWidth, DesignHeight), new Color(0.01f, 0.05f, 0.04f, 0.76f));
            if (state == MatchState.Paused)
            {
                Rect art = new(382, 109, 516, 516);
                if (pausePanel != null) GUI.DrawTexture(art, pausePanel, ScaleMode.StretchToFill, true);
                FittedLabel(new Rect(478, 188, 324, 48), "TẠM DỪNG", modalTitleStyle);
                Rect resume = new(art.x + 126, art.y + 190, 264, 55);
                Rect settings = new(art.x + 126, art.y + 278, 264, 55);
                Rect menu = new(art.x + 126, art.y + 366, 264, 55);
                FittedLabel(resume, "TIẾP TỤC", modalButtonStyle);
                FittedLabel(settings, "CÀI ĐẶT", modalButtonStyle);
                FittedLabel(menu, "VỀ MENU", modalButtonStyle);
                if (GUI.Button(resume, GUIContent.none, GUIStyle.none))
                {
                    PlaySfx("ui");
                    state = MatchState.Playing;
                }
                if (GUI.Button(settings, GUIContent.none, GUIStyle.none)) OpenSettings(MatchState.Paused);
                if (GUI.Button(menu, GUIContent.none, GUIStyle.none))
                {
                    PlaySfx("ui");
                    gameSpeed = 1f;
                    state = MatchState.MainMenu;
                }
                return;
            }

            Rect panel = new(270, 90, 740, 549);
            DrawWoodPanel(panel, false);
            Rect heading = new(430, 196, 420, 56);
            if (state == MatchState.Reward)
            {
                FittedLabel(heading, "VỆ BINH MỚI", overlayTitleStyle);
                DrawTintedTexture(new Rect(535, 284, 210, 175), radialGlowTexture, new Color(.28f, 1f, .70f, .22f));
                DrawRewardGuardian(new Rect(575, 260, 130, 150));
                FittedLabel(new Rect(440, 410, 400, 34), rewardTitle, parchmentTitleStyle);
                FittedLabel(new Rect(410, 444, 460, 28), GetRewardDescription(), parchmentBodyStyle);
                if (WoodButton(new Rect(497, 465, 286, 70), "NHẬN VỆ BINH"))
                {
                    state = MatchState.Victory;
                    PlaySfx("victory");
                }
            }
            else
            {
                bool victory = state == MatchState.Victory;
                FittedLabel(heading, victory ? "CHIẾN THẮNG!" : "THẤT BẠI", overlayTitleStyle);
                FittedLabel(new Rect(427, 338, 426, 38),
                    victory ? "Màn " + currentLevel + " đã được bảo vệ." : "Cây Linh Hồn đã gục ngã.", parchmentBodyStyle);
                if (!victory)
                    FittedLabel(new Rect(427, 385, 426, 30), "Hãy sắp xếp lại đội hình và thử lần nữa.", parchmentBodyStyle);
                bool next = victory && currentLevel < 5;
                if ((!victory || next) && WoodButton(new Rect(405, 465, 225, 70), victory ? "MÀN TIẾP" : "CHƠI LẠI"))
                {
                    if (victory) BeginLoading(currentLevel + 1);
                    else RestartGame();
                }
                if (WoodButton(new Rect(victory && !next ? 527 : 650, 465, 225, 70), "CHỌN MÀN"))
                    state = MatchState.LevelSelect;
            }
        }

        private void DrawRewardGuardian(Rect rect)
        {
            Color old = GUI.color;
            if (currentLevel == 5 && spiritTree != null)
                GUI.DrawTexture(rect, spiritTree, ScaleMode.ScaleToFit, true);
            else if (rewardGuardian == GuardianType.Vine && vineTexture != null)
                GUI.DrawTexture(rect, vineTexture, ScaleMode.ScaleToFit, true);
            else
            {
                int column = rewardGuardian switch
                {
                    GuardianType.WindOwl => 2,
                    GuardianType.SoulStone => 3,
                    GuardianType.ThunderFlower => 0,
                    _ => 0
                };
                if (rewardGuardian == GuardianType.ThunderFlower) GUI.color = new Color(0.72f, 0.58f, 1f, 1f);
                DrawAtlasFrame(rect, guardianAtlas, column, 0, 4, 3);
            }
            GUI.color = old;
        }

        private string GetRewardDescription() => currentLevel switch
        {
            1 => "Cú Gió tấn công nhanh bằng luồng gió sắc bén.",
            2 => "Đá Linh Hồn là lá chắn bền bỉ cho tuyến trước.",
            3 => "Dây Leo gây sát thương độc và kìm bước robot.",
            4 => "Hoa Sấm Sét tung đòn điện mạnh vào mục tiêu.",
            _ => "Mầm Cổ Thụ sẽ bảo vệ Elaria trong chương tiếp theo."
        };

        private void OpenSettings(MatchState returnState)
        {
            settingsReturnState = returnState;
            state = MatchState.Settings;
            PlaySfx("ui");
        }

        private void DrawSettings()
        {
            DrawColor(new Rect(0, 0, DesignWidth, DesignHeight), new Color(0.01f, 0.04f, 0.03f, 0.78f));
            Rect art = new(350, 75, 580, 580);
            if (settingsPanel != null) GUI.DrawTexture(art, settingsPanel, ScaleMode.StretchToFill, true);
            FittedLabel(new Rect(470, 156, 340, 56), "CÀI ĐẶT", modalTitleStyle);
            Rect musicButton = new(art.x + art.width * .25f, art.y + art.height * .40f, art.width * .22f, art.height * .22f);
            Rect soundButton = new(art.x + art.width * .53f, musicButton.y, musicButton.width, musicButton.height);
            DrawAudioControlIcon(musicButton, true, musicEnabled);
            DrawAudioControlIcon(soundButton, false, sfxEnabled);
            if (GUI.Button(musicButton, new GUIContent("", "Nhạc nền"), GUIStyle.none))
            {
                musicEnabled = !musicEnabled;
                ApplyAudioSettings();
                PlaySfx("ui");
            }
            if (GUI.Button(soundButton, new GUIContent("", "Hiệu ứng âm thanh"), GUIStyle.none))
            {
                sfxEnabled = !sfxEnabled;
                ApplyAudioSettings();
                PlaySfx("ui");
            }
            Rect back = new(485, 525, 310, 62);
            FittedLabel(back, "QUAY LẠI", modalButtonStyle);
            if (GUI.Button(back, GUIContent.none, GUIStyle.none))
            {
                state = settingsReturnState;
                PlaySfx("ui");
            }
        }

        private void DrawAudioControlIcon(Rect rect, bool music, bool enabled)
        {
            DrawSimpleAudioSymbol(rect, music, enabled);
        }

        private void EnsureStyles()
        {
            if (titleStyle != null) return;
            titleStyle = new GUIStyle(GUI.skin.label) { font = titleFont, fontSize = 31, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.92f, 1f, 0.85f) } };
            hudStyle = new GUIStyle(GUI.skin.label) { font = uiBoldFont, fontSize = 19, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
            smallStyle = new GUIStyle(GUI.skin.label) { font = bodyFont, fontSize = 13, fontStyle = FontStyle.Bold, wordWrap = true, normal = { textColor = Color.white } };
            tinyStyle = new GUIStyle(GUI.skin.label) { font = uiBoldFont, fontSize = 11, fontStyle = FontStyle.Bold, wordWrap = true, normal = { textColor = new Color(1f, 0.96f, 0.78f) } };
            tinyCenterStyle = new GUIStyle(tinyStyle) { alignment = TextAnchor.MiddleCenter, wordWrap = false };
            centerStyle = new GUIStyle(GUI.skin.label) { font = uiBoldFont, fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false, normal = { textColor = Color.white } };
            overlayTitleStyle = new GUIStyle(centerStyle) { font = titleFont, fontSize = 34 };
            modalTitleStyle = new GUIStyle(centerStyle) { font = titleFont, fontSize = 28, clipping = TextClipping.Clip };
            modalButtonStyle = new GUIStyle(centerStyle) { font = uiBoldFont, fontSize = 16, clipping = TextClipping.Clip };
            parchmentBodyStyle = new GUIStyle(centerStyle) { font = bodyFont, fontStyle = FontStyle.Normal, fontSize = 17, normal = { textColor = new Color(.25f, .12f, .035f) } };
            parchmentTitleStyle = new GUIStyle(modalTitleStyle) { normal = { textColor = new Color(.25f, .12f, .035f) } };
            levelTitleStyle = new GUIStyle(centerStyle) { font = titleFont, fontSize = 21, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip };
            menuBodyStyle = new GUIStyle(GUI.skin.label) { font = bodyFont, fontSize = 17, wordWrap = true, normal = { textColor = new Color(0.88f, 0.95f, 0.86f) } };
            logoStyle = new GUIStyle(centerStyle) { fontSize = 58, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.62f, 0.94f, 0.22f) } };
            logoShadowStyle = new GUIStyle(logoStyle) { normal = { textColor = new Color(0.02f, 0.12f, 0.04f, 0.95f) } };
            loadingTitleStyle = new GUIStyle(centerStyle) { font = titleFont, fontSize = 26, fontStyle = FontStyle.Bold, wordWrap = false };
            mapTitleStyle = new GUIStyle(centerStyle) { font = titleFont, fontSize = 14, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.20f, 0.10f, 0.035f) } };
            mapBodyStyle = new GUIStyle(menuBodyStyle) { font = bodyFont, fontSize = 13, fontStyle = FontStyle.Normal, wordWrap = true, clipping = TextClipping.Clip, normal = { textColor = new Color(0.20f, 0.10f, 0.035f) } };
            mapMetaStyle = new GUIStyle(mapBodyStyle) { font = uiBoldFont, fontSize = 12, fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Clip };
            rewardNameStyle = new GUIStyle(centerStyle) { font = titleFont, fontSize = 23, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.68f, 1f, 0.80f) } };
            buttonStyle = new GUIStyle(GUI.skin.button) { font = uiBoldFont, fontSize = 14, fontStyle = FontStyle.Bold, normal = { textColor = Color.white }, hover = { textColor = Color.white }, active = { textColor = Color.white } };
        }

        private void DrawHealthBar(Rect rect, float ratio, Color fill)
        {
            DrawColor(rect, new Color(0.07f, 0.10f, 0.09f, 0.9f));
            DrawColor(new Rect(rect.x + 1, rect.y + 1, (rect.width - 2) * Mathf.Clamp01(ratio), rect.height - 2), fill);
        }

        private void DrawColor(Rect rect, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, whiteTexture);
            GUI.color = old;
        }

        private void DrawTintedTexture(Rect rect, Texture2D texture, Color color)
        {
            if (texture == null) return;
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, texture);
            GUI.color = old;
        }

        private void DrawAtlasFrame(Rect rect, Texture2D atlas, int column, int rowFromTop, int columns, int rows)
        {
            if (atlas == null) return;
            float width = 1f / columns;
            float height = 1f / rows;
            float y = 1f - (rowFromTop + 1) * height;
            DrawSpriteFrame(rect, atlas, new Rect(column * width, y, width, height));
        }

        private void DrawEnemyAtlasFrame(Rect rect, int column, int rowFromTop)
        {
            if (enemyAtlas == null) return;
            float[] xMin = { 0.00f, 0.16f, 0.33f, 0.47f, 0.60f, 0.75f };
            float[] xMax = { 0.16f, 0.33f, 0.47f, 0.60f, 0.76f, 1.00f };
            float[] yMin = { 0.61f, 0.30f, 0.00f };
            float[] yMax = { 1.00f, 0.61f, 0.31f };
            DrawSpriteFrame(rect, enemyAtlas,
                new Rect(xMin[column], yMin[rowFromTop], xMax[column] - xMin[column], yMax[rowFromTop] - yMin[rowFromTop]));
        }

        private void DrawWoodPanel(Rect rect, bool selected)
        {
            if (dialogPanel != null) GUI.DrawTexture(rect, dialogPanel, ScaleMode.ScaleToFit, true);
        }

        private bool WoodButton(Rect rect, string label)
        {
            bool hover = rect.Contains(Event.current.mousePosition);
            Color old = GUI.color;
            GUI.color = hover ? new Color(1f, 1f, .90f) : Color.white;
            if (woodButtonTexture != null) GUI.DrawTexture(rect, woodButtonTexture, ScaleMode.ScaleToFit, true);
            GUI.color = old;
            FittedLabel(new Rect(rect.x + rect.width * .19f, rect.y + rect.height * .28f, rect.width * .62f, rect.height * .44f), label, centerStyle);
            bool clicked = GUI.Button(rect, GUIContent.none, GUIStyle.none);
            if (clicked) PlaySfx("ui");
            return clicked;
        }

        private bool ReferenceHotspot(Rect rect, bool enabled = true)
        {
            bool hover = enabled && rect.Contains(Event.current.mousePosition);
            if (hover)
            {
                float pulse = 0.18f + (Mathf.Sin(Time.time * 5f) + 1f) * 0.055f;
                DrawTintedTexture(new Rect(rect.x - 16, rect.y - 14, rect.width + 32, rect.height + 28), radialGlowTexture,
                    new Color(0.48f, 1f, 0.25f, pulse));
            }
            return enabled && GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        private void DrawReferenceEffects(bool loading)
        {
            float treePulse = 0.08f + (Mathf.Sin(Time.time * 1.8f) + 1f) * 0.035f;
            DrawTintedTexture(new Rect(690, 120, 350, 420), radialGlowTexture, new Color(1f, 0.90f, 0.42f, treePulse));
            int count = loading ? 22 : 14;
            for (int i = 0; i < count; i++)
            {
                float x = 90 + (i * 83 % 1080) + Mathf.Sin(Time.time * (0.42f + i % 4 * 0.08f) + i) * 13f;
                float y = 145 + (i * 67 % 455) - Mathf.Repeat(Time.time * (5f + i % 3) + i * 17f, 34f);
                float size = 3.5f + (i % 3) * 1.4f + Mathf.Sin(Time.time * 3f + i) * 0.8f;
                Color color = i % 4 == 0
                    ? new Color(0.35f, 1f, 0.90f, 0.66f)
                    : new Color(1f, 0.94f, 0.42f, 0.64f);
                DrawTintedTexture(new Rect(x - size, y - size, size * 2, size * 2), radialGlowTexture, color);
            }
        }

        private static Rect ScaleRectFromBottom(Rect rect, float scaleX, float scaleY)
        {
            float width = rect.width * scaleX;
            float height = rect.height * scaleY;
            return new Rect(rect.center.x - width * 0.5f, rect.yMax - height, width, height);
        }

        private static Texture2D CreateRadialGlowTexture(int size)
        {
            Texture2D texture = new(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];
            Vector2 center = new((size - 1) * 0.5f, (size - 1) * 0.5f);
            float radius = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center) / radius;
                float alpha = Mathf.Pow(Mathf.Clamp01(1 - distance), 1.7f);
                pixels[y * size + x] = new Color(1, 1, 1, alpha);
            }
            texture.SetPixels(pixels);
            texture.Apply();
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            return texture;
        }

        private static Texture2D CreateRedSlashTexture(int size)
        {
            Texture2D texture = new(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];
            float outer = Mathf.Max(5f, size * 0.065f);
            float inner = outer * 0.52f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float distance = Mathf.Abs(x - y);
                if (distance <= inner)
                    pixels[y * size + x] = new Color(1f, 0.16f, 0.10f, 0.98f);
                else if (distance <= outer)
                    pixels[y * size + x] = new Color(0.34f, 0.015f, 0.01f, 0.96f);
                else
                    pixels[y * size + x] = Color.clear;
            }
            texture.SetPixels(pixels);
            texture.Apply();
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            return texture;
        }

        private void DrawBorder(Rect rect, float width, Color color)
        {
            DrawColor(new Rect(rect.x, rect.y, rect.width, width), color);
            DrawColor(new Rect(rect.x, rect.yMax - width, rect.width, width), color);
            DrawColor(new Rect(rect.x, rect.y, width, rect.height), color);
            DrawColor(new Rect(rect.xMax - width, rect.y, width, rect.height), color);
        }

        private void DrawTexture(Rect rect, Texture2D texture, bool flipHorizontal)
        {
            if (texture == null) return;
            if (!flipHorizontal)
            {
                GUI.DrawTexture(rect, texture, ScaleMode.ScaleToFit, true);
                return;
            }
            Matrix4x4 old = GUI.matrix;
            GUIUtility.ScaleAroundPivot(new Vector2(-1, 1), rect.center);
            GUI.DrawTexture(rect, texture, ScaleMode.ScaleToFit, true);
            GUI.matrix = old;
        }

        private void DrawLine(Vector2 from, Vector2 to, float width, Color color)
        {
            Matrix4x4 old = GUI.matrix;
            Color oldColor = GUI.color;
            GUI.color = color;
            float angle = Mathf.Atan2(to.y - from.y, to.x - from.x) * Mathf.Rad2Deg;
            // Compose in design coordinates before the screen's scale/letterbox transform.
            GUI.matrix = old * Matrix4x4.TRS(new Vector3(from.x, from.y, 0),
                Quaternion.Euler(0, 0, angle), Vector3.one);
            GUI.DrawTexture(new Rect(0, -width * .5f, Vector2.Distance(from, to), width), whiteTexture);
            GUI.matrix = old;
            GUI.color = oldColor;
        }

        private void DrawRotatingMarker(Vector2 center, float radius, float angle, Color color)
        {
            for (int i = 0; i < 4; i++)
            {
                float a = (angle + i * 90) * Mathf.Deg2Rad;
                Vector2 end = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
                DrawLine(center, end, 3, color);
            }
        }
    }
}
