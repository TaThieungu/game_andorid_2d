using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace ForestGuardians
{
    public sealed partial class ForestGameController
    {
        private Rect GetLaserRenderRect(EnemyUnit laser)
        {
            Rect rect = laser.rect;
            if (laser.moving)
                rect.y -= Mathf.Abs(Mathf.Sin(laser.animationTime * 5.6f)) * .5f;
            return rect;
        }

        private Vector2 GetLaserMuzzle(EnemyUnit laser)
        {
            Rect rect = GetLaserRenderRect(laser);
            float ratio = enemyAtlas != null ? enemyAtlas.width * LaserSpriteUv.width / (enemyAtlas.height * LaserSpriteUv.height) : 1f;
            float width = Mathf.Min(rect.width, rect.height * ratio);
            float height = width / ratio;
            // Anchor in the neutral laser sprite: center of the left-facing barrel opening.
            return new Vector2(rect.center.x - width * .5f + width * .077f, rect.yMax - height + height * .72f);
        }

        private void UpdateLaserBeams(float dt)
        {
            for (int i = laserBeams.Count - 1; i >= 0; i--)
            {
                LaserBeam beam = laserBeams[i];
                beam.age += dt;
                if (!beam.hit && beam.age >= beam.travelTime)
                {
                    beam.hit = true;
                    if (beam.target != null)
                    {
                        if (beam.target.hp > 0)
                        {
                            beam.target.hp -= 42f;
                            beam.target.hitTime = .4f;
                        }
                    }
                    else DamageTree();
                    AddImpact(new Vector2(beam.targetX, beam.origin.y), new Color(1f, .16f, .06f), 25f);
                    PlaySfx("impact", true);
                }
                if (beam.age >= beam.travelTime + LaserBeam.Afterglow)
                    laserBeams.RemoveAt(i);
            }
        }

        private void DrawLaserBeams()
        {
            foreach (LaserBeam beam in laserBeams)
            {
                Vector2 from = beam.origin;
                float progress = Mathf.Clamp01(beam.age / beam.travelTime);
                Vector2 head = new(Mathf.Lerp(from.x, beam.targetX, progress), from.y);
                float alpha = beam.hit ? Mathf.Clamp01((beam.travelTime + LaserBeam.Afterglow - beam.age) / LaserBeam.Afterglow) : 1f;
                DrawLine(from, head, 11, new Color(.72f, .015f, .02f, alpha * .5f));
                DrawLine(from, head, 6, new Color(1f, .18f, .05f, alpha * .9f));
                DrawLine(from, head, 2.5f, new Color(1f, .96f, .78f, alpha));
                DrawTintedTexture(new Rect(head.x - 15, head.y - 15, 30, 30), radialGlowTexture,
                    new Color(1f, .38f, .08f, alpha));
                DrawTintedTexture(new Rect(from.x - 11, from.y - 11, 22, 22), radialGlowTexture,
                    new Color(1f, .28f, .08f, alpha * .8f));
            }
        }

        private IEnumerator VerifyLaserPreview()
        {
            yield return new WaitForSeconds(.2f);
            spawnOrders.Clear();
            enemies.Clear();
            energy = 999;
            selectedGuardian = GuardianType.SoulStone;
            int before = energy;
            PlaceGuardian(0, 1);
            RequireLaser(before - energy == 25, "Soul Stone purchase costs 25");
            selectedGuardian = GuardianType.PoisonMushroom;
            PlaceGuardian(0, 5);
            PlaceGuardian(1, 5);
            PlaceGuardian(2, 3);
            PlaceGuardian(4, 4);
            foreach (GuardianUnit guardian in guardians) guardian.cooldown = 99;
            int lives = treeLives;
            foreach (int row in new[] {0, 2, 4, 3})
            {
                SpawnEnemy(EnemyType.Laser, row);
                EnemyUnit enemy = enemies[^1];
                enemy.x = 990;
                enemy.speed = 0;
                enemy.skillTimer = 99;
                enemy.attackTimer = 99;
                UpdateEnemyRect(enemy);
                FireLaser(enemy);
                RequireLaser(Vector2.Distance(laserBeams[^1].origin, GetLaserMuzzle(enemy)) < .01f,
                    "laser starts at barrel on row " + row);
            }
            RequireLaser(laserBeams.Count == 4, "independent simultaneous lasers");
            RequireLaser(grid[0, 5].hp == grid[0, 5].maxHp && treeLives == lives,
                "no damage before laser arrives");
            yield return new WaitForSeconds(.4f);
            RequireLaser(!laserBeams[^1].hit, "slow beam visibly in flight");
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(Application.dataPath, "../laser-travel-qa.png"));
            yield return new WaitForSeconds(3f);
            foreach (int row in new[] {0, 2, 4})
            {
                GuardianUnit target = grid[row, row == 0 ? 5 : row == 2 ? 3 : 4];
                RequireLaser(Mathf.Approximately(target.hp, target.maxHp - 42),
                    "same-row damage once on row " + row);
            }
            RequireLaser(grid[0, 1].hp == grid[0, 1].maxHp, "nearest guardian protects farther guardian");
            RequireLaser(grid[1, 5].hp == grid[1, 5].maxHp, "adjacent row untouched");
            RequireLaser(treeLives == lives - 1, "empty row hits tree once");
            RequireLaser(laserBeams.Count == 0, "laser effects expire");
            selectedGuardian = GuardianType.WindOwl;
            PlaceGuardian(1, 1);
            grid[1, 1].cooldown = 0;
            SpawnEnemy(EnemyType.Miner, 1);
            enemies[^1].x = 950;
            enemies[^1].speed = 0;
            enemies[^1].attackTimer = enemies[^1].skillTimer = 99;
            UpdateEnemyRect(enemies[^1]);
            yield return new WaitForSeconds(.5f);
            RequireLaser(projectiles.Exists(p => p.sourceType == GuardianType.WindOwl && Mathf.Approximately(p.speed, 155)),
                "owl cyclone travels slowly");
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(Application.dataPath, "../owl-cyclone-qa.png"));
            yield return new WaitForSeconds(.3f);
            Debug.Log("LASER_QA_PASS");
            Application.Quit();
        }

        private static void RequireLaser(bool condition, string test)
        {
            if (!condition) throw new InvalidOperationException("LASER_QA_FAIL: " + test);
            Debug.Log("LASER_QA_OK: " + test);
        }
    }
}
