using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

[NoAutoStaticsCleanup]
public class SeaportLevelGenerator : MonoBehaviour
{
    public const int MapGeneratorVersion = 1;
    public const int MainRoomWidthCells = 144;
    public const int BossRoomWidthCells = 28;
    public const int MainRoomHeightCells = 50;
    public const int BossRoomHeightCells = 14;
    public const int FloorTopY = -13;
    public const int DoorHeightCells = 4;
    public const int MinimumStructureClearanceCells = 4;
    private const float MinimumFlyingEnemySpawnGapCells = MinimumStructureClearanceCells * 2f;
    private const double FlyingEnemySpawnChance = 0.42;
    private const double IncreasedEnemySpawnChance = 0.78;
    private static bool hasRetrySeed;
    private static int retrySeed;

    [SerializeField] private Grid grid;
    [SerializeField] private Tilemap terrain;
    [SerializeField] private Tile leftCapTile;
    [SerializeField] private Tile centerCapTile;
    [SerializeField] private Tile rightCapTile;
    [SerializeField] private Tile leftWallTile;
    [SerializeField] private Tile fillWallTile;
    [SerializeField] private Tile rightWallTile;
    [SerializeField] private Tile leftBaseTile;
    [SerializeField] private Tile fillBaseTile;
    [SerializeField] private Tile rightBaseTile;
    [SerializeField] private GameObject playerPrefab;
    [SerializeField] private GameObject patrolEnemyPrefab;
    [SerializeField] private GameObject fastPatrolEnemyPrefab;
    [SerializeField] private GameObject shooterEnemyPrefab;
    [SerializeField] private GameObject flyerEnemyPrefab;
    [SerializeField] private GameObject bossPrefab;
    [SerializeField] private AudioClip doorCloseClip;
    [SerializeField] private AudioClip mainRoomMusicClip;
    [SerializeField] private AudioClip bossRoomMusicClip;
    [SerializeField] private AudioClip buttonClickClip;
    [SerializeField] private AudioClip victoryMusicClip;
    [SerializeField] private Sprite healthBarSprite;
    [SerializeField] private Sprite playerFullHealthSprite;
    [SerializeField] private Sprite playerEmptyHealthSprite;
    [SerializeField] private Sprite[] runTimerDigitSprites;
    [SerializeField] private Sprite cursorSprite;
    [SerializeField] private Sprite controlsFrameSprite;
    [SerializeField] private Font pauseMenuFont;

    private readonly Dictionary<Vector3Int, TileBase> generatedTiles = new Dictionary<Vector3Int, TileBase>();
    private readonly List<SurfacePoint> enemySurfaces = new List<SurfacePoint>();
    private readonly List<RectInt> mainStructures = new List<RectInt>();
    private PlayerLocomotion player;
    private SeaportBoss boss;
    private EnemyPatrol bossGuard;
    private SeaportHealthHud healthHud;

    public int CurrentSeed { get; private set; }

    public static void ClearRetrySeed()
    {
        hasRetrySeed = false;
    }

