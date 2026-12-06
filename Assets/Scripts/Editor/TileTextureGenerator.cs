using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Процедурно малює прості текстури для тайлів і зберігає їх як PNG у теки бібліотеки блоків:
///   Assets/Resources/Blocks/Walls       — brick_wall, sandstone
///   Assets/Resources/Blocks/Breakables  — box, brick_fragile
///   Assets/Resources/Blocks/Floors      — grass, dirt
/// Ім'я файлу = id блока в JSON рівня (див. BlockLibrary).
/// Запуск: меню Bomberman → Generate Tile Textures. Повторний запуск перемальовує файли.
/// Усе намальовано кодом (шум + прості фігури), сторонніх ресурсів немає.
/// </summary>
public static class TileTextureGenerator
{
    const int Size = 128;
    const string Root = "Assets/Resources/Blocks";

    [MenuItem("Bomberman/Generate Tile Textures")]
    public static void GenerateAll()
    {
        var written = new System.Collections.Generic.List<string>
        {
            Write("Floors", "grass", Grass()),
            Write("Floors", "dirt", Dirt()),
            Write("Walls", "brick_wall", BrickWall()),
            Write("Walls", "sandstone", Sandstone()),
            Write("Breakables", "box", Crate()),
            Write("Breakables", "brick_fragile", FragileBrick())
        };

        AssetDatabase.Refresh();
        foreach (string path in written) ConfigureImporter(path);
        Debug.Log($"TileTextureGenerator: згенеровано {written.Count} текстур у {Root}.");
    }

    // ==================================================================
    // Тайли
    // ==================================================================

    static Pixels Grass()
    {
        var p = new Pixels();
        Color dark = Hex("#3F8A35"), light = Hex("#6CBF4B");
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            float n = Fbm(x, y, 4, 3, 11) * 0.8f + Fbm(x, y, 16, 2, 12) * 0.3f;
            p[x, y] = Color.Lerp(dark, light, n);
        }

        // травинки
        var rnd = new System.Random(5);
        Color bladeLight = Hex("#93DB68"), bladeDark = Hex("#2C6626");
        for (int i = 0; i < 900; i++)
        {
            int x = rnd.Next(Size), y = rnd.Next(Size), len = 3 + rnd.Next(5);
            bool lean = rnd.NextDouble() < 0.5;
            Color c = rnd.NextDouble() < 0.55 ? bladeLight : bladeDark;
            for (int k = 0; k < len; k++)
                p.Blend(x + (lean && k > len / 2 ? 1 : 0), y + k, c, 0.5f * (1f - k / (float)len * 0.6f));
        }

        // кілька квіточок
        for (int i = 0; i < 8; i++)
        {
            int x = rnd.Next(Size), y = rnd.Next(Size);
            Color c = i % 2 == 0 ? Hex("#FFE066") : Hex("#FFFFFF");
            p.Disc(x, y, 1.6f, c, 0.9f);
            p[x, y] = Hex("#F59F00");
        }

