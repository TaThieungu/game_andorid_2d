using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace ForestGuardians
{
    public sealed partial class ForestGameController
    {
        private const string CampaignProgressKey = "ForestCampaignCompletedLevelV1";
        private string campaignProgressKey = CampaignProgressKey;
        private int highestCompletedLevel;
        private bool previewMode;
        private Texture2D chapterLockIcon;
        private Texture2D lockedChapterShade;
        private int HighestUnlockedLevel => Mathf.Min(5, highestCompletedLevel + 1);

        private void LoadCampaignProgress()
        {
            highestCompletedLevel = Mathf.Clamp(PlayerPrefs.GetInt(campaignProgressKey, 0), 0, 5);
            selectedMapLevel = Mathf.Clamp(PlayerPrefs.GetInt("SelectedMapLevel", 1), 1, HighestUnlockedLevel);
        }

        private bool IsLevelUnlocked(int level)
        {
            return level >= 1 && level <= HighestUnlockedLevel;
        }

        private bool TrySelectCampaignLevel(int level)
        {
            if (!IsLevelUnlocked(level)) return false;
            selectedMapLevel = level;
            PlayerPrefs.SetInt("SelectedMapLevel", level);
            PlayerPrefs.Save();
            PlaySfx("ui");
            return true;
        }

        private void RecordCampaignVictory(int level)
        {
            if (previewMode && campaignProgressKey == CampaignProgressKey) return;
            // Only the next uncompleted chapter may advance progress; replays cannot skip chapters.
            if (level != highestCompletedLevel + 1 || level > 5) return;
            highestCompletedLevel = level;
            PlayerPrefs.SetInt(campaignProgressKey, highestCompletedLevel);
            PlayerPrefs.Save();
        }

        private void DrawChapterLock(Rect area)
        {
            chapterLockIcon ??= CreateChapterLockTexture();
            lockedChapterShade ??= CreateLockedChapterShade();
            Rect inset = new(area.x + 7, area.y + 8, area.width - 14, area.height - 15);
            GUI.DrawTexture(inset, lockedChapterShade, ScaleMode.StretchToFill, true);
            Rect icon = new(area.center.x - 24, area.center.y - 27, 48, 54);
            DrawTintedTexture(new Rect(icon.x + 1, icon.y + 3, icon.width, icon.height),
                chapterLockIcon, new Color(.12f, .06f, .02f, .9f));
            GUI.DrawTexture(icon, chapterLockIcon, ScaleMode.ScaleToFit, true);
        }

        private static bool RoundedLockRegion(Vector2 p, Rect rect, float radius)
        {
            Vector2 center = new(Mathf.Clamp(p.x, rect.x + radius, rect.xMax - radius),
                Mathf.Clamp(p.y, rect.y + radius, rect.yMax - radius));
            return rect.Contains(p) && (p - center).sqrMagnitude <= radius * radius;
        }

        private static Texture2D CreateChapterLockTexture()
        {
            const int size = 160;
            Texture2D texture = new(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    Color sum = Color.clear;
                    for (int sy = 0; sy < 2; sy++)
                        for (int sx = 0; sx < 2; sx++)
                        {
                            Vector2 p = new((x + .25f + sx * .5f) / size, (y + .25f + sy * .5f) / size);
                            Color color = Color.clear;
                            float distance = Vector2.Distance(p, new Vector2(.5f, .62f));
                            bool shackle = p.y >= .60f && distance <= .25f && distance >= .155f ||
                                p.y >= .46f && p.y <= .62f &&
                                (p.x >= .25f && p.x <= .345f || p.x >= .655f && p.x <= .75f);
                            if (shackle) color = new Color(.92f, .79f, .49f);
                            if (RoundedLockRegion(p, new Rect(.13f, .12f, .74f, .49f), .07f))
                            {
                                bool inner = RoundedLockRegion(p, new Rect(.155f, .145f, .69f, .44f), .05f);
                                color = inner ? Color.Lerp(new Color(.56f, .33f, .13f),
                                    new Color(1f, .83f, .43f), Mathf.InverseLerp(.145f, .585f, p.y))
                                    : new Color(.22f, .12f, .045f);
                                if (Vector2.Distance(p, new Vector2(.5f, .4f)) < .063f ||
                                    Mathf.Abs(p.x - .5f) < .029f && p.y >= .245f && p.y <= .4f)
                                    color = new Color(.16f, .095f, .045f);
                            }
                            sum += color * .25f;
                        }
                    pixels[y * size + x] = sum;
                }
            texture.SetPixels(pixels);
            texture.Apply();
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            return texture;
        }

        private static Texture2D CreateLockedChapterShade()
        {
            const int size = 160;
            Texture2D texture = new(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float coverage = 0;
                    for (int sy = 0; sy < 2; sy++)
                        for (int sx = 0; sx < 2; sx++)
                            if (RoundedLockRegion(new Vector2((x + .25f + sx * .5f) / size,
                                (y + .25f + sy * .5f) / size), new Rect(0, 0, 1, 1), .13f))
                                coverage += .25f;
                    pixels[y * size + x] = new Color(.015f, .025f, .02f, coverage * .68f);
                }
            texture.SetPixels(pixels);
            texture.Apply();
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            return texture;
        }

        private IEnumerator VerifyCampaignPreview()
        {
            const string qaKey = "ForestCampaignProgressQA";
            bool existed = PlayerPrefs.HasKey(qaKey);
            int oldQa = PlayerPrefs.GetInt(qaKey, 0);
            bool hadSelection = PlayerPrefs.HasKey("SelectedMapLevel");
            int oldSelection = PlayerPrefs.GetInt("SelectedMapLevel", 1);
            campaignProgressKey = qaKey;
            PlayerPrefs.SetInt(qaKey, 0);
            previewMode = false;
            try
            {
                LoadCampaignProgress();
                state = MatchState.LevelSelect;
                RequireCampaign(HighestUnlockedLevel == 1, "fresh player only unlocks chapter 1");
                RequireCampaign(!TrySelectCampaignLevel(2) && selectedMapLevel == 1, "locked chapter cannot be selected");
                BeginLoading(5);
                RequireCampaign(state == MatchState.LevelSelect, "loading locked chapter is blocked");
                StartLevel(3);
                RequireCampaign(state == MatchState.LevelSelect, "direct entry to locked chapter is blocked");
                RecordCampaignVictory(5);
                RequireCampaign(highestCompletedLevel == 0, "cannot skip progression");
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(Application.dataPath, "../campaign-locked-qa.png"));
                StartLevel(1);
                spawnOrders.Clear();
                enemies.Clear();
                wave = 3;
                treeLives = 0;
                state = MatchState.Defeat;
                CheckWaveState(0);
                RequireCampaign(highestCompletedLevel == 0 && state == MatchState.Defeat, "defeat does not unlock a chapter");
                state = MatchState.Playing;
                treeLives = 5;
                CheckWaveState(0);
                RequireCampaign(state == MatchState.Reward && HighestUnlockedLevel == 2, "winning chapter 1 unlocks chapter 2");
                highestCompletedLevel = 0;
                LoadCampaignProgress();
                RequireCampaign(highestCompletedLevel == 1, "completion persists after reload");
                RecordCampaignVictory(1);
                RequireCampaign(HighestUnlockedLevel == 2, "replaying chapter 1 does not unlock chapter 3");
                RequireCampaign(!TrySelectCampaignLevel(3), "chapter 3 stays locked");
                RequireCampaign(TrySelectCampaignLevel(2), "new chapter can be selected");
                state = MatchState.LevelSelect;
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(Application.dataPath, "../campaign-unlocked2-qa.png"));
                for (int level = 2; level <= 5; level++)
                {
                    StartLevel(level);
                    RequireCampaign(currentLevel == level && state == MatchState.Playing, "unlocked chapter starts " + level);
                    spawnOrders.Clear();
                    enemies.Clear();
                    wave = 3;
                    CheckWaveState(0);
                    RequireCampaign(highestCompletedLevel == level && HighestUnlockedLevel == Mathf.Min(5, level + 1),
                        "sequential completion " + level);
                }
                state = MatchState.LevelSelect;
                selectedMapLevel = 5;
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(Application.dataPath, "../campaign-all-completed-qa.png"));
                yield return new WaitForSeconds(.3f);
                Debug.Log("CAMPAIGN_QA_PASS");
            }
            finally
            {
                if (existed) PlayerPrefs.SetInt(qaKey, oldQa); else PlayerPrefs.DeleteKey(qaKey);
                if (hadSelection) PlayerPrefs.SetInt("SelectedMapLevel", oldSelection); else PlayerPrefs.DeleteKey("SelectedMapLevel");
                PlayerPrefs.Save();
                campaignProgressKey = CampaignProgressKey;
                previewMode = true;
                LoadCampaignProgress();
            }
            Application.Quit();
        }

        private static void RequireCampaign(bool condition, string test)
        {
            if (!condition) throw new InvalidOperationException("CAMPAIGN_QA_FAIL: " + test);
            Debug.Log("CAMPAIGN_QA_OK: " + test);
        }
    }
}