    public void RetryCurrentRun()
    {
        if (!DailyRankingSession.IsRankedRun)
        {
            retrySeed = CurrentSeed;
            hasRetrySeed = true;
        }

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void StartNewRun()
    {
        DailyRankingSession.Clear();
        retrySeed = unchecked((int)DateTime.UtcNow.Ticks);
        if (retrySeed == CurrentSeed)
        {
            retrySeed = unchecked(CurrentSeed + 1);
        }

        hasRetrySeed = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private int MainRoomLeftX => -(MainRoomWidthCells + BossRoomWidthCells) / 2;
    private int MainRoomRightX => MainRoomLeftX + MainRoomWidthCells;
    private int BossRoomRightX => MainRoomRightX + BossRoomWidthCells;
    private float TileSize => grid != null ? grid.cellSize.x : 0.5f;

    private enum StructureType
    {
        Platform,
        Block,
        Column
    }

    private struct SurfacePoint
    {
        public float x;
        public float y;
        public int widthCells;
        public bool inBossRoom;
        public RectInt structureBounds;
    }

    private struct EnemySpawnCandidate
    {
        public SurfacePoint surface;
        public int choice;
    }

    public bool Configure(Grid terrainGrid, Tilemap terrainMap, Tile[] tiles, GameObject playerObject,
        GameObject patrolPrefab, GameObject fastPatrolPrefab, GameObject shooterPrefab, GameObject flyerPrefab,
        GameObject bossObject, AudioClip gateCloseClip, AudioClip mainMusicClip, AudioClip encounterMusicClip,
        Sprite barSprite, Sprite playerFullSprite, Sprite playerEmptySprite, Font menuFont,
        AudioClip menuButtonClickClip, AudioClip winMusicClip, Sprite[] timerDigits, Sprite uiCursor,
        Sprite controlsFrame)
    {
        var changed = grid != terrainGrid || terrain != terrainMap || playerPrefab != playerObject ||
                      patrolEnemyPrefab != patrolPrefab || fastPatrolEnemyPrefab != fastPatrolPrefab ||
                      shooterEnemyPrefab != shooterPrefab ||
                      flyerEnemyPrefab != flyerPrefab || bossPrefab != bossObject || doorCloseClip != gateCloseClip ||
                      mainRoomMusicClip != mainMusicClip || bossRoomMusicClip != encounterMusicClip ||
                      buttonClickClip != menuButtonClickClip || victoryMusicClip != winMusicClip ||
                      healthBarSprite != barSprite || playerFullHealthSprite != playerFullSprite ||
                      playerEmptyHealthSprite != playerEmptySprite ||
                      !AreSpritesEqual(runTimerDigitSprites, timerDigits) || cursorSprite != uiCursor ||
                      controlsFrameSprite != controlsFrame || pauseMenuFont != menuFont;
        grid = terrainGrid;
        terrain = terrainMap;
        if (tiles != null && tiles.Length >= 13)
        {
            changed |= leftCapTile != tiles[0] || centerCapTile != tiles[1] || rightCapTile != tiles[2] ||
                       leftWallTile != tiles[5] || fillWallTile != tiles[6] || rightWallTile != tiles[7] ||
                       leftBaseTile != tiles[10] || fillBaseTile != tiles[11] || rightBaseTile != tiles[12];
            leftCapTile = tiles[0];
            centerCapTile = tiles[1];
            rightCapTile = tiles[2];
            leftWallTile = tiles[5];
            fillWallTile = tiles[6];
            rightWallTile = tiles[7];
            leftBaseTile = tiles[10];
            fillBaseTile = tiles[11];
            rightBaseTile = tiles[12];
        }

        playerPrefab = playerObject;
        patrolEnemyPrefab = patrolPrefab;
        fastPatrolEnemyPrefab = fastPatrolPrefab;
        shooterEnemyPrefab = shooterPrefab;
        flyerEnemyPrefab = flyerPrefab;
        bossPrefab = bossObject;
        doorCloseClip = gateCloseClip;
        mainRoomMusicClip = mainMusicClip;
        bossRoomMusicClip = encounterMusicClip;
        buttonClickClip = menuButtonClickClip;
        victoryMusicClip = winMusicClip;
        healthBarSprite = barSprite;
        playerFullHealthSprite = playerFullSprite;
        playerEmptyHealthSprite = playerEmptySprite;
        runTimerDigitSprites = timerDigits;
        cursorSprite = uiCursor;
        controlsFrameSprite = controlsFrame;
        pauseMenuFont = menuFont;
        return changed;
    }

    private static bool AreSpritesEqual(Sprite[] first, Sprite[] second)
    {
        if (ReferenceEquals(first, second))
        {
            return true;
        }

        if (first == null || second == null || first.Length != second.Length)
        {
            return false;
        }

        for (var i = 0; i < first.Length; i++)
        {
            if (first[i] != second[i])
            {
                return false;
            }
        }

        return true;
    }

    private IEnumerator Start()
    {
        if (grid == null || terrain == null || !HasRequiredTiles())
        {
            enabled = false;
            yield break;
        }

        if (DailyRankingSession.IsRankedRun &&
            DailyRankingSession.GeneratorVersion != MapGeneratorVersion)
        {
            Debug.LogError("The daily challenge uses a different map generator version.");
            enabled = false;
            yield break;
        }

        CurrentSeed = DailyRankingSession.IsRankedRun
            ? DailyRankingSession.Seed
            : hasRetrySeed ? retrySeed : unchecked((int)DateTime.UtcNow.Ticks);
        hasRetrySeed = false;
        var random = new System.Random(CurrentSeed);
        BuildRoomShells();
        GenerateMainRoom(random);
        GenerateBossRoom(random);
        ApplyGeneratedTiles();
        SynchronizeTerrainPhysics();
        yield return new WaitForFixedUpdate();
        SpawnPlayer();
        SpawnEnemies(random);
        SpawnBoss();
        ConfigureBackground();
        ConfigureCamera();
        CreateHealthHud();
        CreateGate();
        DailyRankingSession.StartAttempt();
    }

    private void SynchronizeTerrainPhysics()
    {
        var tilemapCollider = terrain.GetComponent<TilemapCollider2D>();
        tilemapCollider?.ProcessTilemapChanges();

        var compositeCollider = grid.GetComponent<CompositeCollider2D>();
        compositeCollider?.GenerateGeometry();
        Physics2D.SyncTransforms();
    }

    private bool HasRequiredTiles()
    {
        return leftCapTile != null && centerCapTile != null && rightCapTile != null &&
               leftWallTile != null && fillWallTile != null && rightWallTile != null &&
               leftBaseTile != null && fillBaseTile != null && rightBaseTile != null;
    }

    private void BuildRoomShells()
    {
        generatedTiles.Clear();
        enemySurfaces.Clear();
        mainStructures.Clear();

        var mainCeilingY = FloorTopY + MainRoomHeightCells;
        var bossCeilingY = FloorTopY + BossRoomHeightCells;
        var totalWidth = BossRoomRightX - MainRoomLeftX;
        AddHorizontalSurface(MainRoomLeftX, totalWidth, FloorTopY, leftCapTile, centerCapTile, rightCapTile);
        AddBodyRow(MainRoomLeftX, totalWidth, FloorTopY - 1, leftWallTile, fillWallTile, rightWallTile);
        AddBodyRow(MainRoomLeftX, totalWidth, FloorTopY - 2, leftBaseTile, fillBaseTile, rightBaseTile);
        AddRoomShell(MainRoomLeftX, MainRoomRightX, mainCeilingY, true, true);
        AddRoomShell(MainRoomRightX, BossRoomRightX, bossCeilingY, false, false);
    }

    private void AddRoomShell(int leftX, int rightX, int ceilingY, bool openingOnRight, bool includeLeftWall)
    {
        var width = rightX - leftX;
        if (includeLeftWall)
        {
            AddRoomSide(leftX, FloorTopY + 1, ceilingY, false);
        }

        AddRoomSide(rightX - 2, FloorTopY + 1, ceilingY, openingOnRight);

        AddHorizontalSurface(leftX, width, ceilingY, leftBaseTile, fillBaseTile, rightBaseTile);
        AddBodyRow(leftX, width, ceilingY + 1, leftWallTile, fillWallTile, rightWallTile);
    }

    private void AddRoomSide(int leftX, int firstY, int endY, bool hasDoorOpening)
    {
        for (var y = firstY; y < endY; y++)
        {
            if (hasDoorOpening && y < FloorTopY + 1 + DoorHeightCells)
            {
                continue;
            }

            var left = y == endY - 1 ? leftCapTile : y == firstY ? leftBaseTile : leftWallTile;
            var right = y == endY - 1 ? rightCapTile : y == firstY ? rightBaseTile : rightWallTile;
            SetTile(new Vector3Int(leftX, y, 0), left);
            SetTile(new Vector3Int(leftX + 1, y, 0), right);
        }
    }

    private void GenerateMainRoom(System.Random random)
    {
        var types = new[]
        {
            StructureType.Platform,
            StructureType.Block,
            StructureType.Column,
            (StructureType)random.Next(0, 3),
            (StructureType)random.Next(0, 3),
            (StructureType)random.Next(0, 3),
            (StructureType)random.Next(0, 3),
            (StructureType)random.Next(0, 3),
            (StructureType)random.Next(0, 3),
            (StructureType)random.Next(0, 3),
            (StructureType)random.Next(0, 3),
            (StructureType)random.Next(0, 3),
            (StructureType)random.Next(0, 3),
            (StructureType)random.Next(0, 3)
        };
        Shuffle(types, random);

        var usableStart = MainRoomLeftX + 12;
        var usableEnd = MainRoomRightX - 10;
        GenerateComplexMainStructures(random, usableStart, usableEnd);
        GenerateLargeMainStructures(random, usableStart, usableEnd);

        var slotWidth = (usableEnd - usableStart) / types.Length;
        for (var i = 0; i < types.Length; i++)
        {
            var slotStart = usableStart + i * slotWidth;
            var slotEnd = i == types.Length - 1 ? usableEnd : slotStart + slotWidth;
            AddMainStructure(types[i], slotStart, slotEnd, random);
        }

        GenerateAdditionalMainPlatforms(random, usableStart, usableEnd);
        GenerateBoundaryMainStructures(random);
    }

    private void GenerateComplexMainStructures(System.Random random, int usableStart, int usableEnd)
    {
        var patterns = new[]
        {
            new[] { "110000000000", "110000000000", "111100000000", "111100000000", "111111000000", "111111000000", "111111110000", "111111110000", "111111111111", "111111111111" },
            new[] { "1111111111", "1111111111", "1111111111", "1110000000", "1110000000", "1110000000", "1110000000", "1110000000", "1110000000" },
            new[] { "1110000000", "1110000000", "1110000000", "1110000000", "1110000000", "1111111111", "1111111111", "1111111111", "1111111111", "1111111111" },
            new[] { "1111110000", "1111111100", "1111111110", "1111111111", "1111111111", "1111111111", "1111111111", "1111111110", "1111111100", "1111110000" },
            new[] { "00011100000", "00011100000", "00011100000", "00011100000", "00011100000", "11111111111", "11111111111", "11111111111", "11111111111" },
            new[] { "110000000000", "111100000000", "111111000000", "001111110000", "000011111100", "000000111111" }
        };

        const int requiredPatternCount = 4;
        var requiredAnchors = new[] { 0, 1, 2, 3 };
        Shuffle(requiredAnchors, random);
        for (var patternIndex = 0; patternIndex < patterns.Length; patternIndex++)
        {
            var pattern = patterns[patternIndex];
            var width = pattern[0].Length;
            var height = pattern.Length;
            var shape = new bool[width, height];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    shape[x, y] = pattern[y][x] == '1';
                }
            }

            var flipHorizontally = random.Next(2) == 0;
            var anchor = patternIndex < requiredPatternCount
                ? requiredAnchors[patternIndex]
                : random.Next(4);
            var innerLeft = MainRoomLeftX + 2;
            var innerRight = MainRoomRightX - 2;
            var ceilingY = FloorTopY + MainRoomHeightCells;
            var minimumSideStructureBottomY = FloorTopY + 1 + MinimumStructureClearanceCells;
            var maximumSideStructureTopY = ceilingY - MinimumStructureClearanceCells;
            for (var attempt = 0; attempt < 60; attempt++)
            {
                var x = anchor switch
                {
                    1 => innerLeft,
                    2 => innerRight - width,
                    _ => random.Next(usableStart, usableEnd - width + 1)
                };
                var bottomY = anchor switch
                {
                    0 => FloorTopY + 1,
                    1 or 2 => random.Next(minimumSideStructureBottomY,
                        maximumSideStructureTopY - height + 1),
                    _ => ceilingY - height
                };
                var bounds = new RectInt(x, bottomY, width, height);
                if (!IsSeparatedFromExistingStructures(bounds))
                {
                    continue;
                }

                mainStructures.Add(bounds);
                AddComplexStructureTiles(x, bottomY, shape, flipHorizontally);
                AddComplexStructureSurfaces(x, bottomY, shape, flipHorizontally);
                break;
            }
        }
    }

