using UnityEngine;

namespace ForestGuardians
{
    public sealed partial class ForestGameController
    {
        private GUIStyle fittedTextStyle;
        private Texture2D cleanMusicGlyph;
        private Texture2D cleanSoundGlyph;

        private Texture2D CreateAudioGlyph(bool music)
        {
            const int size = 192;
            Texture2D texture = new(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float coverage = 0;
                    for (int sy = 0; sy < 2; sy++)
                        for (int sx = 0; sx < 2; sx++)
                        {
                            Vector2 p = new((x + sx * .5f) / size * 100 - 50, (y + sy * .5f) / size * 100 - 50);
                            bool inside;
                            if (music)
                                inside = (p.x >= -17 && p.x <= -11 && p.y >= -20 && p.y <= 26) ||
                                    (p.x >= 14 && p.x <= 20 && p.y >= -12 && p.y <= 34) ||
                                    (p.x >= -17 && p.x <= 20 && Mathf.Abs(p.y - (26 + (p.x + 17) * .216f)) < 4) ||
                                    (Mathf.Pow((p.x + 22) / 12, 2) + Mathf.Pow((p.y + 20) / 8, 2) <= 1) ||
                                    (Mathf.Pow((p.x - 9) / 12, 2) + Mathf.Pow((p.y + 12) / 8, 2) <= 1);
                            else
                            {
                                float radius = Vector2.Distance(p, new Vector2(1, 0));
                                inside = (p.x >= -29 && p.x <= -15 && Mathf.Abs(p.y) <= 10) ||
                                    (p.x >= -16 && p.x <= 7 && Mathf.Abs(p.y) <= 10 + (p.x + 16) * .65f) ||
                                    (p.x > 13 && Mathf.Abs(p.y) < 24 && radius >= 26 && radius <= 30);
                            }
                            if (inside) coverage += .25f;
                        }
                    pixels[y * size + x] = new Color(1f, .94f, .75f, coverage);
                }
            texture.SetPixels(pixels);
            texture.Apply();
            texture.filterMode = FilterMode.Bilinear;
            return texture;
        }

        private void FittedLabel(Rect rect, string text, GUIStyle source)
        {
            fittedTextStyle ??= new GUIStyle { padding = new RectOffset(0, 0, 0, 0) };
            fittedTextStyle.font = source.font;
            fittedTextStyle.fontStyle = source.fontStyle;
            fittedTextStyle.alignment = source.alignment;
            fittedTextStyle.clipping = TextClipping.Clip;
            fittedTextStyle.wordWrap = source.wordWrap;
            fittedTextStyle.fontSize = source.fontSize;
            GUIContent content = new(text ?? "");
            float width = Mathf.Max(1, rect.width - 4);
            float height = Mathf.Max(1, rect.height - 4);
            while (fittedTextStyle.fontSize > 10 &&
                (fittedTextStyle.CalcHeight(content, width) > height ||
                (!fittedTextStyle.wordWrap && fittedTextStyle.CalcSize(content).x > width)))
                fittedTextStyle.fontSize--;
            GUI.BeginGroup(rect);
            Rect local = new(1, 1, width, height);
            bool parchment = source == parchmentBodyStyle || source == parchmentTitleStyle;
            fittedTextStyle.normal.textColor = parchment ? new Color(1f, .92f, .68f, .45f) : new Color(.15f, .075f, .025f, .85f);
            GUI.Label(new Rect(2, 3, width, height), content, fittedTextStyle);
            fittedTextStyle.normal.textColor = parchment ? source.normal.textColor : new Color(1f, .94f, .75f);
            GUI.Label(local, content, fittedTextStyle);
            GUI.EndGroup();
        }

        private void DrawWoodInset(Rect rect)
        {
            if (pausePanel != null)
                GUI.DrawTextureWithTexCoords(rect, pausePanel, new Rect(.36f, .39f, .28f, .055f), true);
            else DrawColor(rect, new Color(.32f, .17f, .075f));
        }

        private void DrawSpriteFrame(Rect rect, Texture2D texture, Rect uv)
        {
            if (texture == null) return;
            float ratio = texture.width * uv.width / (texture.height * uv.height);
            float width = Mathf.Min(rect.width, rect.height * ratio);
            float height = width / ratio;
            GUI.DrawTextureWithTexCoords(new Rect(rect.center.x - width * .5f, rect.yMax - height, width, height), texture, uv, true);
        }

