using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEditor.Tilemaps;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

[InitializeOnLoad]
public static class SeaportTilesetSetup
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";
    private const string TilesetPath = "Assets/Art/Enviroment/Tileset/Seaport/1 Tiles/Tileset.png";
    private const string WaterTilesPath = "Assets/Art/Enviroment/Tileset/Seaport/1 Tiles/WaterTiles.png";
    private const string DayBackgroundPath = "Assets/Art/Enviroment/Tileset/Seaport/3 Background/Day/Background.png";
    private const string TilesFolder = "Assets/Art/Enviroment/Tileset/Seaport/Tiles";
    private const string PaletteFolder = "Assets/Art/Enviroment/Tileset/Seaport/Palettes";
    private const string GridName = "Seaport Tilemap Grid";
    private const string TerrainMapName = "Seaport Terrain";
    private const string BackgroundObjectName = "Seaport Background";
    private const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";
    private const string NoFrictionMaterialPath = "Assets/Settings/PrototypeNoFriction.physicsMaterial2D";
    private const int PixelsPerTile = 32;
    private const int PixelsPerUnit = 64;
    private const float TileWorldSize = (float)PixelsPerTile / PixelsPerUnit;
    private const int MinimumPlatformClearancePlayerHeights = 2;
    private const float TileColliderExtrusion = 0f;
    private const float BackgroundReferenceOrthographicSize = 6.75f;

    static SeaportTilesetSetup()
    {
        EditorApplication.delayCall += SetupTileset;
    }

    private static void SetupTileset()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        if (ConfigureSpriteSheet(TilesetPath, "Tileset") ||
            ConfigureSpriteSheet(WaterTilesPath, "WaterTiles"))
        {
            EditorApplication.delayCall += SetupTileset;
            return;
        }

        var tilesetTiles = CreateTileAssets(TilesetPath, true);
        var waterTiles = CreateTileAssets(WaterTilesPath, false);
        if (tilesetTiles == null || waterTiles == null)
        {
            return;
        }

        AssetDatabase.SaveAssets();
        UpdateArena(tilesetTiles);
        DeleteStaleTileAssets(tilesetTiles, "Tileset_r");
        DeleteStaleTileAssets(waterTiles, "WaterTiles_r");
        EnsurePalette(tilesetTiles, "Seaport Tileset", "Tileset", 5, 4);
        EnsurePalette(waterTiles, "Seaport Water", "WaterTiles", 4, 10);
    }

    private static bool ConfigureSpriteSheet(string assetPath, string namePrefix)
    {
        var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        if (importer == null || texture == null)
        {
            Debug.LogError($"Seaport tileset texture could not be loaded: {assetPath}");
            return false;
        }

        if (texture.width % PixelsPerTile != 0 || texture.height % PixelsPerTile != 0)
        {
            Debug.LogError($"Seaport tileset dimensions must be divisible by {PixelsPerTile}: {assetPath}");
            return false;
        }

        var factories = new SpriteDataProviderFactories();
        factories.Init();
        var dataProvider = factories.GetSpriteEditorDataProviderFromObject(importer);
        if (dataProvider == null)
        {
            Debug.LogError($"Sprite data provider not found: {assetPath}");
            return false;
        }

        dataProvider.InitSpriteEditorDataProvider();
        var existingRects = dataProvider.GetSpriteRects();
        var existingByName = new Dictionary<string, SpriteRect>();
        foreach (var existingRect in existingRects)
        {
            if (!existingByName.ContainsKey(existingRect.name))
            {
                existingByName.Add(existingRect.name, existingRect);
            }
        }

        var columns = texture.width / PixelsPerTile;
        var rows = texture.height / PixelsPerTile;
        var desiredRects = new List<SpriteRect>(columns * rows);
        var rectsMatch = existingRects.Length == columns * rows;
        for (var row = 0; row < rows; row++)
        {
            for (var column = 0; column < columns; column++)
            {
                var name = $"{namePrefix}_r{row:00}_c{column:00}";
                var rect = new Rect(column * PixelsPerTile, row * PixelsPerTile, PixelsPerTile, PixelsPerTile);
                var spriteRect = new SpriteRect
                {
                    name = name,
                    rect = rect,
                    alignment = SpriteAlignment.Custom,
                    pivot = new Vector2(0.5f, 0.5f),
                    spriteID = existingByName.TryGetValue(name, out var existing)
                        ? existing.spriteID
                        : GUID.Generate()
                };

                desiredRects.Add(spriteRect);
                if (!existingByName.TryGetValue(name, out existing) || existing.rect != rect ||
                    existing.alignment != SpriteAlignment.Custom || existing.pivot != spriteRect.pivot)
                {
                    rectsMatch = false;
                }
            }
        }

        var settingsMatch = importer.textureType == TextureImporterType.Sprite &&
                            importer.spriteImportMode == SpriteImportMode.Multiple &&
                            importer.filterMode == FilterMode.Point && !importer.mipmapEnabled &&
                            importer.textureCompression == TextureImporterCompression.Uncompressed &&
                            Mathf.Approximately(importer.spritePixelsPerUnit, PixelsPerUnit);
        if (settingsMatch && rectsMatch)
        {
            return false;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.spritePixelsPerUnit = PixelsPerUnit;
        importer.alphaIsTransparency = true;
        dataProvider.SetSpriteRects(desiredRects.ToArray());
        dataProvider.Apply();
        importer.SaveAndReimport();
        Debug.Log($"Sliced {assetPath} into {columns}x{rows} non-overlapping {PixelsPerTile}px tiles at {PixelsPerUnit} PPU.");
        return true;
    }

    private static Dictionary<string, Tile> CreateTileAssets(string assetPath, bool solid)
    {
        var sprites = AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>().ToArray();
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        if (texture == null || sprites.Length != texture.width / PixelsPerTile * (texture.height / PixelsPerTile))
        {
            Debug.LogError($"Expected grid sprites are missing from {assetPath}. Refresh Unity and try again.");
            return null;
        }

        EnsureFolder(TilesFolder);
        var tiles = new Dictionary<string, Tile>(sprites.Length);
        var colliderType = solid ? Tile.ColliderType.Grid : Tile.ColliderType.None;
        foreach (var sprite in sprites)
        {
            var tilePath = $"{TilesFolder}/{sprite.name}.asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                tile.name = sprite.name;
                tile.sprite = sprite;
                tile.colliderType = colliderType;
                AssetDatabase.CreateAsset(tile, tilePath);
            }
            else if (tile.sprite != sprite || tile.colliderType != colliderType)
            {
                tile.sprite = sprite;
                tile.colliderType = colliderType;
                EditorUtility.SetDirty(tile);
            }

            tiles.Add(sprite.name, tile);
        }

        return tiles;
    }

    private static void EnsurePalette(Dictionary<string, Tile> tiles, string paletteName, string tilePrefix,
        int columns, int rows)
    {
        EnsureFolder(PaletteFolder);
        var palettePath = $"{PaletteFolder}/{paletteName}.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(palettePath) == null)
        {
            GridPaletteUtility.CreateNewPalette(PaletteFolder, paletteName, GridLayout.CellLayout.Rectangle,
                GridPalette.CellSizing.Manual, new Vector3(TileWorldSize, TileWorldSize, 1f),
                GridLayout.CellSwizzle.XYZ);
        }

        if (AssetDatabase.LoadAssetAtPath<GameObject>(palettePath) == null)
        {
            Debug.LogError($"Could not create the Seaport tile palette: {palettePath}");
            return;
        }

        var paletteRoot = PrefabUtility.LoadPrefabContents(palettePath);
        try
        {
            var changed = false;
            var grid = paletteRoot.GetComponent<Grid>();
            if (grid != null && (grid.cellSize != new Vector3(TileWorldSize, TileWorldSize, 1f) ||
                                 grid.cellGap != Vector3.zero))
            {
                grid.cellSize = new Vector3(TileWorldSize, TileWorldSize, 1f);
                grid.cellGap = Vector3.zero;
                changed = true;
            }

            var tilemap = paletteRoot.GetComponentInChildren<Tilemap>(true);
            if (tilemap == null)
            {
                Debug.LogError($"The Seaport palette has no Tilemap: {palettePath}");
                return;
            }

            var desiredCells = new Dictionary<Vector3Int, TileBase>(columns * rows);
            for (var row = 0; row < rows; row++)
            {
                for (var column = 0; column < columns; column++)
                {
                    var tileName = $"{tilePrefix}_r{row:00}_c{column:00}";
                    if (!tiles.TryGetValue(tileName, out var tile))
                    {
                        Debug.LogError($"A tile is missing from the source grid: {tileName}");
                        return;
                    }

                    desiredCells.Add(new Vector3Int(column, row, 0), tile);
                }
            }

            changed |= ApplyTerrainCells(tilemap, desiredCells);
            if (changed)
            {
                PrefabUtility.SaveAsPrefabAsset(paletteRoot, palettePath);
                Debug.Log($"Created {paletteName} in the source grid order ({columns}x{rows}); no cells overlap.");
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(paletteRoot);
        }
    }

    private static void DeleteStaleTileAssets(Dictionary<string, Tile> validTiles, string namePrefix)
    {
        var validNames = new HashSet<string>(validTiles.Keys);
        var tileGuids = AssetDatabase.FindAssets("t:Tile", new[] { TilesFolder });
        foreach (var tileGuid in tileGuids)
        {
            var path = AssetDatabase.GUIDToAssetPath(tileGuid);
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile != null && tile.name.StartsWith(namePrefix) && !validNames.Contains(tile.name))
            {
                AssetDatabase.DeleteAsset(path);
            }
        }
    }

    private static void UpdateArena(Dictionary<string, Tile> tiles)
    {
        var scene = SceneManager.GetSceneByPath(ScenePath);
        var openedForSetup = !scene.IsValid() || !scene.isLoaded;
        if (openedForSetup)
        {
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        }

        try
        {
            var arena = FindArena(scene);
            if (arena == null)
            {
                Debug.LogError("Prototype Arena root was not found in SampleScene.");
                return;
            }

            var changed = RemoveExperimentalGeometry(arena.transform);
            changed |= UpdateBackground(scene, arena.transform);
            var gridTransform = arena.transform.Find(GridName);
            if (gridTransform == null)
            {
                gridTransform = new GameObject(GridName).transform;
                gridTransform.SetParent(arena.transform, false);
                changed = true;
            }

            if (!gridTransform.gameObject.activeSelf)
            {
                gridTransform.gameObject.SetActive(true);
                changed = true;
            }

            var grid = gridTransform.GetComponent<Grid>();
            if (grid == null)
            {
                grid = gridTransform.gameObject.AddComponent<Grid>();
                changed = true;
            }

            var gridCellSize = new Vector3(TileWorldSize, TileWorldSize, 1f);
            if (grid.cellSize != gridCellSize || grid.cellGap != Vector3.zero ||
                gridTransform.localPosition != Vector3.zero || gridTransform.localRotation != Quaternion.identity ||
                gridTransform.localScale != Vector3.one)
            {
                grid.cellSize = gridCellSize;
                grid.cellGap = Vector3.zero;
                gridTransform.localPosition = Vector3.zero;
                gridTransform.localRotation = Quaternion.identity;
                gridTransform.localScale = Vector3.one;
                changed = true;
            }

            var body = gridTransform.GetComponent<Rigidbody2D>();
            if (body == null)
            {
                body = gridTransform.gameObject.AddComponent<Rigidbody2D>();
                changed = true;
            }

            if (body.bodyType != RigidbodyType2D.Static || !Mathf.Approximately(body.gravityScale, 0f))
            {
                body.bodyType = RigidbodyType2D.Static;
                body.gravityScale = 0f;
                changed = true;
            }

            var tilemapTransform = gridTransform.Find(TerrainMapName);
            if (tilemapTransform == null)
            {
                var tilemapObject = new GameObject(TerrainMapName, typeof(Tilemap), typeof(TilemapRenderer));
                tilemapObject.transform.SetParent(gridTransform, false);
                tilemapTransform = tilemapObject.transform;
                changed = true;
            }

            if (!tilemapTransform.gameObject.activeSelf)
            {
                tilemapTransform.gameObject.SetActive(true);
                changed = true;
            }

            var tilemap = tilemapTransform.GetComponent<Tilemap>();
            if (tilemap == null)
            {
                tilemap = tilemapTransform.gameObject.AddComponent<Tilemap>();
                changed = true;
            }

            var tilemapRenderer = tilemapTransform.GetComponent<TilemapRenderer>();
            if (tilemapRenderer == null)
            {
                tilemapRenderer = tilemapTransform.gameObject.AddComponent<TilemapRenderer>();
                changed = true;
            }

            var anchor = new Vector3(0.5f, 0.5f, 0f);
            if (tilemap.tileAnchor != anchor || tilemapRenderer.sortingOrder != -1 ||
                !tilemapRenderer.enabled || tilemapTransform.localPosition != Vector3.zero ||
                tilemapTransform.localRotation != Quaternion.identity || tilemapTransform.localScale != Vector3.one)
            {
                tilemap.tileAnchor = anchor;
                tilemapRenderer.sortingOrder = -1;
                tilemapRenderer.enabled = true;
                tilemapTransform.localPosition = Vector3.zero;
                tilemapTransform.localRotation = Quaternion.identity;
                tilemapTransform.localScale = Vector3.one;
                changed = true;
            }

            var tilemapCollider = tilemapTransform.GetComponent<TilemapCollider2D>();
            if (tilemapCollider == null)
            {
                tilemapCollider = tilemapTransform.gameObject.AddComponent<TilemapCollider2D>();
                changed = true;
            }

            if (!tilemapCollider.enabled || tilemapCollider.isTrigger)
            {
                tilemapCollider.enabled = true;
                tilemapCollider.isTrigger = false;
                changed = true;
            }

            if (!Mathf.Approximately(tilemapCollider.extrusionFactor, TileColliderExtrusion))
            {
                tilemapCollider.extrusionFactor = TileColliderExtrusion;
                changed = true;
            }

            var noFriction = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(NoFrictionMaterialPath);
            if (noFriction != null && tilemapCollider.sharedMaterial != noFriction)
            {
                tilemapCollider.sharedMaterial = noFriction;
                changed = true;
            }

            if (tilemapCollider.compositeOperation != Collider2D.CompositeOperation.Merge)
            {
                tilemapCollider.compositeOperation = Collider2D.CompositeOperation.Merge;
                changed = true;
            }

            var compositeCollider = gridTransform.GetComponent<CompositeCollider2D>();
            if (compositeCollider == null)
            {
                compositeCollider = gridTransform.gameObject.AddComponent<CompositeCollider2D>();
                changed = true;
            }

            if (!compositeCollider.enabled ||
                compositeCollider.geometryType != CompositeCollider2D.GeometryType.Polygons)
            {
                compositeCollider.enabled = true;
                compositeCollider.geometryType = CompositeCollider2D.GeometryType.Polygons;
                changed = true;
            }

            if (noFriction != null && compositeCollider.sharedMaterial != noFriction)
            {
                compositeCollider.sharedMaterial = noFriction;
                changed = true;
            }

            if (tilemapTransform.GetComponent<PatrolBoundary>() == null)
            {
                tilemapTransform.gameObject.AddComponent<PatrolBoundary>();
                changed = true;
            }

            var backgroundRenderer = arena.transform.Find(BackgroundObjectName)?.GetComponent<SpriteRenderer>();
            if (backgroundRenderer == null || backgroundRenderer.sprite == null)
            {
                Debug.LogError("The Seaport terrain could not be sized because its background sprite is missing.");
                return;
            }

            var desiredCells = BuildTerrainCells(tiles, backgroundRenderer, gridTransform);
            changed |= ApplyTerrainCells(tilemap, desiredCells);
            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene, ScenePath);
                Debug.Log($"Built the Seaport floor and platforms from {desiredCells.Count} aligned, unique tiles.");
            }
        }
        finally
        {
            if (openedForSetup)
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }

    private static bool UpdateBackground(Scene scene, Transform arena)
    {
        var sprite = AssetDatabase.LoadAllAssetsAtPath(DayBackgroundPath)
            .OfType<Sprite>()
            .FirstOrDefault(candidate => candidate.name == "Background_0");
        if (sprite == null)
        {
            Debug.LogError($"Seaport background sprite could not be loaded: {DayBackgroundPath}");
            return false;
        }

        var backgroundTransform = arena.Find(BackgroundObjectName);
        var changed = false;
        if (backgroundTransform == null)
        {
            backgroundTransform = new GameObject(BackgroundObjectName).transform;
            backgroundTransform.SetParent(arena, false);
            changed = true;
        }

        var spriteRenderer = backgroundTransform.GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
        {
            spriteRenderer = backgroundTransform.gameObject.AddComponent<SpriteRenderer>();
            changed = true;
        }

        if (spriteRenderer.sprite != sprite || spriteRenderer.sortingOrder != -10 ||
            spriteRenderer.color != Color.white)
        {
            spriteRenderer.sprite = sprite;
            spriteRenderer.sortingOrder = -10;
            spriteRenderer.color = Color.white;
            changed = true;
        }

        var camera = FindSceneCamera(scene);
        if (camera == null)
        {
            Debug.LogWarning("The Seaport background could not be aligned because the scene has no camera.");
            return changed;
        }

        if (camera.GetComponent<SeaportBackgroundCameraFitter>() == null)
        {
            camera.gameObject.AddComponent<SeaportBackgroundCameraFitter>();
            changed = true;
        }

        var bounds = sprite.bounds;
        var scale = camera.orthographic
            ? BackgroundReferenceOrthographicSize * 2f / bounds.size.y
            : 1f;
        var desiredScale = Vector3.one * scale;
        var centerOffset = bounds.center * scale;
        var desiredPosition = camera.transform.position +
                              camera.transform.forward * (camera.nearClipPlane + 1f) -
                              camera.transform.right * centerOffset.x -
                              camera.transform.up * centerOffset.y;

        if (camera.orthographic)
        {
            var backgroundWidth = bounds.size.x * scale;
            var backgroundHeight = bounds.size.y * scale;
            var fullScreenViewport = new Rect(0f, 0f, 1f, 1f);
            if (camera.rect != fullScreenViewport)
            {
                camera.rect = fullScreenViewport;
                changed = true;
            }

            var desiredOrthographicSize = Mathf.Max(backgroundHeight * 0.5f,
                backgroundWidth / (2f * camera.aspect));
            if (!Mathf.Approximately(camera.orthographicSize, desiredOrthographicSize))
            {
                camera.orthographicSize = desiredOrthographicSize;
                changed = true;
            }
        }

        if (backgroundTransform.localScale != desiredScale ||
            backgroundTransform.position != desiredPosition ||
            backgroundTransform.rotation != camera.transform.rotation)
        {
            backgroundTransform.localScale = desiredScale;
            backgroundTransform.position = desiredPosition;
            backgroundTransform.rotation = camera.transform.rotation;
            changed = true;
        }

        return changed;
    }

    private static Camera FindSceneCamera(Scene scene)
    {
        Camera fallbackCamera = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var camera in root.GetComponentsInChildren<Camera>(true))
            {
                if (camera.CompareTag("MainCamera"))
                {
                    return camera;
                }

                fallbackCamera ??= camera;
            }
        }

        return fallbackCamera;
    }

    private static bool RemoveExperimentalGeometry(Transform arena)
    {
        var changed = false;
        var objectNames = new[]
        {
            "Ground", "Ground Left", "Ground Right", "Wall Jump Test Column", "Pit Floor", "Pit Wall Left",
            "Pit Wall Right", "Left Platform", "Right Platform", "Center Platform", "Obstacle"
        };

        foreach (var objectName in objectNames)
        {
            var existing = arena.Find(objectName);
            if (existing == null)
            {
                continue;
            }

            Undo.DestroyObjectImmediate(existing.gameObject);
            changed = true;
        }

        return changed;
    }

    private static Dictionary<Vector3Int, TileBase> BuildTerrainCells(Dictionary<string, Tile> tiles,
        SpriteRenderer backgroundRenderer, Transform gridTransform)
    {
        var cells = new Dictionary<Vector3Int, TileBase>();
        var leftCap = AtlasTile(tiles, 1);
        var middleCap = AtlasTile(tiles, 2);
        var rightCap = AtlasTile(tiles, 3);

        var backgroundBounds = GetSpriteBoundsInGrid(backgroundRenderer, gridTransform);
        var floorStartX = Mathf.FloorToInt(backgroundBounds.min.x / TileWorldSize);
        var mapEndX = Mathf.CeilToInt(backgroundBounds.max.x / TileWorldSize);
        var floorWidth = mapEndX - floorStartX;
        var floorTopY = Mathf.FloorToInt(backgroundBounds.min.y / TileWorldSize);
        var mapEndY = Mathf.CeilToInt(backgroundBounds.max.y / TileWorldSize);
        var mapHeight = mapEndY - floorTopY;

        AddHorizontalSurface(cells, floorStartX, floorWidth, floorTopY, leftCap, middleCap, rightCap);
        AddBodyRow(cells, floorStartX, floorWidth, floorTopY - 1,
            AtlasTile(tiles, 6), AtlasTile(tiles, 7), AtlasTile(tiles, 8));
        AddBodyRow(cells, floorStartX, floorWidth, floorTopY - 2,
            AtlasTile(tiles, 11), AtlasTile(tiles, 12), AtlasTile(tiles, 13));

        var leftSide = AtlasTile(tiles, 6);
        var rightSide = AtlasTile(tiles, 8);
        var leftBottom = AtlasTile(tiles, 11);
        var rightBottom = AtlasTile(tiles, 13);
        AddBoundaryColumn(cells, floorStartX, floorTopY + 1, mapEndY, leftCap, rightCap,
            leftSide, rightSide, leftBottom, rightBottom);
        AddBoundaryColumn(cells, mapEndX - 2, floorTopY + 1, mapEndY, leftCap, rightCap,
            leftSide, rightSide, leftBottom, rightBottom);

        var minimumClearanceTiles = GetMinimumPlatformClearanceInTiles();
        var leftColumnX = floorStartX + floorWidth / 3;
        var rightColumnX = floorStartX + floorWidth * 2 / 3;
        var leftPlatformStart = floorStartX + 2 + minimumClearanceTiles;
        var leftPlatformWidth = leftColumnX - minimumClearanceTiles - leftPlatformStart;
        var rightPlatformStart = rightColumnX + 2 + minimumClearanceTiles;
        var rightPlatformWidth = mapEndX - 2 - minimumClearanceTiles - rightPlatformStart;

        var lowerLevel = floorTopY + minimumClearanceTiles + 2;
        var lowerMiddleLevel = lowerLevel + 3;
        var middleLevel = lowerLevel + minimumClearanceTiles + 2;
        var upperMiddleLevel = lowerMiddleLevel + minimumClearanceTiles + 2;
        var centerLevel = upperMiddleLevel;
        var leftUpperLevel = middleLevel + minimumClearanceTiles + 2;
        var rightUpperLevel = upperMiddleLevel + minimumClearanceTiles + 2;
        var upperLevel = floorTopY + Mathf.RoundToInt(mapHeight * 0.74f);
        var topLevel = floorTopY + Mathf.RoundToInt(mapHeight * 0.88f);

        AddThinPlatform(cells, leftPlatformStart, leftPlatformWidth, lowerLevel, leftCap, middleCap, rightCap,
            leftBottom, AtlasTile(tiles, 12), rightBottom);
        AddThinPlatform(cells, rightPlatformStart, rightPlatformWidth, lowerMiddleLevel,
            leftCap, middleCap, rightCap, leftBottom, AtlasTile(tiles, 12), rightBottom);
        AddThinPlatform(cells, leftPlatformStart, leftPlatformWidth, middleLevel,
            leftCap, middleCap, rightCap, leftBottom, AtlasTile(tiles, 12), rightBottom);
        AddThinPlatform(cells, rightPlatformStart, rightPlatformWidth, upperMiddleLevel,
            leftCap, middleCap, rightCap, leftBottom, AtlasTile(tiles, 12), rightBottom);
        AddHorizontalSurface(cells, floorStartX + (floorWidth - 8) / 2, 8, centerLevel,
            AtlasTile(tiles, 16), AtlasTile(tiles, 17), AtlasTile(tiles, 18));
        AddThinPlatform(cells, leftPlatformStart, leftPlatformWidth, leftUpperLevel,
            leftCap, middleCap, rightCap, leftBottom, AtlasTile(tiles, 12), rightBottom);
        AddThinPlatform(cells, rightPlatformStart, rightPlatformWidth, rightUpperLevel,
            leftCap, middleCap, rightCap, leftBottom, AtlasTile(tiles, 12), rightBottom);

        AddBoundaryColumn(cells, floorStartX + floorWidth / 3, floorTopY + 1, lowerMiddleLevel + 1,
            leftCap, rightCap, leftSide, rightSide, leftBottom, rightBottom);
        AddBoundaryColumn(cells, floorStartX + floorWidth * 2 / 3, lowerMiddleLevel + 2, upperMiddleLevel - 1,
            leftCap, rightCap, leftSide, rightSide, leftBottom, rightBottom);
        AddBoundaryColumn(cells, floorStartX + floorWidth / 2, upperLevel + 1, topLevel,
            leftCap, rightCap, leftSide, rightSide, leftBottom, rightBottom);
        return cells;
    }

    private static int GetMinimumPlatformClearanceInTiles()
    {
        var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        var playerCollider = playerPrefab == null ? null : playerPrefab.GetComponent<BoxCollider2D>();
        var playerHeight = playerCollider == null
            ? 1f
            : playerCollider.size.y * Mathf.Abs(playerPrefab.transform.lossyScale.y);
        var clearance = playerHeight * MinimumPlatformClearancePlayerHeights;
        return Mathf.CeilToInt(clearance / TileWorldSize);
    }

    private static Bounds GetSpriteBoundsInGrid(SpriteRenderer spriteRenderer, Transform gridTransform)
    {
        var spriteBounds = spriteRenderer.sprite.bounds;
        var hasBounds = false;
        var gridBounds = new Bounds();
        for (var corner = 0; corner < 8; corner++)
        {
            var spritePoint = new Vector3(
                (corner & 1) == 0 ? spriteBounds.min.x : spriteBounds.max.x,
                (corner & 2) == 0 ? spriteBounds.min.y : spriteBounds.max.y,
                (corner & 4) == 0 ? spriteBounds.min.z : spriteBounds.max.z);
            var gridPoint = gridTransform.InverseTransformPoint(spriteRenderer.transform.TransformPoint(spritePoint));
            if (!hasBounds)
            {
                gridBounds = new Bounds(gridPoint, Vector3.zero);
                hasBounds = true;
            }
            else
            {
                gridBounds.Encapsulate(gridPoint);
            }
        }

        return gridBounds;
    }

    private static Tile AtlasTile(Dictionary<string, Tile> tiles, int tileNumber)
    {
        var index = tileNumber - 1;
        var column = index % 5;
        var row = 3 - index / 5;
        return tiles[$"Tileset_r{row:00}_c{column:00}"];
    }

    private static void AddHorizontalSurface(Dictionary<Vector3Int, TileBase> cells, int startX, int width, int y,
        Tile leftTile, Tile middleTile, Tile rightTile)
    {
        for (var x = 0; x < width; x++)
        {
            var tile = x == 0 ? leftTile : x == width - 1 ? rightTile : middleTile;
            AddCell(cells, new Vector3Int(startX + x, y, 0), tile);
        }
    }

    private static void AddBodyRow(Dictionary<Vector3Int, TileBase> cells, int startX, int width, int y,
        Tile leftTile, Tile fillTile, Tile rightTile)
    {
        for (var x = 0; x < width; x++)
        {
            var tile = x == 0 ? leftTile : x == width - 1 ? rightTile : fillTile;
            AddCell(cells, new Vector3Int(startX + x, y, 0), tile);
        }
    }

    private static void AddBoundaryColumn(Dictionary<Vector3Int, TileBase> cells, int leftX, int firstY, int endY,
        Tile leftCap, Tile rightCap, Tile leftSide, Tile rightSide, Tile leftBottom, Tile rightBottom)
    {
        for (var y = firstY; y < endY; y++)
        {
            var leftTile = y == endY - 1 ? leftCap : y == firstY ? leftBottom : leftSide;
            var rightTile = y == endY - 1 ? rightCap : y == firstY ? rightBottom : rightSide;
            AddCell(cells, new Vector3Int(leftX, y, 0), leftTile);
            AddCell(cells, new Vector3Int(leftX + 1, y, 0), rightTile);
        }
    }

    private static void AddThinPlatform(Dictionary<Vector3Int, TileBase> cells, int startX, int width, int y,
        Tile leftCap, Tile middleCap, Tile rightCap, Tile leftBottom, Tile middleBottom, Tile rightBottom)
    {
        AddHorizontalSurface(cells, startX, width, y, leftCap, middleCap, rightCap);
        AddBodyRow(cells, startX, width, y - 1, leftBottom, middleBottom, rightBottom);
    }

    private static void AddCell(Dictionary<Vector3Int, TileBase> cells, Vector3Int position, TileBase tile)
    {
        if (cells.ContainsKey(position))
        {
            Debug.LogError($"Overlapping Seaport tile at grid cell {position}.");
            return;
        }

        cells.Add(position, tile);
    }

    private static bool ApplyTerrainCells(Tilemap tilemap, Dictionary<Vector3Int, TileBase> desiredCells)
    {
        var matches = true;
        var existingCount = 0;
        foreach (var position in tilemap.cellBounds.allPositionsWithin)
        {
            var existingTile = tilemap.GetTile(position);
            if (existingTile == null)
            {
                continue;
            }

            existingCount++;
            if (!desiredCells.TryGetValue(position, out var desiredTile) || desiredTile != existingTile)
            {
                matches = false;
            }
        }

        if (matches && existingCount == desiredCells.Count)
        {
            return false;
        }

        tilemap.ClearAllTiles();
        foreach (var cell in desiredCells)
        {
            tilemap.SetTile(cell.Key, cell.Value);
        }

        tilemap.CompressBounds();
        return true;
    }


    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
        {
            return;
        }

        var separator = path.LastIndexOf('/');
        EnsureFolder(path.Substring(0, separator));
        AssetDatabase.CreateFolder(path.Substring(0, separator), path.Substring(separator + 1));
    }

    private static GameObject FindArena(Scene scene)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == "Prototype Arena")
            {
                return root;
            }
        }

        return null;
    }
}