    private void AddComplexStructureTiles(int leftX, int bottomY, bool[,] shape, bool flipped)
    {
        var width = shape.GetLength(0);
        var height = shape.GetLength(1);
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                if (!IsShapeCellOccupied(shape, x, y, flipped))
                {
                    continue;
                }

                Tile tile;
                if (!IsShapeCellOccupied(shape, x, y + 1, flipped))
                {
                    tile = GetShapeContourTile(shape, x, y, flipped, true);
                }
                else if (!IsShapeCellOccupied(shape, x, y - 1, flipped))
                {
                    tile = GetShapeContourTile(shape, x, y, flipped, false);
                }
                else if (!IsShapeCellOccupied(shape, x - 1, y, flipped))
                {
                    tile = leftWallTile;
                }
                else if (!IsShapeCellOccupied(shape, x + 1, y, flipped))
                {
                    tile = rightWallTile;
                }
                else
                {
                    tile = fillWallTile;
                }

                SetTile(new Vector3Int(leftX + x, bottomY + y, 0), tile);
            }
        }
    }

    private void AddComplexStructureSurfaces(int leftX, int bottomY, bool[,] shape, bool flipped)
    {
        var width = shape.GetLength(0);
        var height = shape.GetLength(1);
        for (var y = 0; y < height; y++)
        {
            var x = 0;
            while (x < width)
            {
                if (!IsShapeTopCell(shape, x, y, flipped))
                {
                    x++;
                    continue;
                }

                var runStart = x;
                while (x < width && IsShapeTopCell(shape, x, y, flipped))
                {
                    x++;
                }

                var runWidth = x - runStart;
                enemySurfaces.Add(new SurfacePoint
                {
                    x = (leftX + runStart + runWidth * 0.5f) * TileSize,
                    y = (bottomY + y + 1f) * TileSize,
                    widthCells = runWidth,
                    inBossRoom = false,
                    structureBounds = new RectInt(leftX, bottomY, width, height)
                });
            }
        }
    }

    private Tile GetShapeContourTile(bool[,] shape, int x, int y, bool flipped, bool top)
    {
        var leftIsContour = !IsShapeContourCell(shape, x - 1, y, flipped, top);
        var rightIsContour = !IsShapeContourCell(shape, x + 1, y, flipped, top);
        if (leftIsContour && rightIsContour)
        {
            return centerCapTile;
        }

        if (top)
        {
            return leftIsContour ? leftCapTile : rightIsContour ? rightCapTile : centerCapTile;
        }

        return leftIsContour ? leftBaseTile : rightIsContour ? rightBaseTile : fillBaseTile;
    }

    private bool IsShapeContourCell(bool[,] shape, int x, int y, bool flipped, bool top)
    {
        return IsShapeCellOccupied(shape, x, y, flipped) &&
               !IsShapeCellOccupied(shape, x, y + (top ? 1 : -1), flipped);
    }

    private bool IsShapeTopCell(bool[,] shape, int x, int y, bool flipped)
    {
        return IsShapeContourCell(shape, x, y, flipped, true);
    }

    private bool IsShapeCellOccupied(bool[,] shape, int x, int y, bool flipped)
    {
        var width = shape.GetLength(0);
        var height = shape.GetLength(1);
        if (x < 0 || x >= width || y < 0 || y >= height)
        {
            return false;
        }

        return shape[flipped ? width - 1 - x : x, y];
    }

    private void GenerateLargeMainStructures(System.Random random, int usableStart, int usableEnd)
    {
        var types = new[]
        {
            StructureType.Platform,
            StructureType.Platform,
            StructureType.Platform,
            StructureType.Platform,
            StructureType.Column,
            StructureType.Column,
            StructureType.Column,
            StructureType.Column
        };
        var columnsAnchoredToCeiling = new[] { false, true, false, true };
        Shuffle(types, random);
        Shuffle(columnsAnchoredToCeiling, random);
        var columnIndex = 0;
        foreach (var type in types)
        {
            var anchoredToCeiling = type == StructureType.Column && columnsAnchoredToCeiling[columnIndex++];
            for (var attempt = 0; attempt < 40; attempt++)
            {
                var width = type == StructureType.Platform ? random.Next(14, 22) : 3;
                var height = type == StructureType.Platform ? 2 : random.Next(20, 30);
                var x = random.Next(usableStart, usableEnd - width + 1);
                var ceilingY = FloorTopY + MainRoomHeightCells;
                var bottomY = anchoredToCeiling ? ceilingY - height : FloorTopY + 1;
                var topY = type == StructureType.Platform
                    ? random.Next(FloorTopY + 8, FloorTopY + MainRoomHeightCells - 5)
                    : bottomY + height - 1;
                var structure = new RectInt(x, type == StructureType.Platform ? topY - 1 : bottomY,
                    width, height);
                if (!IsSeparatedFromExistingStructures(structure))
                {
                    continue;
                }

                mainStructures.Add(structure);
                if (type == StructureType.Platform)
                {
                    AddThinPlatform(x, width, topY);
                }
                else
                {
                    AddBoundaryColumn(x, bottomY, bottomY + height, leftCapTile, rightCapTile,
                        leftWallTile, rightWallTile, leftBaseTile, rightBaseTile);
                }

                if (!anchoredToCeiling)
                {
                    enemySurfaces.Add(new SurfacePoint
                    {
                        x = (x + width * 0.5f) * TileSize,
                        y = (topY + 1f) * TileSize,
                        widthCells = width,
                        inBossRoom = false,
                        structureBounds = structure
                    });
                }

                break;
            }
        }
    }

    private void GenerateAdditionalMainPlatforms(System.Random random, int usableStart, int usableEnd)
    {
        const int additionalPlatformCount = 58;
        for (var i = 0; i < additionalPlatformCount; i++)
        {
            for (var attempt = 0; attempt < 50; attempt++)
            {
                var width = random.Next(6, 11);
                var x = random.Next(usableStart, usableEnd - width + 1);
                var topY = random.Next(FloorTopY + 8, FloorTopY + MainRoomHeightCells - 5);
                var platform = new RectInt(x, topY - 1, width, 2);
                if (!IsSeparatedFromExistingStructures(platform))
                {
                    continue;
                }

                mainStructures.Add(platform);
                AddThinPlatform(x, width, topY);
                enemySurfaces.Add(new SurfacePoint
                {
                    x = (x + width * 0.5f) * TileSize,
                    y = (topY + 1f) * TileSize,
                    widthCells = width,
                    inBossRoom = false,
                    structureBounds = platform
                });
                break;
            }
        }
    }

    private void GenerateBoundaryMainStructures(System.Random random)
    {
        var innerLeft = MainRoomLeftX + 2;
        var innerRight = MainRoomRightX - 2;
        var ceilingY = FloorTopY + MainRoomHeightCells;

        for (var side = 0; side < 2; side++)
        {
            var width = side == 0 ? random.Next(4, 7) : 4;
            var x = side == 0 ? innerLeft : innerRight - width;
            for (var attempt = 0; attempt < 80; attempt++)
            {
                var topY = random.Next(FloorTopY + 7, ceilingY - 5);
                var bounds = new RectInt(x, topY - 1, width, 2);
                if (!IsSeparatedFromExistingStructures(bounds))
                {
                    continue;
                }

                mainStructures.Add(bounds);
                AddThinPlatform(x, width, topY);
                enemySurfaces.Add(new SurfacePoint
                {
                    x = (x + width * 0.5f) * TileSize,
                    y = (topY + 1f) * TileSize,
                    widthCells = width,
                    inBossRoom = false,
                    structureBounds = bounds
                });
                break;
            }
        }

        for (var attempt = 0; attempt < 80; attempt++)
        {
            const int width = 2;
            var height = random.Next(5, 10);
            var x = random.Next(innerLeft + 4, innerRight - width - 4);
            var bottomY = ceilingY - height;
            var bounds = new RectInt(x, bottomY, width, height);
            if (!IsSeparatedFromExistingStructures(bounds))
            {
                continue;
            }

            mainStructures.Add(bounds);
            AddBoundaryColumn(x, bottomY, ceilingY, leftCapTile, rightCapTile,
                leftWallTile, rightWallTile, leftBaseTile, rightBaseTile);
            break;
        }
    }

    private void AddMainStructure(StructureType type, int slotStart, int slotEnd, System.Random random)
    {
        var width = type == StructureType.Platform ? random.Next(6, 10) : type == StructureType.Block
            ? random.Next(3, 7)
            : 2;
        width = Mathf.Min(width, slotEnd - slotStart - MinimumStructureClearanceCells);
        var availableOffset = Mathf.Max(0, slotEnd - slotStart - width - MinimumStructureClearanceCells);
        var x = slotStart + random.Next(availableOffset + 1);
        var height = type == StructureType.Platform ? 2 : type == StructureType.Block
            ? random.Next(3, 7)
            : random.Next(8, 15);
        var bottomY = FloorTopY + 1;
        var topY = type == StructureType.Platform
            ? random.Next(FloorTopY + 6, FloorTopY + MainRoomHeightCells - 4)
            : bottomY + height - 1;
        var structure = new RectInt(x, type == StructureType.Platform ? topY - 1 : bottomY,
            width, type == StructureType.Platform ? 2 : height);

        if (!IsSeparatedFromExistingStructures(structure))
        {
            return;
        }

        mainStructures.Add(structure);
        if (type == StructureType.Platform)
        {
            AddThinPlatform(x, width, topY);
        }
        else if (type == StructureType.Block)
        {
            AddBlock(x, width, bottomY, height);
        }
        else
        {
            AddBoundaryColumn(x, bottomY, bottomY + height, leftCapTile, rightCapTile,
                leftWallTile, rightWallTile, leftBaseTile, rightBaseTile);
        }

        enemySurfaces.Add(new SurfacePoint
        {
            x = (x + width * 0.5f) * TileSize,
            y = (topY + 1f) * TileSize,
            widthCells = width,
            inBossRoom = false,
            structureBounds = structure
        });
    }

    private bool IsSeparatedFromExistingStructures(RectInt candidate)
    {
        if (!HasValidRoomBoundaryContact(candidate))
        {
            return false;
        }

        var expandedCandidate = new RectInt(candidate.xMin - MinimumStructureClearanceCells,
            candidate.yMin - MinimumStructureClearanceCells,
            candidate.width + MinimumStructureClearanceCells * 2,
            candidate.height + MinimumStructureClearanceCells * 2);
        foreach (var existing in mainStructures)
        {
            if (expandedCandidate.Overlaps(existing))
            {
                return false;
            }
        }

        return true;
    }

    private bool HasValidRoomBoundaryContact(RectInt structure)
    {
        var innerLeft = MainRoomLeftX + 2;
        var innerRight = MainRoomRightX - 2;
        var ceilingY = FloorTopY + MainRoomHeightCells;
        if (structure.xMin < innerLeft || structure.xMax > innerRight ||
            structure.yMin < FloorTopY + 1 || structure.yMax > ceilingY)
        {
            return false;
        }

        var touchedBoundaries = 0;
        if (structure.xMin == innerLeft)
        {
            touchedBoundaries++;
        }

        if (structure.xMax == innerRight)
        {
            touchedBoundaries++;
        }

        if (structure.yMin == FloorTopY + 1)
        {
            touchedBoundaries++;
        }

        if (structure.yMax == ceilingY)
        {
            touchedBoundaries++;
        }

        return touchedBoundaries <= 1;
    }

    private void GenerateBossRoom(System.Random random)
    {
        if (random.Next(2) == 0)
        {
            return;
        }

        var safeStart = MainRoomRightX + 7;
        var usableEnd = BossRoomRightX - 7;
        var width = random.Next(4, 7);
        var x = random.Next(safeStart, usableEnd - width + 1);
        var ceilingY = FloorTopY + BossRoomHeightCells;
        var topY = random.Next(FloorTopY + 6, ceilingY - 5);
        AddThinPlatform(x, width, topY);
        enemySurfaces.Add(new SurfacePoint
        {
            x = (x + width * 0.5f) * TileSize,
            y = (topY + 1f) * TileSize,
            widthCells = width,
            inBossRoom = true,
            structureBounds = new RectInt(x, topY - 1, width, 2)
        });
    }

    private void AddBlock(int leftX, int width, int bottomY, int height)
    {
        var topY = bottomY + height - 1;
        AddBodyRow(leftX, width, bottomY, leftBaseTile, fillBaseTile, rightBaseTile);
        for (var y = bottomY + 1; y < topY; y++)
        {
            AddBodyRow(leftX, width, y, leftWallTile, fillWallTile, rightWallTile);
        }

        AddHorizontalSurface(leftX, width, topY, leftCapTile, centerCapTile, rightCapTile);
    }

    private void AddBoundaryColumn(int leftX, int firstY, int endY, Tile leftCap, Tile rightCap,
        Tile leftSide, Tile rightSide, Tile leftBottom, Tile rightBottom)
    {
        for (var y = firstY; y < endY; y++)
        {
            var left = y == endY - 1 ? leftCap : y == firstY ? leftBottom : leftSide;
            var right = y == endY - 1 ? rightCap : y == firstY ? rightBottom : rightSide;
            SetTile(new Vector3Int(leftX, y, 0), left);
            SetTile(new Vector3Int(leftX + 1, y, 0), right);
        }
    }

    private void AddThinPlatform(int leftX, int width, int topY)
    {
        AddHorizontalSurface(leftX, width, topY, leftCapTile, centerCapTile, rightCapTile);
        AddBodyRow(leftX, width, topY - 1, leftBaseTile, fillBaseTile, rightBaseTile);
    }

    private void AddHorizontalSurface(int leftX, int width, int y, Tile left, Tile middle, Tile right)
    {
        for (var x = 0; x < width; x++)
        {
            SetTile(new Vector3Int(leftX + x, y, 0), x == 0 ? left : x == width - 1 ? right : middle);
        }
    }

    private void AddBodyRow(int leftX, int width, int y, Tile left, Tile middle, Tile right)
    {
        for (var x = 0; x < width; x++)
        {
            SetTile(new Vector3Int(leftX + x, y, 0), x == 0 ? left : x == width - 1 ? right : middle);
        }
    }

    private void SetTile(Vector3Int position, Tile tile)
    {
        if (tile != null)
        {
            generatedTiles[position] = tile;
        }
    }

    private void ApplyGeneratedTiles()
    {
        terrain.ClearAllTiles();
        foreach (var tile in generatedTiles)
        {
            terrain.SetTile(tile.Key, tile.Value);
        }

        terrain.CompressBounds();
        terrain.RefreshAllTiles();
    }

    private void SpawnPlayer()
    {
        player = FindAnyObjectByType<PlayerLocomotion>();
        if (player == null && playerPrefab != null)
        {
            player = Instantiate(playerPrefab).GetComponent<PlayerLocomotion>();
        }

        if (player == null)
        {
            return;
        }

        var spawnX = (MainRoomLeftX + 4.5f) * TileSize;
        PlaceOnSurface(player.transform, player.GetComponent<BoxCollider2D>(), spawnX,
            (FloorTopY + 1f) * TileSize);
        var playerBody = player.GetComponent<Rigidbody2D>();
        if (playerBody != null)
        {
            playerBody.linearVelocity = Vector2.zero;
        }
    }

    private void SpawnEnemies(System.Random random)
    {
        var enemyBounds = new List<Bounds>();
        var flyingEnemyBounds = new List<Bounds>();
        var flyerCandidates = new List<EnemySpawnCandidate>();
        var groundEnemyCandidates = new List<EnemySpawnCandidate>();
        var ceilingY = (FloorTopY + MainRoomHeightCells) * TileSize;
        foreach (var surface in enemySurfaces)
        {
            if (surface.inBossRoom || random.NextDouble() > IncreasedEnemySpawnChance ||
                surface.x < (MainRoomLeftX + 12) * TileSize || surface.y >= ceilingY)
            {
                continue;
            }

            var surfaceFlyerChance = FlyingEnemySpawnChance * (surface.widthCells < 4 ? 0.5 : 1.0 / 3.0);
            int choice;
            if (random.NextDouble() < surfaceFlyerChance / IncreasedEnemySpawnChance)
            {
                choice = 2;
            }
            else
            {
                choice = surface.widthCells < 4 ? 1 : random.Next(2);
            }

            var candidate = new EnemySpawnCandidate { surface = surface, choice = choice };
            (choice == 2 ? flyerCandidates : groundEnemyCandidates).Add(candidate);
        }

        foreach (var candidate in flyerCandidates)
        {
            SpawnEnemy(candidate, random, enemyBounds, flyingEnemyBounds, ceilingY);
        }

        foreach (var candidate in groundEnemyCandidates)
        {
            SpawnEnemy(candidate, random, enemyBounds, flyingEnemyBounds, ceilingY);
        }
    }

    private void SpawnEnemy(EnemySpawnCandidate candidate, System.Random random, List<Bounds> enemyBounds,
        List<Bounds> flyingEnemyBounds, float ceilingY)
    {
        var surface = candidate.surface;
        var prefab = candidate.choice == 0 ? patrolEnemyPrefab : candidate.choice == 1
            ? shooterEnemyPrefab
            : flyerEnemyPrefab;
        if (prefab == null)
        {
            return;
        }

        var isFlying = candidate.choice == 2;
        var prefabCollider = prefab.GetComponent<BoxCollider2D>();
        if (isFlying && prefabCollider == null)
        {
            return;
        }

        Bounds bounds = default;
        if (prefabCollider != null)
        {
            bounds = GetSpawnBounds(prefabCollider, prefab.transform, surface.x, surface.y);
            if (bounds.max.y >= ceilingY ||
                !HasEnemySpawnClearance(bounds, isFlying, surface, enemyBounds, flyingEnemyBounds))
            {
                return;
            }
        }

        var enemy = Instantiate(prefab, transform);
        var collider = enemy.GetComponent<BoxCollider2D>();
        PlaceOnSurface(enemy.transform, collider, surface.x, surface.y);
        if (collider != null)
        {
            bounds = GetColliderBounds(collider);
            enemyBounds.Add(bounds);
        }

        if (isFlying && collider != null)
        {
            flyingEnemyBounds.Add(bounds);
        }

        var patrol = enemy.GetComponent<EnemyPatrol>();
        if (patrol != null)
        {
            patrol.SetInitialDirection(random.Next(2) == 0 ? -1 : 1);
        }
    }

    private Bounds GetSpawnBounds(BoxCollider2D collider, Transform prefabTransform, float x, float surfaceY)
    {
        var scale = Vector3.Scale(prefabTransform.localScale, transform.lossyScale);
        var width = collider.size.x * Mathf.Abs(scale.x);
        var height = collider.size.y * Mathf.Abs(scale.y);
        var center = new Vector3(x + collider.offset.x * scale.x, surfaceY + height * 0.5f, 0f);
        return new Bounds(center, new Vector3(width, height, 0f));
    }

    private Bounds GetColliderBounds(BoxCollider2D collider)
    {
        var colliderTransform = collider.transform;
        var center = colliderTransform.TransformPoint(collider.offset);
        var scale = colliderTransform.lossyScale;
        var size = new Vector3(collider.size.x * Mathf.Abs(scale.x),
            collider.size.y * Mathf.Abs(scale.y), 0f);
        return new Bounds(center, size);
    }

    private bool HasEnemySpawnClearance(Bounds candidate, bool isFlying, SurfacePoint surface,
        List<Bounds> existingEnemies, List<Bounds> existingFlyers)
    {
        var requiredGap = TileSize * MinimumFlyingEnemySpawnGapCells;
        var existingBounds = isFlying ? existingEnemies : existingFlyers;
        foreach (var existing in existingBounds)
        {
            if (!HasSpawnGap(candidate, existing, requiredGap))
            {
                return false;
            }
        }

        if (isFlying)
        {
            foreach (var structure in mainStructures)
            {
                if (structure == surface.structureBounds)
                {
                    continue;
                }

                if (!HasSpawnGap(candidate, GetStructureWorldBounds(structure), requiredGap))
                {
                    return false;
                }
            }
        }

        return true;
    }

    private bool HasSpawnGap(Bounds candidate, Bounds existing, float requiredGap)
    {
        var horizontalGap = Mathf.Max(0f,
            Mathf.Max(existing.min.x - candidate.max.x, candidate.min.x - existing.max.x));
        var verticalGap = Mathf.Max(0f,
            Mathf.Max(existing.min.y - candidate.max.y, candidate.min.y - existing.max.y));
        return horizontalGap * horizontalGap + verticalGap * verticalGap >= requiredGap * requiredGap;
    }

    private Bounds GetStructureWorldBounds(RectInt structure)
    {
        var center = new Vector3((structure.xMin + structure.xMax) * 0.5f * TileSize,
            (structure.yMin + structure.yMax) * 0.5f * TileSize, 0f);
        var size = new Vector3(structure.width * TileSize, structure.height * TileSize, 0f);
        return new Bounds(center, size);
    }

    private void SpawnBoss()
    {
        var existingBoss = FindAnyObjectByType<SeaportBoss>();
        if (existingBoss != null)
        {
            Destroy(existingBoss.gameObject);
        }

        if (bossPrefab == null)
        {
            return;
        }

        var bossX = (BossRoomRightX - 4.5f) * TileSize;
        boss = Instantiate(bossPrefab, transform).GetComponent<SeaportBoss>();
        if (boss != null)
        {
            PlaceOnSurface(boss.transform, boss.GetComponent<BoxCollider2D>(), bossX,
                (FloorTopY + 1f) * TileSize);
        }

        if (fastPatrolEnemyPrefab == null)
        {
            return;
        }

        var guardX = bossX - 1.25f * TileSize;
        var guard = Instantiate(fastPatrolEnemyPrefab, transform);
        bossGuard = guard.GetComponent<EnemyPatrol>();
        var bossCollider = boss != null ? boss.GetComponent<BoxCollider2D>() : null;
        var guardCollider = guard.GetComponent<BoxCollider2D>();
        if (bossCollider != null && guardCollider != null)
        {
            var bossHalfWidth = bossCollider.size.x * Mathf.Abs(bossCollider.transform.lossyScale.x) * 0.5f;
            var guardHalfWidth = guardCollider.size.x * Mathf.Abs(guardCollider.transform.lossyScale.x) * 0.5f;
            guardX = bossX - bossHalfWidth - guardHalfWidth - TileSize * 0.15f;
        }

        PlaceOnSurface(guard.transform, guard.GetComponent<BoxCollider2D>(), guardX,
            (FloorTopY + 1f) * TileSize);
        if (bossGuard != null)
        {
            bossGuard.SetInitialDirection(-1);
            bossGuard.SetMovementActive(false);
        }
    }

    private void ConfigureCamera()
    {
        if (player == null)
        {
            return;
        }

        var camera = Camera.main;
        if (camera == null)
        {
            return;
        }

        var roomCamera = camera.GetComponent<SeaportRoomCamera>();
        if (roomCamera == null)
        {
            roomCamera = camera.gameObject.AddComponent<SeaportRoomCamera>();
        }

        var bossRoomBounds = GetRoomBounds(MainRoomRightX - 2, BossRoomRightX, BossRoomHeightCells);
        bossRoomBounds.center += Vector3.up * TileSize * 0.5f;
        var mainRoomBounds = GetRoomBounds(MainRoomLeftX, MainRoomRightX, MainRoomHeightCells);
        mainRoomBounds.center += Vector3.up * TileSize;
        roomCamera.Initialize(player.transform, mainRoomBounds, bossRoomBounds,
            GetRoomZoomBounds(MainRoomRightX - 2, BossRoomRightX, BossRoomHeightCells));
    }

    private void CreateGate()
    {
        var gateObject = new GameObject("Boss Room Gate");
        gateObject.transform.SetParent(transform, false);
        gateObject.transform.position = new Vector3((MainRoomRightX - 1f) * TileSize,
            (FloorTopY + 1f + DoorHeightCells * 0.5f) * TileSize, 0f);

        var gate = gateObject.AddComponent<BossRoomGate>();
        var audioPlayer = gateObject.AddComponent<SeaportAudio>();
        audioPlayer.SetDoorCloseClip(doorCloseClip);
        audioPlayer.SetMusicClips(mainRoomMusicClip, bossRoomMusicClip, victoryMusicClip);
        var trigger = gateObject.AddComponent<BoxCollider2D>();
        trigger.isTrigger = true;
        trigger.size = new Vector2(1.4f, DoorHeightCells * TileSize);
        trigger.offset = new Vector2(1.5f * TileSize, 0f);

        var blockerObject = new GameObject("Door Blocker");
        blockerObject.transform.SetParent(gateObject.transform, false);
        var blocker = blockerObject.AddComponent<BoxCollider2D>();
        blocker.size = new Vector2(2f * TileSize, DoorHeightCells * TileSize);
        blocker.enabled = false;
        var doorVisual = new GameObject("Door Visual");
        doorVisual.transform.SetParent(gateObject.transform, false);
        var renderer = doorVisual.AddComponent<SpriteRenderer>();
        renderer.sprite = fillWallTile.sprite;
        renderer.sortingOrder = 2;
        if (renderer.sprite != null)
        {
            var spriteSize = renderer.sprite.bounds.size;
            doorVisual.transform.localScale = new Vector3(blocker.size.x / spriteSize.x,
                blocker.size.y / spriteSize.y, 1f);
        }

        renderer.enabled = false;
        var cameraController = Camera.main != null ? Camera.main.GetComponent<SeaportRoomCamera>() : null;
        gate.Configure(blocker, renderer, boss, bossGuard, cameraController, healthHud,
            healthHud != null ? healthHud.GetComponent<VictoryMenu>() : null);
    }

    private void CreateHealthHud()
    {
        if (player == null)
        {
            return;
        }

        var hudObject = new GameObject("Seaport Health HUD", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(SeaportHealthHud), typeof(PauseMenu));
        hudObject.transform.SetParent(transform, false);
        healthHud = hudObject.GetComponent<SeaportHealthHud>();
        healthHud.Configure(player.GetComponent<Health>(), boss != null ? boss.GetComponent<Health>() : null,
            bossGuard != null ? bossGuard.GetComponent<Health>() : null, healthBarSprite, playerFullHealthSprite,
            playerEmptyHealthSprite, runTimerDigitSprites, cursorSprite, pauseMenuFont);
        var playerHealth = player.GetComponent<Health>();
        var pauseMenu = hudObject.GetComponent<PauseMenu>();
        SeaportMenuAudio.Configure(buttonClickClip);
        pauseMenu.Configure(player.GetComponent<PlayerInputHandler>(), pauseMenuFont, playerHealth, this,
            controlsFrameSprite);
        hudObject.AddComponent<DeathMenu>().Configure(player.GetComponent<PlayerAnimation>(), this,
            pauseMenu, pauseMenuFont);
        hudObject.AddComponent<VictoryMenu>().Configure(playerHealth,
            player.GetComponent<PlayerInputHandler>(), pauseMenu, healthHud, pauseMenuFont);
    }

    private void ConfigureBackground()
    {
        var background = transform.Find("Seaport Background");
        var renderer = background != null ? background.GetComponent<SpriteRenderer>() : null;
        if (renderer == null || renderer.sprite == null)
        {
            return;
        }

        var camera = Camera.main;
        var aspect = camera != null ? camera.aspect : 16f / 9f;
        var mainBounds = GetRoomBounds(MainRoomLeftX, MainRoomRightX, MainRoomHeightCells);
        var bossBounds = GetRoomBounds(MainRoomRightX - 2, BossRoomRightX, BossRoomHeightCells);
        var mainOrtho = Mathf.Max(mainBounds.extents.y, mainBounds.extents.x / aspect);
        var bossOrtho = Mathf.Max(bossBounds.extents.y, bossBounds.extents.x / aspect);
        SetBackgroundSize(renderer, mainBounds.center, 2f * mainOrtho * aspect, 2f * mainOrtho);

        var bossBackground = transform.Find("Seaport Boss Background");
        var bossRenderer = bossBackground != null ? bossBackground.GetComponent<SpriteRenderer>() : null;
        if (bossRenderer == null)
        {
            bossBackground = Instantiate(renderer.gameObject, transform).transform;
            bossBackground.name = "Seaport Boss Background";
            bossRenderer = bossBackground.GetComponent<SpriteRenderer>();
        }

        if (bossRenderer != null)
        {
            bossRenderer.sortingOrder = renderer.sortingOrder;
            SetBackgroundSize(bossRenderer, bossBounds.center, 2f * bossOrtho * aspect, 2f * bossOrtho);
        }
    }

    private static void SetBackgroundSize(SpriteRenderer renderer, Vector3 center, float width, float height)
    {
        var spriteSize = renderer.sprite.bounds.size;
        var scale = renderer.transform.localScale;
        scale.x = width / spriteSize.x;
        scale.y = height / spriteSize.y;
        renderer.transform.localScale = scale;
        renderer.transform.position = new Vector3(center.x, center.y, renderer.transform.position.z);
    }

    private Bounds GetRoomBounds(int leftX, int rightX, int roomHeight)
    {
        var left = leftX * TileSize;
        var right = rightX * TileSize;
        var bottom = (FloorTopY - 2.5f) * TileSize;
        var top = (FloorTopY + roomHeight + 1.5f) * TileSize;
        return new Bounds(new Vector3((left + right) * 0.5f, (bottom + top) * 0.5f, 0f),
            new Vector3(right - left, top - bottom, 0f));
    }

    private Bounds GetRoomZoomBounds(int leftX, int rightX, int roomHeight)
    {
        var left = leftX * TileSize;
        var right = rightX * TileSize;
        var bottom = (FloorTopY + 1f) * TileSize;
        var top = (FloorTopY + roomHeight + 1f) * TileSize;
        return new Bounds(new Vector3((left + right) * 0.5f, (bottom + top) * 0.5f, 0f),
            new Vector3(right - left, top - bottom, 0f));
    }

    private void PlaceOnSurface(Transform objectTransform, BoxCollider2D collider, float x, float surfaceY)
    {
        var scaleY = Mathf.Abs(objectTransform.lossyScale.y);
        var offsetY = collider == null ? 0f : collider.offset.y * scaleY;
        var halfHeight = collider == null ? 0f : collider.size.y * scaleY * 0.5f;
        objectTransform.position = new Vector3(x, surfaceY - offsetY + halfHeight, objectTransform.position.z);
    }

    private void Shuffle<T>(IList<T> items, System.Random random)
    {
        for (var i = items.Count - 1; i > 0; i--)
        {
            var j = random.Next(i + 1);
            var item = items[i];
            items[i] = items[j];
            items[j] = item;
        }
    }
}