        private void DrawGuardianTray(bool interactive)
        {
            Rect viewport = new(235, 32, 272, 62);
            const float step = 55f;
            float maxScroll = Mathf.Max(0, cardTypes.Length * step - viewport.width);
            if (guardianScrollIndex > 0)
            {
                guardianScroll = Mathf.Min(guardianScrollIndex * step, maxScroll);
                guardianScrollIndex = 0;
            }
            Event ev = Event.current;
            if (interactive)
            {
                if (ev.type == EventType.ScrollWheel && viewport.Contains(ev.mousePosition))
                {
                    guardianScroll = Mathf.Clamp(guardianScroll + ev.delta.y * 22, 0, maxScroll);
                    ev.Use();
                }
                else if (ev.type == EventType.MouseDown && ev.button == 0 && viewport.Contains(ev.mousePosition))
                {
                    draggingTray = true;
                    trayDragged = false;
                    trayPress = ev.mousePosition;
                    ev.Use();
                }
                else if (ev.type == EventType.MouseDrag && draggingTray)
                {
                    trayDragged |= Vector2.Distance(ev.mousePosition, trayPress) > 5;
                    guardianScroll = Mathf.Clamp(guardianScroll - ev.delta.x, 0, maxScroll);
                    ev.Use();
                }
                else if (ev.type == EventType.MouseUp && draggingTray)
                {
                    if (!trayDragged && viewport.Contains(ev.mousePosition))
                    {
                        int index = Mathf.FloorToInt((ev.mousePosition.x - viewport.x + guardianScroll) / step);
                        if (index >= 0 && index < cardTypes.Length && IsGuardianUnlocked(cardTypes[index]))
                        {
                            selectedGuardian = cardTypes[index];
                            PlaySfx("ui");
                        }
                    }
                    draggingTray = false;
                    ev.Use();
                }
            }
            GUI.BeginGroup(viewport);
            DrawWoodInset(new Rect(0, 0, viewport.width, viewport.height));
            for (int i = 0; i < cardTypes.Length; i++)
            {
                GuardianType type = cardTypes[i];
                Rect card = new(i * step - guardianScroll, 0, 51, 58);
                if (card.xMax < 0 || card.x > viewport.width) continue;
                bool unlocked = IsGuardianUnlocked(type);
                DrawColor(card, new Color(.13f, .22f, .13f, .9f));
                DrawBorder(card, 2, new Color(.63f, .48f, .24f));
                if (selectedGuardian == type && unlocked)
                    DrawBorder(new Rect(card.x + 2, 2, card.width - 4, card.height - 4), 1, new Color(.53f, .91f, .55f));
                GUI.color = unlocked ? Color.white : new Color(.42f, .42f, .42f, .65f);
                Rect icon = new(card.x + 3, 2, 45, 41);
                if (type == GuardianType.Vine || type == GuardianType.ThunderFlower)
                    GUI.DrawTexture(icon, guardianTextures[type], ScaleMode.ScaleToFit, true);
                else DrawAtlasFrame(icon, guardianAtlas, i, 0, 4, 3);
                GUI.color = Color.white;
                FittedLabel(new Rect(card.x + 2, 42, 47, 15), unlocked ? guardianCosts[i].ToString() : "KHÓA", tinyCenterStyle);
            }
            float thumb = viewport.width * viewport.width / (cardTypes.Length * step);
            DrawColor(new Rect(guardianScroll / Mathf.Max(1, maxScroll) * (viewport.width - thumb), 60, thumb, 2), new Color(.59f, .83f, .43f, .8f));
            GUI.EndGroup();
        }

        private void DrawImpactEffects()
        {
            foreach (ImpactEffect hit in impactEffects)
            {
                float progress = Mathf.Clamp01(hit.age / hit.duration);
                float radius = hit.radius * (.45f + progress);
                Color color = hit.color;
                color.a = (1 - progress) * .65f;
                DrawTintedTexture(new Rect(hit.position.x - radius, hit.position.y - radius, radius * 2, radius * 2), radialGlowTexture, color);
                for (int i = 0; i < 6; i++)
                {
                    float angle = i * Mathf.PI / 3;
                    Vector2 p = hit.position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                    float size = 5 * (1 - progress);
                    DrawTintedTexture(new Rect(p.x - size, p.y - size, size * 2, size * 2), radialGlowTexture, color);
                }
            }
        }

        private void DrawSimpleAudioSymbol(Rect rect, bool music, bool enabled)
        {
            cleanMusicGlyph ??= CreateAudioGlyph(true);
            cleanSoundGlyph ??= CreateAudioGlyph(false);
            Texture2D glyph = music ? cleanMusicGlyph : cleanSoundGlyph;
            Rect inset = new(rect.x + 25, rect.y + 25, rect.width - 50, rect.height - 50);
            DrawTintedTexture(new Rect(inset.x + 1, inset.y + 3, inset.width, inset.height),
                glyph, new Color(.17f, .09f, .03f, .7f));
            DrawTintedTexture(inset, glyph, enabled ? Color.white : new Color(.55f, .55f, .55f));
            if (!enabled)
                GUI.DrawTexture(new Rect(rect.x + 21, rect.y + 21, rect.width - 42, rect.height - 42), redSlashTexture, ScaleMode.ScaleToFit, true);
        }

        private void DrawWindCyclone(Vector2 position)
        {
            DrawTintedTexture(new Rect(position.x - 32, position.y - 36, 64, 70),
                radialGlowTexture, new Color(.35f, .86f, 1f, .32f));
            for (int ring = 0; ring < 6; ring++)
            {
                float radius = 7 + ring * 4.5f;
                float y = position.y + 23 - ring * 9;
                float phase = waveTime * 5 + ring * .7f;
                for (int segment = 0; segment < 28; segment++)
                {
                    float a = phase + segment * Mathf.PI * 2 / 32;
                    float b = phase + (segment + 1) * Mathf.PI * 2 / 32;
                    Vector2 from = new(position.x + Mathf.Cos(a) * radius, y + Mathf.Sin(a) * 5);
                    Vector2 to = new(position.x + Mathf.Cos(b) * radius, y + Mathf.Sin(b) * 5);
                    DrawLine(from, to, 5, new Color(.12f, .45f, .55f, .7f));
                    DrawLine(from, to, 2.8f, new Color(.86f, 1f, 1f, .94f));
                }
            }
        }

    }
}
