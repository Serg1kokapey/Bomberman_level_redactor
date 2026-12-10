using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

/// <summary>Юніт-тести ігрової логіки (EditMode): пошук шляху, вибух, перевірка рівня, історія змін, формат рівня.</summary>
public class AStarPathfinderTests
{
    readonly AStarPathfinder finder = new AStarPathfinder();
    readonly List<Vector2Int> path = new List<Vector2Int>();

    [Test]
    public void StraightLine_ShortestPathLength()
    {
        bool found = finder.FindPath(7, 7, new Vector2Int(0, 0), new Vector2Int(6, 0), c => true, path);
        Assert.IsTrue(found);
        Assert.AreEqual(6, path.Count);
        Assert.AreEqual(new Vector2Int(6, 0), path[path.Count - 1]);
    }

    [Test]
    public void WallOnTheWay_PathGoesAround()
    {
        // вертикальна стіна x = 2, прохід лише зверху (y = 4)
        bool Walkable(Vector2Int c) => !(c.x == 2 && c.y < 4);
        bool found = finder.FindPath(5, 5, new Vector2Int(0, 0), new Vector2Int(4, 0), Walkable, path);
        Assert.IsTrue(found);
        Assert.AreEqual(12, path.Count);            // 4 вгору, 4 вправо, 4 вниз
        foreach (var c in path) Assert.IsTrue(Walkable(c));
    }

    [Test]
    public void GoalWalledOff_ReturnsFalse()
    {
        bool Walkable(Vector2Int c) => c.x != 2;
        Assert.IsFalse(finder.FindPath(5, 5, new Vector2Int(0, 0), new Vector2Int(4, 4), Walkable, path));
        Assert.AreEqual(0, path.Count);
    }

    [Test]
    public void StartEqualsGoal_EmptyPath()
    {
        Assert.IsTrue(finder.FindPath(5, 5, new Vector2Int(1, 1), new Vector2Int(1, 1), c => true, path));
        Assert.AreEqual(0, path.Count);
    }
}

public class ExplosionCalculatorTests
{
    GameObject go;
    GridManager grid;

    [SetUp]
    public void SetUp()
    {
        go = new GameObject("TestGrid");
        grid = go.AddComponent<GridManager>();
        grid.Init(9, 9);
    }

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(go);

    [Test]
    public void EmptyField_CrossOfFourRays()
    {
        var blast = ExplosionCalculator.Calculate(grid, new Vector2Int(4, 4), 2);
        Assert.AreEqual(4 * 2 + 1, blast.Count);   // 4r + 1 клітинок
    }

    [Test]
    public void Wall_StopsTheRay()
    {
        grid.Place(5, 4, CellType.Wall);
        var blast = ExplosionCalculator.Calculate(grid, new Vector2Int(4, 4), 3);
        Assert.IsFalse(blast.Exists(b => b.cell.x >= 5 && b.cell.y == 4));
    }

    [Test]
    public void Breakable_IsHitButAbsorbsFire()
    {
        grid.Place(5, 4, CellType.Breakable);
        var blast = ExplosionCalculator.Calculate(grid, new Vector2Int(4, 4), 3);
        Assert.IsTrue(blast.Exists(b => b.cell == new Vector2Int(5, 4)));
        Assert.IsFalse(blast.Exists(b => b.cell == new Vector2Int(6, 4)));
    }

    [Test]
    public void OtherBomb_InZone_ForChainReaction()
    {
        grid.Place(4, 6, CellType.Bomb);
        var blast = ExplosionCalculator.Calculate(grid, new Vector2Int(4, 4), 2);
        Assert.IsTrue(blast.Exists(b => b.cell == new Vector2Int(4, 6)));
    }
}

