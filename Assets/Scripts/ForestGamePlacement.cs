using System.Collections;
using System.IO;
using UnityEngine;

namespace ForestGuardians
{
    public sealed partial class ForestGameController
    {
        // Pixel boundaries measured on each painted background. Lower rows have nine painted cells.
        private static readonly int[][][] PaintedColumnEdges =
        {
            new[] {
                new[] {360,486,608,723,833,940,1045,1155,1264,1374,1498},
                new[] {360,486,609,723,832,937,1045,1154,1264,1382,1498},
                new[] {360,488,612,738,864,1000,1126,1258,1378,1498},
                new[] {360,485,612,738,864,999,1127,1257,1381,1498},
                new[] {360,485,611,738,858,999,1126,1253,1374,1498}
            },
            new[] {
                new[] {360,486,608,722,832,939,1045,1157,1266,1373,1498},
                new[] {360,485,608,724,832,939,1045,1147,1264,1381,1498},
                new[] {360,491,611,737,864,1000,1120,1258,1379,1498},
                new[] {360,491,615,737,863,991,1126,1257,1381,1498},
                new[] {360,488,607,738,857,991,1125,1249,1373,1498}
            },
            new[] {
                new[] {360,487,608,723,827,940,1045,1156,1265,1381,1498},
                new[] {360,488,608,724,832,933,1045,1148,1265,1380,1498},
                new[] {360,491,612,736,856,1001,1122,1257,1379,1498},
                new[] {360,491,614,739,857,991,1127,1252,1380,1498},
                new[] {360,490,615,739,856,991,1130,1255,1380,1498}
            },
            new[] {
                new[] {360,485,607,722,825,938,1043,1154,1263,1372,1498},
                new[] {360,485,607,723,831,932,1043,1146,1262,1380,1498},
                new[] {360,485,611,737,864,999,1122,1256,1376,1498},
                new[] {360,491,614,737,865,991,1125,1255,1379,1498},
                new[] {360,484,607,737,865,991,1122,1248,1372,1498}
            },
            new[] {
                new[] {360,486,607,722,832,938,1044,1155,1263,1373,1498},
                new[] {360,485,608,723,831,938,1044,1154,1263,1380,1498},
                new[] {360,488,611,738,864,999,1122,1256,1376,1498},
                new[] {360,490,614,737,865,991,1126,1255,1379,1498},
                new[] {360,487,607,738,857,991,1122,1252,1373,1498}
            }
        };
        private static readonly int[] PaintedRowEdges = {240,365,493,620,747,875};
        private static readonly Rect[,] GuardianInkBounds =
        {
            {new(70,62,244,291),new(68,105,220,228),new(36,66,217,281),new(10,64,296,290)},
            {new(60,44,293,318),new(58,80,228,233),new(0,19,325,343),new(23,43,300,319)}
        };

        private void BuildPaintedBoardLayout()
        {
            int level = Mathf.Clamp(currentLevel - 1, 0, 4);
            Texture2D art = levelBackgrounds[level];
            float sx = DesignWidth / (art != null ? art.width : 1678f);
            float sy = DesignHeight / (art != null ? art.height : 937f);
            for (int row = 0; row < Rows; row++)
            {
                int[] edges = PaintedColumnEdges[level][row];
                for (int col = 0; col < Columns; col++)
                    tileRects[row, col] = col + 1 < edges.Length
                        ? Rect.MinMaxRect(edges[col] * sx, PaintedRowEdges[row] * sy,
                            edges[col + 1] * sx, PaintedRowEdges[row + 1] * sy)
                        : Rect.zero;
            }
        }

        private bool TryGetBoardCell(Vector2 point, out int row, out int column)
        {
            for (int r = 0; r < Rows; r++)
                for (int c = 0; c < Columns; c++)
                    if (tileRects[r, c].width > 0 && tileRects[r, c].Contains(point))
                    {
                        row = r;
                        column = c;
                        return true;
                    }
            row = column = -1;
            return false;
        }

        private static Rect ScaleRectAroundCenter(Rect rect, float sx, float sy)
        {
            return new Rect(rect.center.x - rect.width * sx * .5f,
                rect.center.y - rect.height * sy * .5f, rect.width * sx, rect.height * sy);
        }

        private void DrawCenteredGuardianFrame(Rect rect, int column, int row)
        {
            Rect ink = GuardianInkBounds[row, column];
            float scale = column == 2
                ? Mathf.Min(rect.width / 325f, rect.height / 343f)
                : Mathf.Min(rect.width / ink.width, rect.height / ink.height);
            Rect visible = new(rect.center.x - ink.width * scale * .5f,
                rect.center.y - ink.height * scale * .5f, ink.width * scale, ink.height * scale);
            Rect uv = new((column * 362 + ink.x) / guardianAtlas.width,
                1f - (row * 362 + ink.yMax) / guardianAtlas.height,
                ink.width / guardianAtlas.width, ink.height / guardianAtlas.height);
            GUI.DrawTextureWithTexCoords(visible, guardianAtlas, uv, true);
        }

        private IEnumerator VerifyPlacementPreview()
        {
            for (int level = 1; level <= 5; level++)
            {
                StartLevel(level);
                spawnOrders.Clear();
                energy = 99999;
                int count = 0;
                for (int row = 0; row < Rows; row++)
                    for (int col = 0; col < Columns; col++)
                    {
                        Rect cell = tileRects[row, col];
                        if (cell.width <= 0) continue;
                        RequireLaser(TryGetBoardCell(cell.center, out int r, out int c) && r == row && c == col,
                            "cell pick " + level + "/" + row + "/" + col);
                        selectedGuardian = col % 4 == 0 ? GuardianType.SoulStone :
                            col % 4 == 1 ? GuardianType.EnergyFlower :
                            col % 4 == 2 ? GuardianType.PoisonMushroom : GuardianType.WindOwl;
                        PlaceGuardian(row, col);
                        GuardianUnit unit = grid[row, col];
                        unit.cooldown = 999;
                        RequireLaser(Vector2.Distance(unit.rect.center, cell.center) < .01f &&
                            cell.Contains(unit.rect.min) && cell.Contains(unit.rect.max),
                            "centered guardian " + level + "/" + row + "/" + col);
                        count++;
                    }
                RequireLaser(count == 47, "painted cell count on map " + level);
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(Application.dataPath, "../placement-map-" + level + "-qa.png"));
                yield return new WaitForSeconds(.2f);
            }
            Debug.Log("PLACEMENT_QA_PASS");
            Application.Quit();
        }
    }
}
