using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ForestGuardians
{
    public sealed class ForestGameController : MonoBehaviour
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
        private readonly GuardianUnit[,] grid = new GuardianUnit[Rows, Columns];

        private readonly Rect[,] tileRects = new Rect[Rows, Columns];
        private readonly Rect[] cardRects = new Rect[4];
        private readonly GuardianType[] cardTypes = { GuardianType.EnergyFlower, GuardianType.PoisonMushroom, GuardianType.WindOwl, GuardianType.SoulStone };
        private readonly string[] guardianNames = { "Hoa Năng Lượng", "Nấm Độc", "Cú Gió", "Đá Linh Hồn" };
        private readonly int[] guardianCosts = { 50, 75, 100, 75 };

        private Texture2D background;
        private Texture2D titleScreen;
        private Texture2D spiritTree;
        private readonly Dictionary<GuardianType, Texture2D> guardianTextures = new();
        private readonly Dictionary<EnemyType, Texture2D> enemyTextures = new();
        private Texture2D whiteTexture;
        private Texture2D radialGlowTexture;
        private GUIStyle titleStyle;
        private GUIStyle hudStyle;
        private GUIStyle smallStyle;
        private GUIStyle centerStyle;
        private GUIStyle buttonStyle;
        private GUIStyle overlayTitleStyle;
        private GUIStyle levelTitleStyle;
        private GUIStyle menuBodyStyle;
        private GUIStyle logoStyle;
        private GUIStyle logoShadowStyle;

        private MatchState state = MatchState.MainMenu;
        private GuardianType selectedGuardian = GuardianType.EnergyFlower;
        private int energy = 100;
        private int treeLives = 5;
        private int currentLevel = 1;
        private int highestUnlocked = 1;
        private int wave;
        private float waveTime;
        private float nextWaveTimer;
        private float gameSpeed = 1f;
        private float messageTimer;
        private string message = "Chọn một Vệ Binh rồi đặt lên thảm cỏ";
        private float treeHitFlash;
        private float hudEnergyPulse;
        private float laserFlash;
        private Vector2 laserFrom;
        private Vector2 laserTo;
        private System.Random random;

        private readonly Rect boardRect = new(205, 148, 890, 445);
        private readonly Rect treeRect = new(-174, 72, 458, 548);
        private readonly Rect topBarRect = new(0, 0, 1280, 112);
        private readonly Rect bottomBarRect = new(0, 610, 1280, 110);

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            random = new System.Random(2026);
            highestUnlocked = Mathf.Clamp(PlayerPrefs.GetInt("HighestUnlockedLevel", 1), 1, 3);
            LoadArt();
            BuildLayout();
            string[] arguments = Environment.GetCommandLineArgs();
            if (Array.Exists(arguments, argument => argument == "-captureLevelSelect"))
                state = MatchState.LevelSelect;
            else if (Array.Exists(arguments, argument => argument == "-captureGameplay"))
                StartLevel(1);
            if (Array.Exists(arguments, argument => argument.StartsWith("-capture")))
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

        private void LoadArt()
        {
            background = Resources.Load<Texture2D>("Art/forest-battlefield");
            titleScreen = Resources.Load<Texture2D>("Art/title-screen-v2");
            spiritTree = Resources.Load<Texture2D>("Art/spirit-tree");
            guardianTextures[GuardianType.EnergyFlower] = Resources.Load<Texture2D>("Art/guardians/energy-flower");
            guardianTextures[GuardianType.PoisonMushroom] = Resources.Load<Texture2D>("Art/guardians/poison-mushroom");
            guardianTextures[GuardianType.SoulStone] = Resources.Load<Texture2D>("Art/guardians/soul-stone");
            guardianTextures[GuardianType.WindOwl] = Resources.Load<Texture2D>("Art/guardians/wind-owl");
            enemyTextures[EnemyType.Miner] = Resources.Load<Texture2D>("Art/enemies/miner-robot");
            enemyTextures[EnemyType.Chainsaw] = Resources.Load<Texture2D>("Art/enemies/chainsaw-robot");
            enemyTextures[EnemyType.Shield] = Resources.Load<Texture2D>("Art/enemies/shield-robot");
            enemyTextures[EnemyType.Laser] = Resources.Load<Texture2D>("Art/enemies/laser-robot");
            enemyTextures[EnemyType.DrillBoss] = Resources.Load<Texture2D>("Art/enemies/drill-boss");
            enemyTextures[EnemyType.Drone] = Resources.Load<Texture2D>("Art/enemies/drone");
            whiteTexture = Texture2D.whiteTexture;
            radialGlowTexture = CreateRadialGlowTexture(64);
        }

        private void BuildLayout()
        {
            float cellW = boardRect.width / Columns;
            float cellH = boardRect.height / Rows;
            for (int row = 0; row < Rows; row++)
            for (int col = 0; col < Columns; col++)
                tileRects[row, col] = new Rect(boardRect.x + col * cellW, boardRect.y + row * cellH, cellW, cellH);

            for (int i = 0; i < cardRects.Length; i++)
                cardRects[i] = new Rect(246 + i * 178, 620, 166, 90);
        }

        private void Update()
        {
            if (state != MatchState.Playing) return;
            float dt = Time.deltaTime * gameSpeed;
            waveTime += dt;
            messageTimer = Mathf.Max(0, messageTimer - dt);
            treeHitFlash = Mathf.Max(0, treeHitFlash - dt);
            laserFlash = Mathf.Max(0, laserFlash - dt);
            hudEnergyPulse = Mathf.Max(0, hudEnergyPulse - dt);

            SpawnScheduledEnemies();
            UpdateGuardians(dt);
            UpdateEnemies(dt);
            UpdateProjectiles(dt);
            UpdateEnergyOrbs(dt);
            CleanupUnits();
            CheckWaveState(dt);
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
                unit.cooldown -= dt;

                if (unit.type == GuardianType.EnergyFlower && unit.cooldown <= 0)
                {
                    energyOrbs.Add(new EnergyOrb
                    {
                        start = new Vector2(unit.rect.center.x, unit.rect.y + 12),
                        position = new Vector2(unit.rect.center.x, unit.rect.y + 12),
                        end = new Vector2(635, 35),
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

                float damage = unit.type == GuardianType.WindOwl ? 34f : 18f;
                float interval = unit.type == GuardianType.WindOwl ? 0.85f : 1.55f;
                projectiles.Add(new ProjectileUnit
                {
                    row = unit.row,
                    x = unit.rect.xMax - 6,
                    y = unit.rect.center.y,
                    speed = unit.type == GuardianType.WindOwl ? 470f : 350f,
                    damage = damage,
                    poisonDamage = unit.type == GuardianType.PoisonMushroom ? 16f : 0f,
                    color = unit.type == GuardianType.WindOwl ? new Color(0.55f, 0.92f, 1f) : new Color(0.45f, 0.92f, 0.25f),
                    target = target
                });
                unit.cooldown = interval;
                unit.flashTime = 0.18f;
            }
        }

        private void UpdateEnemies(float dt)
        {
            foreach (EnemyUnit enemy in enemies)
            {
                enemy.animationTime += dt;
                enemy.hitFlash = Mathf.Max(0, enemy.hitFlash - dt);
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
                    enemy.attackTimer = 0.35f;
                }

                GuardianUnit blocker = FindBlocker(enemy);
                if (blocker != null)
                {
                    if (enemy.attackTimer <= 0)
                    {
                        blocker.hp -= enemy.damage;
                        blocker.flashTime = 0.25f;
                        enemy.attackTimer = enemy.type == EnemyType.Chainsaw ? 0.72f : 1f;
                    }
                }
                else if (enemy.attackTimer <= 0)
                {
                    enemy.x -= enemy.speed * dt;
                }

                UpdateEnemyRect(enemy);
                if (enemy.x < treeRect.xMax - 10)
                {
                    enemy.hp = 0;
                    DamageTree();
                }
            }
        }

        private void FireLaser(EnemyUnit laser)
        {
            GuardianUnit target = null;
            float bestX = float.MinValue;
            foreach (GuardianUnit guardian in guardians)
            {
                if (guardian.row != laser.row || guardian.rect.center.x >= laser.x) continue;
                if (guardian.rect.center.x > bestX)
                {
                    bestX = guardian.rect.center.x;
                    target = guardian;
                }
            }

            laserFrom = new Vector2(laser.x - 40, RowCenter(laser.row));
            if (target != null)
            {
                target.hp -= 42f;
                target.flashTime = 0.4f;
                laserTo = new Vector2(target.rect.center.x, target.rect.center.y);
                ShowMessage("Robot Laser bắn Vệ Binh cùng hàng");
            }
            else
            {
                laserTo = new Vector2(treeRect.center.x, treeRect.center.y);
                DamageTree();
                ShowMessage("Không có Vệ Binh cùng hàng: laser đánh Cây Linh Hồn");
            }
            laserFlash = 0.22f;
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
            if (spawnOrders.Count > 0 || enemies.Count > 0) return;
            if (wave >= 3)
            {
                if (currentLevel < 3)
                {
                    highestUnlocked = Mathf.Max(highestUnlocked, currentLevel + 1);
                    PlayerPrefs.SetInt("HighestUnlockedLevel", highestUnlocked);
                    PlayerPrefs.Save();
                }
                state = MatchState.Victory;
                return;
            }
            nextWaveTimer += dt;
            if (nextWaveTimer >= 2.5f) StartWave(wave + 1);
        }

        private void StartWave(int number)
        {
            wave = number;
            waveTime = 0;
            nextWaveTimer = 0;
            spawnOrders.Clear();
            BuildWave(number);
            state = MatchState.Playing;
            ShowMessage(number == 5 ? "ĐỢT CUỐI: BOSS MŨI KHOAN XUẤT HIỆN" : "Đợt " + number + " bắt đầu");
        }

        private void BuildWave(int number)
        {
            EnemyType[] pool = currentLevel switch
            {
                1 => new[] { EnemyType.Miner, EnemyType.Chainsaw },
                2 => new[] { EnemyType.Miner, EnemyType.Chainsaw, EnemyType.Shield },
                _ => new[] { EnemyType.Miner, EnemyType.Chainsaw, EnemyType.Shield, EnemyType.Laser, EnemyType.Drone }
            };
            int count = currentLevel switch
            {
                1 => 2 + number,
                2 => 3 + number * 2,
                _ => 5 + number * 3
            };
            for (int i = 0; i < count; i++)
            {
                EnemyType type = pool[random.Next(0, pool.Length)];
                spawnOrders.Add(new SpawnOrder(1.2f + i * Mathf.Max(1.35f, 2.8f - currentLevel * 0.35f), random.Next(0, Rows), type));
            }
            if (currentLevel == 3 && number == 3)
                spawnOrders.Add(new SpawnOrder(2.5f + count * 1.9f, 2, EnemyType.DrillBoss));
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
            EnemyUnit enemy = new()
            {
                type = type,
                row = row,
                x = 1190,
                hp = stats.hp,
                maxHp = stats.hp,
                speed = stats.speed,
                damage = stats.damage,
                skillTimer = type == EnemyType.Laser ? 1.5f : type == EnemyType.DrillBoss ? 6f : 99f
            };
            UpdateEnemyRect(enemy);
            enemies.Add(enemy);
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
                if (guardian.row != enemy.row) continue;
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
                if (enemy.row != row || enemy.burrowed || enemy.x <= originX || enemy.x >= bestX) continue;
                best = enemy;
                bestX = enemy.x;
            }
            return best;
        }

        private void PlaceGuardian(int row, int col)
        {
            if (grid[row, col] != null) return;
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
                rect = new Rect(cell.x + 7, cell.y + 3, cell.width - 14, cell.height - 10)
            };
            energy -= cost;
            grid[row, col] = guardian;
            guardians.Add(guardian);
        }

        private void DamageTree()
        {
            if (state != MatchState.Playing) return;
            treeLives--;
            treeHitFlash = 0.45f;
            if (treeLives <= 0)
            {
                treeLives = 0;
                state = MatchState.Defeat;
            }
        }

        private void StartLevel(int level)
        {
            currentLevel = Mathf.Clamp(level, 1, 3);
            guardians.Clear();
            enemies.Clear();
            projectiles.Clear();
            energyOrbs.Clear();
            spawnOrders.Clear();
            Array.Clear(grid, 0, grid.Length);
            energy = currentLevel == 1 ? 100 : currentLevel == 2 ? 90 : 80;
            treeLives = 5;
            wave = 0;
            gameSpeed = 1f;
            selectedGuardian = GuardianType.EnergyFlower;
            StartWave(1);
        }

        private void RestartGame() => StartLevel(currentLevel);

        private bool IsGuardianUnlocked(GuardianType type)
        {
            if (type == GuardianType.EnergyFlower || type == GuardianType.PoisonMushroom) return true;
            if (type == GuardianType.WindOwl) return currentLevel >= 2;
            return currentLevel >= 3;
        }

        private void ShowMessage(string value)
        {
            message = value;
            messageTimer = 2.2f;
        }

        private float RowCenter(int row) => boardRect.y + (row + 0.5f) * boardRect.height / Rows;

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
            else if (state == MatchState.LevelSelect)
            {
                DrawLevelSelect();
            }
            else
            {
                DrawBoard();
                DrawTree();
                DrawUnits();
                DrawProjectiles();
                DrawEnergyOrbs();
                DrawHud();
                HandleBoardClicks();
                DrawOverlay();
            }

            GUI.matrix = previous;
        }

        private void DrawBackground()
        {
            if (background != null) GUI.DrawTexture(new Rect(0, 0, DesignWidth, DesignHeight), background, ScaleMode.ScaleAndCrop);
            DrawColor(new Rect(0, 0, DesignWidth, DesignHeight), new Color(0.02f, 0.10f, 0.08f, 0.2f));
            DrawColor(topBarRect, new Color(0.025f, 0.12f, 0.10f, 0.94f));
            DrawColor(bottomBarRect, new Color(0.025f, 0.11f, 0.09f, 0.97f));
        }

        private void DrawBoard()
        {
            DrawColor(new Rect(boardRect.x - 12, boardRect.y - 12, boardRect.width + 24, boardRect.height + 24), new Color(0.04f, 0.18f, 0.10f, 0.94f));
            DrawColor(new Rect(boardRect.x - 7, boardRect.y - 7, boardRect.width + 14, boardRect.height + 14), new Color(0.50f, 0.69f, 0.22f, 0.62f));
            DrawColor(boardRect, new Color(0.26f, 0.53f, 0.14f, 0.94f));
            Vector2 pointer = Event.current.mousePosition;
            for (int row = 0; row < Rows; row++)
            for (int col = 0; col < Columns; col++)
            {
                Rect tile = tileRects[row, col];
                bool hovered = tile.Contains(pointer) && state == MatchState.Playing;
                Color tint = (row + col) % 2 == 0 ? new Color(0.42f, 0.66f, 0.20f, 0.12f) : new Color(0.05f, 0.24f, 0.08f, 0.10f);
                DrawColor(new Rect(tile.x + 2, tile.y + 2, tile.width - 3, tile.height - 3), tint);
                if (col > 0) DrawColor(new Rect(tile.x, tile.y + 5, 2, tile.height - 10), new Color(0.09f, 0.30f, 0.09f, 0.42f));
                if (row > 0) DrawColor(new Rect(tile.x + 5, tile.y, tile.width - 10, 2), new Color(0.09f, 0.30f, 0.09f, 0.42f));
                DrawColor(new Rect(tile.x + 8, tile.y + 7, tile.width - 16, 2), new Color(0.79f, 0.96f, 0.42f, 0.13f));
                for (int blade = 0; blade < 4; blade++)
                {
                    float bx = tile.x + 13 + blade * 20 + ((row * 7 + col * 11) % 8);
                    DrawLine(new Vector2(bx, tile.yMax - 6), new Vector2(bx + (blade % 2 == 0 ? -3 : 3), tile.yMax - 15 - blade % 3 * 2), 1.5f, new Color(0.69f, 0.92f, 0.30f, 0.42f));
                }
                if (hovered && grid[row, col] == null)
                {
                    DrawColor(new Rect(tile.x + 3, tile.y + 3, tile.width - 6, tile.height - 6), new Color(1f, 0.91f, 0.28f, 0.18f));
                    DrawBorder(new Rect(tile.x + 3, tile.y + 3, tile.width - 6, tile.height - 6), 2, new Color(1f, 0.91f, 0.35f, 0.86f));
                }
            }
        }

        private void DrawMainMenu()
        {
            if (titleScreen != null) GUI.DrawTexture(new Rect(0, 0, DesignWidth, DesignHeight), titleScreen, ScaleMode.ScaleAndCrop, true);
            DrawColor(new Rect(0, 0, DesignWidth, 158), new Color(0.01f, 0.07f, 0.045f, 0.68f));
            DrawColor(new Rect(0, 576, DesignWidth, 144), new Color(0.01f, 0.07f, 0.045f, 0.70f));
            GUI.Label(new Rect(244, 24, 800, 78), "FOREST GUARDIANS", logoShadowStyle);
            GUI.Label(new Rect(238, 18, 800, 78), "FOREST GUARDIANS", logoStyle);
            GUI.Label(new Rect(390, 100, 500, 34), "VỆ BINH RỪNG XANH", centerStyle);
            if (GUI.Button(new Rect(486, 615, 308, 62), "BẮT ĐẦU CHIẾN DỊCH", buttonStyle)) state = MatchState.LevelSelect;
            GUI.Label(new Rect(15, 685, 300, 22), "Elaria Studio  •  Unity 2D", smallStyle);
        }

        private void DrawLevelSelect()
        {
            DrawColor(new Rect(0, 0, DesignWidth, DesignHeight), new Color(0.015f, 0.08f, 0.06f, 0.73f));
            GUI.Label(new Rect(54, 35, 600, 54), "CHỌN KHU VỰC", overlayTitleStyle);
            GUI.Label(new Rect(60, 91, 680, 30), "Mỗi chiến thắng mở khóa một Vệ Binh mới", hudStyle);
            string[] names = { "BÌA RỪNG", "ĐẦM SƯƠNG", "TRÁI TIM ELARIA" };
            string[] details = { "Hoa + Nấm  •  2 loại robot  •  Dễ", "Mở Cú Gió  •  3 loại robot  •  Vừa", "Mở Đá Linh Hồn  •  Toàn bộ robot  •  Khó" };
            Color[] colors = { new(0.18f, 0.48f, 0.20f, 0.94f), new(0.10f, 0.32f, 0.32f, 0.94f), new(0.32f, 0.22f, 0.13f, 0.94f) };
            for (int i = 0; i < 3; i++)
            {
                int level = i + 1;
                bool unlocked = level <= highestUnlocked;
                Rect panel = new(58 + i * 406, 158, 370, 420);
                DrawColor(panel, unlocked ? colors[i] : new Color(0.08f, 0.11f, 0.10f, 0.96f));
                DrawBorder(panel, 3, unlocked ? new Color(0.68f, 0.86f, 0.39f, 0.7f) : new Color(0.35f, 0.39f, 0.37f, 0.6f));
                GUI.Label(new Rect(panel.x + 22, panel.y + 22, 326, 26), "MÀN " + level, hudStyle);
                GUI.Label(new Rect(panel.x + 22, panel.y + 58, 326, 55), names[i], levelTitleStyle);
                GUI.Label(new Rect(panel.x + 22, panel.y + 126, 326, 62), details[i], menuBodyStyle);
                EnemyType previewType = i == 0 ? EnemyType.Miner : i == 1 ? EnemyType.Shield : EnemyType.DrillBoss;
                GUI.color = unlocked ? Color.white : new Color(0.25f, 0.29f, 0.27f);
                GUI.DrawTexture(new Rect(panel.x + 77, panel.y + 190, 216, 145), enemyTextures[previewType], ScaleMode.ScaleToFit, true);
                GUI.color = Color.white;
                if (unlocked)
                {
                    if (GUI.Button(new Rect(panel.x + 72, panel.y + 346, 226, 50), "VÀO MÀN", buttonStyle)) StartLevel(level);
                }
                else
                {
                    GUI.Label(new Rect(panel.x + 72, panel.y + 348, 226, 48), "CHƯA MỞ KHÓA", centerStyle);
                }
            }
            if (GUI.Button(new Rect(58, 618, 150, 44), "QUAY LẠI", buttonStyle)) state = MatchState.MainMenu;
        }

        private void DrawTree()
        {
            float sway = Mathf.Sin(Time.time * 1.25f) * 1.7f;
            Matrix4x4 old = GUI.matrix;
            GUIUtility.RotateAroundPivot(sway, new Vector2(treeRect.center.x, treeRect.yMax));
            GUI.color = treeHitFlash > 0 ? new Color(1f, 0.45f, 0.45f) : Color.white;
            if (spiritTree != null) GUI.DrawTexture(treeRect, spiritTree, ScaleMode.ScaleToFit, true);
            GUI.color = Color.white;
            GUI.matrix = old;

            DrawColor(new Rect(18, 500, 178, 72), new Color(0.015f, 0.10f, 0.07f, 0.82f));
            GUI.Label(new Rect(21, 505, 172, 24), "CÂY LINH HỒN", centerStyle);
            for (int i = 0; i < 5; i++)
            {
                Color heart = i < treeLives ? new Color(0.35f, 1f, 0.68f) : new Color(0.18f, 0.22f, 0.20f);
                GUI.color = heart;
                GUI.Label(new Rect(39 + i * 29, 536, 27, 27), "♥", titleStyle);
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
            float sway = Mathf.Sin(unit.animationTime * 2.2f + unit.column) * 2.2f;
            float kick = unit.flashTime > 0 && unit.type != GuardianType.EnergyFlower ? 7f : 0;
            rect.x += kick;
            Matrix4x4 old = GUI.matrix;
            GUIUtility.RotateAroundPivot(sway, new Vector2(rect.center.x, rect.yMax));
            if (unit.type == GuardianType.EnergyFlower && unit.flashTime > 0)
            {
                float pulse = 12 + Mathf.Sin(Time.time * 18) * 5;
                DrawTintedTexture(new Rect(rect.x - pulse, rect.y - pulse, rect.width + pulse * 2, rect.height + pulse * 2), radialGlowTexture, new Color(1f, 0.86f, 0.16f, 0.48f));
            }
            GUI.color = unit.flashTime > 0 && unit.type != GuardianType.EnergyFlower ? new Color(1f, 0.65f, 0.65f) : Color.white;
            GUI.DrawTexture(rect, guardianTextures[unit.type], ScaleMode.ScaleToFit, true);
            GUI.color = Color.white;
            GUI.matrix = old;
            DrawHealthBar(new Rect(unit.rect.x + 8, unit.rect.yMax - 5, unit.rect.width - 16, 5), unit.hp / unit.maxHp, new Color(0.25f, 0.95f, 0.45f));
        }

        private void DrawEnemy(EnemyUnit enemy)
        {
            Rect rect = enemy.rect;
            float step = Mathf.Abs(Mathf.Sin(enemy.animationTime * (enemy.type == EnemyType.DrillBoss ? 4f : 7f))) * 4f;
            rect.y -= step;
            if (enemy.burrowed)
            {
                rect.y += 58;
                GUI.color = new Color(1, 1, 1, 0.28f);
            }
            else GUI.color = enemy.hitFlash > 0 ? new Color(1f, 0.55f, 0.55f) : Color.white;

            Texture2D texture = enemyTextures[enemy.type];
            bool flip = enemy.type == EnemyType.Miner || enemy.type == EnemyType.Chainsaw || enemy.type == EnemyType.Laser;
            DrawTexture(rect, texture, flip);
            GUI.color = Color.white;

            if (enemy.type == EnemyType.Chainsaw)
            {
                float spin = enemy.animationTime * 390f;
                DrawRotatingMarker(new Vector2(rect.x + 20, rect.center.y + 12), 19, spin, new Color(1f, 0.3f, 0.18f));
            }
            if (enemy.type == EnemyType.DrillBoss)
            {
                float spin = enemy.animationTime * 520f;
                DrawRotatingMarker(new Vector2(rect.x + 30, rect.center.y + 5), 27, spin, new Color(1f, 0.28f, 0.16f));
            }
            DrawHealthBar(new Rect(rect.x + 7, rect.y - 8, rect.width - 14, enemy.type == EnemyType.DrillBoss ? 8 : 5), enemy.hp / enemy.maxHp, new Color(1f, 0.23f, 0.18f));
        }

        private void DrawProjectiles()
        {
            foreach (ProjectileUnit projectile in projectiles)
            {
                GUI.color = projectile.color;
                GUI.DrawTexture(new Rect(projectile.x - 9, projectile.y - 6, 22, 12), whiteTexture);
                GUI.color = Color.white;
            }
            if (laserFlash > 0)
            {
                float alpha = laserFlash / 0.22f;
                DrawLine(laserFrom, laserTo, 9, new Color(1f, 0.08f, 0.04f, alpha));
                DrawLine(laserFrom, laserTo, 3, new Color(1f, 0.9f, 0.7f, alpha));
            }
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

        private void DrawHud()
        {
            GUI.Label(new Rect(26, 14, 450, 48), "FOREST GUARDIANS", titleStyle);
            GUI.Label(new Rect(29, 61, 420, 28), "Bảo vệ Trái Tim Rừng Elaria", hudStyle);
            float pulse = hudEnergyPulse > 0 ? 1 + Mathf.Sin(Time.time * 30) * 0.06f : 1;
            Rect energyRect = new(516 - (pulse - 1) * 110, 13 - (pulse - 1) * 20, 250 * pulse, 44 * pulse);
            DrawColor(energyRect, new Color(0.42f, 0.30f, 0.03f, 0.78f));
            GUI.Label(new Rect(532, 19, 235, 34), "☀  " + energy + " NĂNG LƯỢNG", hudStyle);
            GUI.Label(new Rect(793, 15, 185, 42), "MÀN " + currentLevel + "  •  ĐỢT " + wave + "/3", hudStyle);

            if (GUI.Button(new Rect(995, 17, 86, 38), state == MatchState.Paused ? "TIẾP" : "DỪNG", buttonStyle))
                state = state == MatchState.Paused ? MatchState.Playing : MatchState.Paused;
            if (GUI.Button(new Rect(1091, 17, 70, 38), gameSpeed > 1 ? "x2" : "x1", buttonStyle))
                gameSpeed = gameSpeed > 1 ? 1 : 2;
            if (GUI.Button(new Rect(1171, 17, 82, 38), "CHƠI LẠI", buttonStyle)) RestartGame();

            GUI.Label(new Rect(24, 634, 200, 32), "CHỌN VỆ BINH", hudStyle);
            for (int i = 0; i < cardRects.Length; i++)
            {
                GuardianType type = cardTypes[i];
                Rect card = cardRects[i];
                bool unlocked = IsGuardianUnlocked(type);
                Color cardColor = !unlocked ? new Color(0.08f, 0.11f, 0.10f, 0.97f) : selectedGuardian == type ? new Color(0.62f, 0.51f, 0.10f, 0.97f) : new Color(0.10f, 0.25f, 0.18f, 0.97f);
                DrawColor(card, cardColor);
                DrawBorder(card, 2, selectedGuardian == type && unlocked ? new Color(1f, 0.88f, 0.30f, 0.95f) : new Color(0.42f, 0.65f, 0.32f, 0.55f));
                GUI.color = unlocked ? Color.white : new Color(0.28f, 0.32f, 0.30f);
                GUI.DrawTexture(new Rect(card.x + 5, card.y + 8, 68, 67), guardianTextures[type], ScaleMode.ScaleToFit, true);
                GUI.color = Color.white;
                GUI.Label(new Rect(card.x + 70, card.y + 11, 91, 36), guardianNames[i], smallStyle);
                GUI.Label(new Rect(card.x + 72, card.y + 56, 82, 22), unlocked ? "☀ " + guardianCosts[i] : "KHÓA", smallStyle);
                if (unlocked && GUI.Button(card, GUIContent.none, GUIStyle.none)) selectedGuardian = type;
            }

            if (messageTimer > 0)
            {
                DrawColor(new Rect(390, 114, 500, 35), new Color(0.02f, 0.12f, 0.09f, 0.9f));
                GUI.Label(new Rect(400, 120, 480, 24), message, centerStyle);
            }
        }

        private void HandleBoardClicks()
        {
            if (state != MatchState.Playing || Event.current.type != EventType.MouseDown || Event.current.button != 0) return;
            Vector2 point = Event.current.mousePosition;
            for (int row = 0; row < Rows; row++)
            for (int col = 0; col < Columns; col++)
            {
                if (!tileRects[row, col].Contains(point)) continue;
                PlaceGuardian(row, col);
                Event.current.Use();
                return;
            }
        }

        private void DrawOverlay()
        {
            if (state != MatchState.Victory && state != MatchState.Defeat && state != MatchState.Paused) return;
            DrawColor(new Rect(0, 0, DesignWidth, DesignHeight), new Color(0.01f, 0.05f, 0.04f, 0.76f));
            string heading = state == MatchState.Victory ? "KHU RỪNG ĐÃ ĐƯỢC CỨU!" : state == MatchState.Defeat ? "CÂY LINH HỒN ĐÃ GỤC NGÃ" : "ĐÃ TẠM DỪNG";
            GUI.Label(new Rect(250, 247, 780, 70), heading, overlayTitleStyle);
            if (state == MatchState.Paused)
            {
                if (GUI.Button(new Rect(530, 345, 220, 56), "TIẾP TỤC", buttonStyle)) state = MatchState.Playing;
            }
            else if (state == MatchState.Victory)
            {
                string reward = currentLevel == 1 ? "PHẦN THƯỞNG: MỞ KHÓA CÚ GIÓ" : currentLevel == 2 ? "PHẦN THƯỞNG: MỞ KHÓA ĐÁ LINH HỒN" : "CHIẾN DỊCH ELARIA HOÀN THÀNH";
                GUI.Label(new Rect(330, 315, 620, 35), reward, centerStyle);
                if (currentLevel < 3 && GUI.Button(new Rect(414, 375, 220, 56), "MÀN TIẾP THEO", buttonStyle)) StartLevel(currentLevel + 1);
                if (GUI.Button(new Rect(currentLevel < 3 ? 650 : 530, 375, 220, 56), "CHỌN MÀN", buttonStyle)) state = MatchState.LevelSelect;
            }
            else
            {
                if (GUI.Button(new Rect(414, 365, 220, 56), "CHƠI LẠI", buttonStyle)) RestartGame();
                if (GUI.Button(new Rect(650, 365, 220, 56), "CHỌN MÀN", buttonStyle)) state = MatchState.LevelSelect;
            }
        }

        private void EnsureStyles()
        {
            if (titleStyle != null) return;
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 31, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.92f, 1f, 0.85f) } };
            hudStyle = new GUIStyle(GUI.skin.label) { fontSize = 19, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
            smallStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, wordWrap = true, normal = { textColor = Color.white } };
            centerStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            overlayTitleStyle = new GUIStyle(centerStyle) { fontSize = 36 };
            levelTitleStyle = new GUIStyle(centerStyle) { fontSize = 25, alignment = TextAnchor.MiddleLeft };
            menuBodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 17, wordWrap = true, normal = { textColor = new Color(0.88f, 0.95f, 0.86f) } };
            logoStyle = new GUIStyle(centerStyle) { fontSize = 58, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.62f, 0.94f, 0.22f) } };
            logoShadowStyle = new GUIStyle(logoStyle) { normal = { textColor = new Color(0.02f, 0.12f, 0.04f, 0.95f) } };
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 14, fontStyle = FontStyle.Bold, normal = { textColor = Color.white }, hover = { textColor = Color.white }, active = { textColor = Color.white } };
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
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, texture);
            GUI.color = old;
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
            float angle = Vector2.SignedAngle(Vector2.right, to - from);
            GUIUtility.RotateAroundPivot(angle, from);
            GUI.DrawTexture(new Rect(from.x, from.y - width * 0.5f, Vector2.Distance(from, to), width), whiteTexture);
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