        p.EdgeShade(3, 0.16f);
        return p;
    }

    static Pixels Dirt()
    {
        var p = new Pixels();
        Color dark = Hex("#6E4526"), light = Hex("#A0703F");
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            float n = Fbm(x, y, 4, 3, 21) * 0.85f + Fbm(x, y, 32, 1, 22) * 0.25f;
            p[x, y] = Color.Lerp(dark, light, n);
        }

        // камінці: тінь, тіло, відблиск
        var rnd = new System.Random(9);
        for (int i = 0; i < 55; i++)
        {
            int x = rnd.Next(Size), y = rnd.Next(Size);
            float r = 1.5f + (float)rnd.NextDouble() * 2.2f;
            Color stone = Color.Lerp(Hex("#8C7A66"), Hex("#C2B096"), (float)rnd.NextDouble());
            p.Disc(x + 1, y - 1, r, Hex("#3E2716"), 0.5f);
            p.Disc(x, y, r, stone, 1f);
            p.Blend(x - 1, y + 1, Color.white, 0.45f);
        }

        p.EdgeShade(3, 0.2f);
        return p;
    }

    static Pixels BrickWall()
    {
        var p = new Pixels();
        FillNoise(p, Hex("#3E322D"), Hex("#5A4A42"), 16, 31);
        DrawBricks(p, rows: 4, brickWidth: 64, mortar: 4, Hex("#A8442E"), variation: 0.13f, seed: 33);
        p.EdgeShade(4, 0.22f);
        return p;
    }

    static Pixels Sandstone()
    {
        var p = new Pixels();
        FillNoise(p, Hex("#8F7650"), Hex("#A68B5E"), 16, 41);

        var rnd = new System.Random(43);
        const int block = 64, mortar = 3;
        for (int row = 0; row < 2; row++)
        for (int col = -1; col < 2; col++)
        {
            int x0 = col * block + (row % 2) * block / 2;
            int y0 = row * block;
            Color baseColor = Hex("#D8BE8A") * (0.92f + (float)rnd.NextDouble() * 0.14f);
            baseColor.a = 1f;

            for (int y = y0 + mortar; y < y0 + block - mortar + 1; y++)
            for (int x = x0 + mortar; x < x0 + block - mortar + 1; x++)
            {
                // горизонтальні шари каменю + дрібний шум
                float strata = Mathf.Sin(y * 0.45f + Fbm(x, y, 8, 2, 44) * 6f) * 0.05f;
                float grain = (Fbm(x, y, 32, 1, 45) - 0.5f) * 0.12f;
                Color c = baseColor * (1f + strata + grain);
                c.a = 1f;
                p[x, y] = c;
            }
            p.Bevel(x0 + mortar, y0 + mortar, block - mortar * 2 + 1, block - mortar * 2 + 1, 4, 0.22f, 0.28f);
        }

        // вкраплення
        for (int i = 0; i < 260; i++)
        {
            int x = rnd.Next(Size), y = rnd.Next(Size);
            p.Blend(x, y, rnd.NextDouble() < 0.6 ? Hex("#A88A5A") : Hex("#F0E2BE"), 0.6f);
        }

        p.EdgeShade(4, 0.2f);
        return p;
    }

    static Pixels Crate()
    {
        var p = new Pixels();
        Color plankLight = Hex("#C8935A"), plankDark = Hex("#A5733F");
        Color frameLight = Hex("#9C6533"), frameDark = Hex("#7A4C24");
        const int frame = 14, plankWidth = 25;

        // дошки всередині (вертикальні волокна)
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            int plank = (x - frame) / plankWidth;
            float grain = Noise(x * 10f / Size, y * 1.4f / Size + plank * 3.1f, 1000, 51);
            float fine = Noise(x * 40f / Size, y * 4f / Size, 1000, 52);
            p[x, y] = Color.Lerp(plankDark, plankLight, grain * 0.75f + fine * 0.25f);

            // щілини між дошками
            int local = (x - frame) % plankWidth;
            if (x > frame && x < Size - frame && local == 0) p[x, y] = Hex("#5C3A1C");
            if (x > frame && x < Size - frame && local == 1) p.Blend(x, y, Color.black, 0.25f);
        }

        // тінь від рамки всередину
        for (int y = frame; y < Size - frame; y++)
        for (int x = frame; x < Size - frame; x++)
        {
            int d = Mathf.Min(Mathf.Min(x - frame, Size - frame - 1 - x), Mathf.Min(y - frame, Size - frame - 1 - y));
            if (d < 4) p.Blend(x, y, Color.black, 0.35f * (1f - d / 4f));
        }

        // діагональна розпірка
        for (int y = frame; y < Size - frame; y++)
        for (int x = frame; x < Size - frame; x++)
        {
            float d = Mathf.Abs(x - y) / Mathf.Sqrt(2f);
            if (d < 9f)
            {
                float grain = Noise((x + y) * 6f / Size, (x - y) * 1.2f / Size, 1000, 53);
                p[x, y] = Color.Lerp(frameDark, frameLight, grain);
                if (d > 7.5f) p.Blend(x, y, Color.black, 0.45f);
                else if (d < 1f && x > y) p.Blend(x, y, Color.white, 0.12f);
            }
        }

        // рамка
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            bool horizontal = y < frame || y >= Size - frame;
            bool vertical = x < frame || x >= Size - frame;
            if (!horizontal && !vertical) continue;

            float grain = horizontal
                ? Noise(x * 1.4f / Size, y * 10f / Size, 1000, 54)
                : Noise(x * 10f / Size, y * 1.4f / Size, 1000, 55);
            p[x, y] = Color.Lerp(frameDark, frameLight, grain);
        }
        p.Bevel(0, 0, Size, frame, 3, 0.25f, 0.3f);
        p.Bevel(0, Size - frame, Size, frame, 3, 0.25f, 0.3f);
        p.Bevel(0, frame, frame, Size - frame * 2, 3, 0.25f, 0.3f);
        p.Bevel(Size - frame, frame, frame, Size - frame * 2, 3, 0.25f, 0.3f);

        // цвяхи в кутах
        foreach (var (x, y) in new[] { (7, 7), (Size - 8, 7), (7, Size - 8), (Size - 8, Size - 8) })
        {
            p.Disc(x + 1, y - 1, 2.6f, Color.black, 0.4f);
            p.Disc(x, y, 2.4f, Hex("#4A4A50"), 1f);
            p.Blend(x - 1, y + 1, Color.white, 0.6f);
        }

        return p;
    }

    // ==================================================================
    // Додаткові блоки (окреме меню, щоб не перемальовувати основні)
    // ==================================================================

    [MenuItem("Bomberman/Generate Extra Tile Textures")]
    public static void GenerateExtra()
    {
        var written = new System.Collections.Generic.List<string>
        {
            Write("Walls", "stone_block", StoneBlock()),
            Write("Walls", "metal_plate", MetalPlate()),
            Write("Walls", "ice_block", IceBlock()),
            Write("Walls", "mossy_stone", MossyStone()),
            Write("Walls", "dark_brick", DarkBrick()),
            Write("Breakables", "hay_bale", HayBale()),
            Write("Breakables", "cracked_stone", CrackedStone()),
            Write("Breakables", "metal_crate", MetalCrate()),
            Write("Breakables", "gift_box", GiftBox()),
            Write("Floors", "stone_tiles", StoneTiles()),
            Write("Floors", "sand", Sand()),
            Write("Floors", "snow", Snow()),
            Write("Floors", "wood_planks", WoodPlanks())
        };
        AssetDatabase.Refresh();
        foreach (string path in written) ConfigureImporter(path);
        Debug.Log($"TileTextureGenerator: згенеровано {written.Count} додаткових текстур.");
    }

    /// <summary>Сітка прямокутних каменів зі скосами (для кам'яних стін і плитки).</summary>
    static void DrawBlocks(Pixels p, int cols, int rows, int mortar, Color stone, float variation, bool offsetRows, int seed)
    {
        var rnd = new System.Random(seed);
        int bw = Size / cols, bh = Size / rows;
        for (int row = 0; row < rows; row++)
        for (int col = -1; col <= cols; col++)
        {
            int x0 = col * bw + (offsetRows && row % 2 == 1 ? bw / 2 : 0) + mortar / 2;
            int y0 = row * bh + mortar / 2;
            int w = bw - mortar, h = bh - mortar;
            Color c0 = stone * (1f + ((float)rnd.NextDouble() * 2f - 1f) * variation); c0.a = 1f;
            for (int y = y0; y < y0 + h; y++)
            for (int x = x0; x < x0 + w; x++)
            {
                float n = (Fbm(x, y, 16, 3, seed + 3) - 0.5f) * 0.25f;
                Color c = c0 * (1f + n); c.a = 1f;
                p[x, y] = c;
            }
            p.Bevel(x0, y0, w, h, 4, 0.25f, 0.32f);
        }
    }

    static void Crack(Pixels p, int x, int y, int steps, int seed, Color c)
    {
        var rnd = new System.Random(seed);
        float dx = (float)rnd.NextDouble() * 2f - 1f, dy = (float)rnd.NextDouble() * 2f - 1f;
        float fx = x, fy = y;
        for (int i = 0; i < steps; i++)
        {
            dx += ((float)rnd.NextDouble() - 0.5f) * 0.8f; dy += ((float)rnd.NextDouble() - 0.5f) * 0.8f;
            float len = Mathf.Max(0.01f, Mathf.Sqrt(dx * dx + dy * dy)); dx /= len; dy /= len;
            fx += dx; fy += dy;
            p.Blend((int)fx, (int)fy, c, 0.85f);
            p.Blend((int)fx + 1, (int)fy - 1, Color.white, 0.12f);
            if (rnd.NextDouble() < 0.05) Crack(p, (int)fx, (int)fy, steps / 3, seed + i, c);
        }
    }

    static void Rivet(Pixels p, int x, int y, float r)
    {
        p.Disc(x + 1, y - 1, r + 0.4f, Color.black, 0.45f);
        p.Disc(x, y, r, Hex("#9AA3AD"), 1f);
        p.Disc(x - 1, y + 1, r * 0.45f, Color.white, 0.7f);
    }

    static Pixels StoneBlock()
    {
        var p = new Pixels();
        FillNoise(p, Hex("#3A3D42"), Hex("#50545A"), 16, 61);
        DrawBlocks(p, 2, 3, 4, Hex("#8B9099"), 0.12f, true, 62);
        p.EdgeShade(4, 0.22f);
        return p;
    }

    static Pixels MetalPlate()
    {
        var p = new Pixels();
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            float brushed = Noise(x * 2f / Size, y * 60f / Size, 1000, 71) * 0.12f;
            p[x, y] = Color.Lerp(Hex("#5D6873"), Hex("#7F8B97"), 0.5f + brushed + (Fbm(x, y, 4, 2, 72) - 0.5f) * 0.4f);
        }
        p.Bevel(0, 0, Size, Size, 8, 0.3f, 0.4f);
        // накладна пластина по центру
        p.Bevel(22, 22, Size - 44, Size - 44, 4, 0.18f, 0.28f);
        foreach (var (x, y) in new[] { (12, 12), (Size - 13, 12), (12, Size - 13), (Size - 13, Size - 13), (Size / 2, 12), (Size / 2, Size - 13), (12, Size / 2), (Size - 13, Size / 2) })
            Rivet(p, x, y, 3.2f);
        return p;
    }

    static Pixels IceBlock()
    {
        var p = new Pixels();
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
            p[x, y] = Color.Lerp(Hex("#7FC4E8"), Hex("#D8F2FF"), Fbm(x, y, 3, 3, 81) * 0.9f + y / (float)Size * 0.15f);
        // діагональні відблиски
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            int d = Mathf.Abs((x + y) % 64 - 32);
            if (d < 3) p.Blend(x, y, Color.white, 0.35f * (1f - d / 3f));
        }
        for (int i = 0; i < 4; i++) Crack(p, 20 + i * 27, 30 + (i * 37) % 70, 40, 82 + i, Hex("#5E9CC4"));
        p.Bevel(0, 0, Size, Size, 7, 0.45f, 0.3f);
        return p;
    }

    static Pixels MossyStone()
    {
        var p = new Pixels();
        FillNoise(p, Hex("#2E3328"), Hex("#454A3C"), 16, 91);
        DrawBlocks(p, 2, 4, 4, Hex("#7D8070"), 0.14f, true, 92);
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            float m = Fbm(x, y, 6, 3, 93);
            if (m > 0.56f) p.Blend(x, y, Color.Lerp(Hex("#3E7A2E"), Hex("#77B544"), Fbm(x, y, 32, 1, 94)), Mathf.Clamp01((m - 0.56f) * 8f));
        }
        p.EdgeShade(4, 0.22f);
        return p;
    }

    static Pixels DarkBrick()
    {
        var p = new Pixels();
        FillNoise(p, Hex("#1E1A24"), Hex("#2E2836"), 16, 101);
        DrawBricks(p, rows: 4, brickWidth: 64, mortar: 4, Hex("#5B4A72"), variation: 0.15f, seed: 102);
        p.EdgeShade(4, 0.25f);
        return p;
    }

    static Pixels HayBale()
    {
        var p = new Pixels();
        var rnd = new System.Random(111);
        FillNoise(p, Hex("#B8902F"), Hex("#E2C25A"), 8, 112);
        for (int i = 0; i < 1400; i++)
        {
            int x = rnd.Next(Size), y = rnd.Next(Size), len = 6 + rnd.Next(10);
            bool horizontal = rnd.NextDouble() < 0.7;
            Color c = rnd.NextDouble() < 0.5 ? Hex("#F3DC86") : Hex("#8E6A1F");
            for (int k = 0; k < len; k++) p.Blend(horizontal ? x + k : x + k / 4, horizontal ? y + k / 5 : y + k, c, 0.45f);
        }
        // дві мотузки
        foreach (int cx in new[] { Size / 3, Size * 2 / 3 })
            for (int y = 0; y < Size; y++)
            for (int x = cx - 4; x <= cx + 4; x++)
                p[x, y] = Color.Lerp(Hex("#7A3B1E"), Hex("#B0603A"), 1f - Mathf.Abs(x - cx) / 4f) * (0.9f + ((y / 4) % 2) * 0.1f);
        p.EdgeShade(5, 0.25f);
        return p;
    }

    static Pixels CrackedStone()
    {
        var p = new Pixels();
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
            p[x, y] = Color.Lerp(Hex("#8A8378"), Hex("#B5AEA1"), Fbm(x, y, 4, 4, 121));
        Crack(p, 30, 90, 90, 122, Hex("#3B352E"));
        Crack(p, 90, 40, 80, 123, Hex("#3B352E"));
        Crack(p, 64, 64, 60, 124, Hex("#3B352E"));
        p.Bevel(0, 0, Size, Size, 9, 0.3f, 0.38f);
        return p;
    }

    static Pixels MetalCrate()
    {
        var p = new Pixels();
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
            p[x, y] = Color.Lerp(Hex("#4E5A66"), Hex("#6C7A88"), Fbm(x, y, 4, 2, 131));
        // жовто-чорні смуги по верху й низу
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            if (y > 18 && y < Size - 19) continue;
            p[x, y] = ((x + y) / 10) % 2 == 0 ? Hex("#F2C230") : Hex("#22252A");
        }
        p.Bevel(0, 0, Size, 19, 3, 0.25f, 0.35f);
        p.Bevel(0, Size - 19, Size, 19, 3, 0.25f, 0.35f);
        // ребра жорсткості
        for (int i = 0; i < 3; i++) p.Bevel(28 + i * 26, 22, 18, Size - 44, 3, 0.25f, 0.35f);
        foreach (var (x, y) in new[] { (9, 9), (Size - 10, 9), (9, Size - 10), (Size - 10, Size - 10) }) Rivet(p, x, y, 3f);
        p.EdgeShade(3, 0.3f);
        return p;
    }

    static Pixels GiftBox()
    {
        var p = new Pixels();
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            Color c = Color.Lerp(Hex("#C42B3B"), Hex("#E8485A"), Fbm(x, y, 4, 2, 141));
            if (((x / 16) + (y / 16)) % 2 == 0) c *= 0.93f;
            c.a = 1f; p[x, y] = c;
        }
        // стрічка хрестом
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            int dx = Mathf.Abs(x - Size / 2), dy = Mathf.Abs(y - Size / 2);
            int d = Mathf.Min(dx, dy);
            if (d < 10) p[x, y] = Color.Lerp(Hex("#F7D154"), Hex("#C99A1E"), d / 10f);
        }
        p.Disc(Size / 2, Size / 2, 13f, Hex("#E9B933"), 1f);
        p.Disc(Size / 2 - 3, Size / 2 + 3, 5f, Color.white, 0.4f);
        p.EdgeShade(5, 0.3f);
        return p;
    }

    static Pixels StoneTiles()
    {
        var p = new Pixels();
        FillNoise(p, Hex("#4C4A47"), Hex("#5E5B57"), 16, 151);
        DrawBlocks(p, 2, 2, 4, Hex("#A39E95"), 0.08f, false, 152);
        p.EdgeShade(3, 0.18f);
        return p;
    }

    static Pixels Sand()
    {
        var p = new Pixels();
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            float ripple = Mathf.Sin((y + Fbm(x, y, 4, 2, 161) * 30f) * 0.35f) * 0.05f;
            p[x, y] = Color.Lerp(Hex("#D9B877"), Hex("#F0D9A0"), Fbm(x, y, 8, 3, 162) * 0.8f + ripple + 0.1f);
        }
        var rnd = new System.Random(163);
        for (int i = 0; i < 400; i++) p.Blend(rnd.Next(Size), rnd.Next(Size), rnd.NextDouble() < 0.5 ? Hex("#B8924F") : Color.white, 0.5f);
        p.EdgeShade(3, 0.15f);
        return p;
    }

    static Pixels Snow()
    {
        var p = new Pixels();
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
            p[x, y] = Color.Lerp(Hex("#C9D8E8"), Hex("#F7FBFF"), Fbm(x, y, 4, 4, 171));
        var rnd = new System.Random(172);
        for (int i = 0; i < 140; i++) p.Blend(rnd.Next(Size), rnd.Next(Size), Color.white, 0.9f);
        for (int i = 0; i < 25; i++) { int x = rnd.Next(Size), y = rnd.Next(Size); p.Disc(x, y, 2f, Hex("#AFC3DA"), 0.5f); }
        p.EdgeShade(3, 0.14f);
        return p;
    }

    static Pixels WoodPlanks()
    {
        var p = new Pixels();
        const int plank = 32;
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            int row = y / plank;
            float grain = Noise(x * 1.2f / Size + row * 5.3f, y * 14f / Size, 1000, 181);
            p[x, y] = Color.Lerp(Hex("#7C5230"), Hex("#B07B4A"), grain * 0.8f + row % 2 * 0.1f);
        }
        for (int row = 0; row < Size / plank; row++)
        {
            int seam = (row * 53 + 20) % Size;
            p.Bevel(0, row * plank, Size, plank, 3, 0.18f, 0.3f);
            for (int y = row * plank; y < row * plank + plank; y++) p.Blend(seam, y, Hex("#3D2513"), 0.8f);
            Rivet(p, (seam + 8) % Size, row * plank + plank / 2, 1.6f);
        }
        return p;
    }

    // ==================================================================
    // Оточення арени (море, скелі) — Assets/Textures/Environment
    // ==================================================================

    const string EnvironmentFolder = "Assets/Textures/Environment";

    [MenuItem("Bomberman/Generate Environment Textures")]
    public static void GenerateEnvironment()
    {
        Directory.CreateDirectory(EnvironmentFolder);
        string water = WriteTo(EnvironmentFolder, "water", Water());
        string cliff = WriteTo(EnvironmentFolder, "cliff", Cliff());
        AssetDatabase.Refresh();
        ConfigureImporter(water);
        ConfigureImporter(cliff);
        Debug.Log("TileTextureGenerator: згенеровано текстури оточення в " + EnvironmentFolder);
    }

    static Pixels Water()
    {
        var p = new Pixels();
        Color deep = Hex("#1F5FB8"), light = Hex("#3C8FE0");
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            float n = Fbm(x, y, 4, 3, 71);
            // хвилі: періодичні смуги, викривлені шумом (безшовно)
            float wave = Mathf.Sin((y / (float)Size) * Mathf.PI * 2f * 6f + n * 5f);
            Color c = Color.Lerp(deep, light, n * 0.7f + 0.15f);
            if (wave > 0.82f) c = Color.Lerp(c, Hex("#9CD3FF"), (wave - 0.82f) / 0.18f * 0.8f);
            p[x, y] = c;
        }
        var rnd = new System.Random(72);
        for (int i = 0; i < 40; i++) // відблиски
        {
            int x = rnd.Next(Size), y = rnd.Next(Size), len = 2 + rnd.Next(4);
            for (int k = 0; k < len; k++) p.Blend(x + k, y, Color.white, 0.55f);
        }
        return p;
    }

    static Pixels Cliff()
    {
        var p = new Pixels();
        FillNoise(p, Hex("#5E5248"), Hex("#7C6D60"), 8, 81);
        // горизонтальні шари породи з тріщинами
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            float layer = Mathf.Sin(y * 0.22f + Fbm(x, y, 4, 2, 82) * 7f);
            if (layer > 0.9f) p.Blend(x, y, Hex("#3E352E"), 0.6f);
            else if (layer < -0.85f) p.Blend(x, y, Hex("#A39282"), 0.35f);
        }
        var rnd = new System.Random(83);
        for (int i = 0; i < 18; i++) // камінці
        {
            int x = rnd.Next(Size), y = rnd.Next(Size);
            float r = 3f + (float)rnd.NextDouble() * 6f;
            p.Disc(x, y, r, Color.Lerp(Hex("#6B5E53"), Hex("#8E7E70"), (float)rnd.NextDouble()), 0.7f);
            p.Blend(x - 1, y + 1, Color.white, 0.2f);
        }
        return p;
    }

    static Pixels FragileBrick()
    {
        var p = new Pixels();
        FillNoise(p, Hex("#5E4636"), Hex("#7A5E4A"), 16, 61);
        DrawBricks(p, rows: 4, brickWidth: 64, mortar: 4, Hex("#D27A45"), variation: 0.1f, seed: 63);

        // тріщини: випадкові ламані від кількох точок
        var rnd = new System.Random(65);
        Color crack = Hex("#3A2216");
        for (int i = 0; i < 7; i++)
        {
            float x = rnd.Next(Size), y = rnd.Next(Size);
            float angle = (float)rnd.NextDouble() * Mathf.PI * 2f;
            int length = 25 + rnd.Next(35);
            for (int k = 0; k < length; k++)
            {
                angle += ((float)rnd.NextDouble() - 0.5f) * 0.9f;
                x += Mathf.Cos(angle);
                y += Mathf.Sin(angle);
                int ix = Mathf.RoundToInt(x), iy = Mathf.RoundToInt(y);
                p[ix, iy] = crack;
                p.Blend(ix + 1, iy, crack, 0.35f);
                p.Blend(ix, iy + 1, Color.white, 0.15f);

                if (rnd.NextDouble() < 0.06) // відгалуження
                {
                    float bx = x, by = y, ba = angle + (rnd.NextDouble() < 0.5 ? 1f : -1f);
                    for (int b = 0; b < 8; b++)
                    {
                        bx += Mathf.Cos(ba); by += Mathf.Sin(ba);
                        p.Blend(Mathf.RoundToInt(bx), Mathf.RoundToInt(by), crack, 0.8f);
                    }
                }
            }
        }

        // вибоїни
        for (int i = 0; i < 9; i++)
        {
            int x = rnd.Next(Size), y = rnd.Next(Size);
            p.Disc(x, y, 2.5f + (float)rnd.NextDouble() * 2.5f, Hex("#7A4428"), 0.55f);
        }

        p.EdgeShade(4, 0.2f);
        return p;
    }

    // ==================================================================
    // Спільні шматки
    // ==================================================================

    /// <summary>Цегляна кладка: ряди зі зсувом на пів цеглини, кожна цеглина трохи іншого кольору.</summary>
    static void DrawBricks(Pixels p, int rows, int brickWidth, int mortar, Color brick, float variation, int seed)
    {
        var rnd = new System.Random(seed);
        int rowHeight = Size / rows;
        for (int row = 0; row < rows; row++)
        for (int col = -1; col < Size / brickWidth + 1; col++)
        {
            int x0 = col * brickWidth + (row % 2) * brickWidth / 2 + mortar / 2;
            int y0 = row * rowHeight + mortar / 2;
            int w = brickWidth - mortar, h = rowHeight - mortar;

            Color c0 = brick * (1f + ((float)rnd.NextDouble() * 2f - 1f) * variation);
            c0.a = 1f;
            for (int y = y0; y < y0 + h; y++)
            for (int x = x0; x < x0 + w; x++)
            {
                float n = (Fbm(x, y, 16, 2, seed + 1) - 0.5f) * 0.22f + (Fbm(x, y, 64, 1, seed + 2) - 0.5f) * 0.1f;
                Color c = c0 * (1f + n);
                c.a = 1f;
                p[x, y] = c;
            }
            p.Bevel(x0, y0, w, h, 3, 0.22f, 0.3f);
        }
    }

    static void FillNoise(Pixels p, Color a, Color b, int cells, int seed)
    {
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
            p[x, y] = Color.Lerp(a, b, Fbm(x, y, cells, 2, seed));
    }

    // ==================================================================
    // Полотно
    // ==================================================================

    /// <summary>Пікселі тайла. Координати загортаються по краях, тож малюнок безшовний.</summary>
    class Pixels
    {
        public readonly Color[] data = new Color[Size * Size];

        public Color this[int x, int y]
        {
            get => data[Wrap(y) * Size + Wrap(x)];
            set => data[Wrap(y) * Size + Wrap(x)] = value;
        }

        public void Blend(int x, int y, Color c, float amount) => this[x, y] = Color.Lerp(this[x, y], c, amount);

        public void Disc(int cx, int cy, float r, Color c, float amount)
        {
            int ir = Mathf.CeilToInt(r);
            for (int y = -ir; y <= ir; y++)
            for (int x = -ir; x <= ir; x++)
            {
                float d = Mathf.Sqrt(x * x + y * y);
                if (d <= r) Blend(cx + x, cy + y, c, amount * Mathf.Clamp01(r - d + 0.5f));
            }
        }

        /// <summary>Об'єм прямокутника: світло зверху-зліва, тінь знизу-справа (y=0 — низ текстури).</summary>
        public void Bevel(int x0, int y0, int w, int h, int size, float light, float dark)
        {
            for (int y = y0; y < y0 + h; y++)
            for (int x = x0; x < x0 + w; x++)
            {
                int toLeft = x - x0, toRight = x0 + w - 1 - x;
                int toBottom = y - y0, toTop = y0 + h - 1 - y;
                int lit = Mathf.Min(toLeft, toTop);
                int shade = Mathf.Min(toRight, toBottom);

                if (lit < size && lit <= shade) Blend(x, y, Color.white, light * (1f - lit / (float)size));
                else if (shade < size) Blend(x, y, Color.black, dark * (1f - shade / (float)size));
            }
        }

        /// <summary>Затемнення по краю тайла, щоб сусідні тайли читались окремо.</summary>
        public void EdgeShade(int size, float amount)
        {
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                int d = Mathf.Min(Mathf.Min(x, Size - 1 - x), Mathf.Min(y, Size - 1 - y));
                if (d < size) Blend(x, y, Color.black, amount * (1f - d / (float)size));
            }
        }
    }

    // ==================================================================
    // Шум
    // ==================================================================

    static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / (float)0xFFFFFF;
        }
    }

    /// <summary>Згладжений value-шум із періодом period (для безшовності).</summary>
    static float Noise(float x, float y, int period, int seed)
    {
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3f - 2f * fx);
        fy = fy * fy * (3f - 2f * fy);

        float a = Hash(Mod(x0, period), Mod(y0, period), seed);
        float b = Hash(Mod(x0 + 1, period), Mod(y0, period), seed);
        float c = Hash(Mod(x0, period), Mod(y0 + 1, period), seed);
        float d = Hash(Mod(x0 + 1, period), Mod(y0 + 1, period), seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
    }

    /// <summary>Кілька октав шуму; cells — скільки «плям» на ширину тайла в першій октаві.</summary>
    static float Fbm(int px, int py, int cells, int octaves, int seed)
    {
        float sum = 0f, amplitude = 0.5f, norm = 0f;
        for (int o = 0; o < octaves; o++)
        {
            float u = px / (float)Size * cells, v = py / (float)Size * cells;
            sum += Noise(u, v, cells, seed + o * 31) * amplitude;
            norm += amplitude;
            amplitude *= 0.5f;
            cells *= 2;
        }
        return sum / norm;
    }

    // ==================================================================
    // Файли
    // ==================================================================

    static string WriteTo(string dir, string name, Pixels p)
    {
        string path = $"{dir}/{name}.png";
        var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        tex.SetPixels(p.data);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        return path;
    }

    static string Write(string folder, string name, Pixels p)
    {
        string dir = $"{Root}/{folder}";
        Directory.CreateDirectory(dir);
        string path = $"{dir}/{name}.png";
        var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        tex.SetPixels(p.data);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        return path;
    }

    static void ConfigureImporter(string path)
    {
        if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) return;
        importer.textureType = TextureImporterType.Default;
        importer.sRGBTexture = true;
        importer.mipmapEnabled = true;
        importer.filterMode = FilterMode.Bilinear;
        importer.anisoLevel = 4;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.SaveAndReimport();
    }

    static int Wrap(int v) => ((v % Size) + Size) % Size;
    static int Mod(int v, int m) => ((v % m) + m) % m;
    static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.magenta;
}