public class LevelValidatorTests
{
    static EditorLevel OpenLevel()
    {
        var level = new EditorLevel(7, 7);
        for (int x = 0; x < 7; x++)
        for (int y = 0; y < 7; y++)
            if (x == 0 || y == 0 || x == 6 || y == 6) level.Set(new Vector2Int(x, y), EditorCell.Wall("w"));
        level.Set(new Vector2Int(1, 1), EditorCell.Spawn());
        level.Set(new Vector2Int(5, 5), EditorCell.Exit(null));
        return level;
    }

    static void WallAround(EditorLevel level, Vector2Int c)
    {
        foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
            if (level.InBounds(c + d)) level.Set(c + d, EditorCell.Wall("w"));
    }

    [Test]
    public void OpenLevel_IsValid() => Assert.IsTrue(LevelValidator.Validate(OpenLevel()).IsValid);

    [Test]
    public void BreakableBlocks_DoNotCutThePath()
    {
        var level = OpenLevel();
        for (int y = 1; y < 6; y++) level.Set(new Vector2Int(3, y), EditorCell.Breakable("b"));
        Assert.IsTrue(LevelValidator.Validate(level).IsValid);
    }

    [Test]
    public void SpawnWalledOff_IsInvalid()
    {
        var level = OpenLevel();
        WallAround(level, new Vector2Int(1, 1));
        var result = LevelValidator.Validate(level);
        Assert.IsFalse(result.IsValid);
        CollectionAssert.Contains(result.BadSpawns, new Vector2Int(1, 1));
    }

    [Test]
    public void EnemyWalledOff_IsInvalid()
    {
        var level = OpenLevel();
        level.Set(new Vector2Int(5, 1), EditorCell.Enemy(EnemyTypes.Wander));
        WallAround(level, new Vector2Int(5, 1));
        Assert.IsFalse(LevelValidator.Validate(level).IsValid);
    }

    [Test]
    public void NoSpawn_IsInvalid()
    {
        var level = OpenLevel();
        level.Set(new Vector2Int(1, 1), EditorCell.Empty);
        Assert.IsFalse(LevelValidator.Validate(level).IsValid);
    }
}

public class CommandHistoryTests
{
    readonly Vector2Int cell = new Vector2Int(2, 2);

    [Test]
    public void UndoRedo_RestoresCell()
    {
        var level = new EditorLevel(5, 5);
        var history = new CommandHistory();
        history.Execute(new SetCellCommand(level, cell, EditorCell.Wall("w")));
        Assert.AreEqual(EditorCellKind.Wall, level.Get(cell).kind);

        Assert.IsTrue(history.Undo());
        Assert.AreEqual(EditorCellKind.Empty, level.Get(cell).kind);

        Assert.IsTrue(history.Redo());
        Assert.AreEqual(EditorCellKind.Wall, level.Get(cell).kind);
    }

    [Test]
    public void NewAction_ClearsRedo()
    {
        var level = new EditorLevel(5, 5);
        var history = new CommandHistory();
        history.Execute(new SetCellCommand(level, cell, EditorCell.Wall("w")));
        history.Undo();
        Assert.IsTrue(history.CanRedo);
        history.Execute(new SetCellCommand(level, cell, EditorCell.Spawn()));
        Assert.IsFalse(history.CanRedo);
    }

    [Test]
    public void EmptyHistory_UndoReturnsFalse() => Assert.IsFalse(new CommandHistory().Undo());
}

public class LevelDataTests
{
    static LevelData Make(params string[] rows) => new LevelData { rows = rows };

    [Test]
    public void CorrectMap_NoError() => Assert.IsNull(Make("#####", "#...#", "#...#", "#...#", "#####").Validate());

    [Test]
    public void RowsOfDifferentLength_Error() => Assert.IsNotNull(Make("#####", "#..#", "#...#", "#...#", "#####").Validate());

    [Test]
    public void MapTooBig_Error()
    {
        var rows = new string[50];
        for (int i = 0; i < rows.Length; i++) rows[i] = new string('.', 50);
        Assert.IsNotNull(Make(rows).Validate());
    }

    [Test]
    public void EmptyRows_Error() => Assert.IsNotNull(Make().Validate());
}
