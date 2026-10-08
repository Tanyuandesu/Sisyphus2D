#if UNITY_EDITOR
using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Sisyphus2D.Editor
{
    // Imports the current PixelLab ZIP format and generates only the East/West
    // strips actually used by this side-view climbing prototype.
    public static class SisyPlayerAnimationImporter
    {
        private const string GeneratedRoot = "Assets/Sisyphus2D/Resources/PlayerAnimation";
        private const string SourceInfoRoot = "Assets/Sisyphus2D/Art/Player";
        private const string PlayerPrefabPath = "Assets/Sisyphus2D/Prefabs/SisyPlayer.prefab";

        private const int TargetFrameWidth = 180;
        private const int TargetFrameHeight = 180;

        [MenuItem("Tools/Sisyphus 2D/03 Import PixelLab Player Animation ZIP")]
        public static void ImportZip()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(
                    "Sisyphus",
                    "Stop Play mode before importing player animation.",
                    "OK");
                return;
            }

            string zipPath = EditorUtility.OpenFilePanel(
                "Select PixelLab player spritesheet ZIP",
                "",
                "zip");

            if (string.IsNullOrEmpty(zipPath))
                return;

            try
            {
                ImportZipInternal(zipPath);

                EditorUtility.DisplayDialog(
                    "Sisyphus 2D",
                    "Player animation imported.\n\n" +
                    "Used directions: East / West\n" +
                    "States: Idle / Run / Jump / Slow Descent / Fast Fall\n" +
                    "Generated strips are under Resources/PlayerAnimation.\n\n" +
                    "The current player prefab was also prepared for the animation runtime.",
                    "OK");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorUtility.DisplayDialog(
                    "Player animation import failed",
                    ex.Message + "\nSee the first red Console error.",
                    "OK");
            }
        }

        private static void ImportZipInternal(string zipPath)
        {
            EnsureFolder(GeneratedRoot);
            EnsureFolder(SourceInfoRoot);

            using (FileStream stream = File.OpenRead(zipPath))
            using (ZipArchive archive = new ZipArchive(stream, ZipArchiveMode.Read))
            {
                ZipArchiveEntry jsonEntry = FindEntryByExtension(archive, ".json");
                if (jsonEntry == null)
                    throw new InvalidDataException("PixelLab ZIP does not contain a JSON export file.");

                string json;
                using (StreamReader reader = new StreamReader(
                    jsonEntry.Open(), Encoding.UTF8, true))
                {
                    json = reader.ReadToEnd();
                }

                PixelLabExport export = JsonUtility.FromJson<PixelLabExport>(json);
                ValidateExport(export);

                ZipArchiveEntry pngEntry = FindPngEntry(archive, export.spritesheet.path);
                if (pngEntry == null)
                    throw new InvalidDataException("PixelLab ZIP does not contain the spritesheet PNG.");

                byte[] pngBytes;
                using (MemoryStream pngStream = new MemoryStream())
                using (Stream source = pngEntry.Open())
                {
                    source.CopyTo(pngStream);
                    pngBytes = pngStream.ToArray();
                }

                Texture2D sourceTexture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                try
                {
                    if (!sourceTexture.LoadImage(pngBytes, false))
                        throw new InvalidDataException("Could not decode the PixelLab spritesheet PNG.");

                    GenerateRequestedStrips(sourceTexture, export.spritesheet);

                    File.WriteAllText(
                        SourceInfoRoot + "/PixelLab_Player_Source.json",
                        json,
                        new UTF8Encoding(false));
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(sourceTexture);
                }
            }

            AssetDatabase.Refresh();

            ConfigureGeneratedTextures();
            EnsurePlayerPrefabAnimationComponent();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void GenerateRequestedStrips(
            Texture2D source,
            PixelLabSpriteSheet sheet)
        {
            PixelLabRow idleEast = FindAnimationRow(sheet, "idle", "east");
            PixelLabRow idleWest = FindAnimationRow(sheet, "idle", "west");
            PixelLabRow jumpEast = FindExactAnimationRow(sheet, "Jumping", "east");
            PixelLabRow jumpWest = FindExactAnimationRow(sheet, "Jumping", "west");
            PixelLabRow runEast = FindExactAnimationRow(sheet, "Running", "east");
            PixelLabRow runWest = FindExactAnimationRow(sheet, "Running", "west");
            PixelLabRow slowDescentSouth =
                FindAnimationRow(sheet, "slow descending posture", "south");
            PixelLabRow fastFallEast =
                FindAnimationRow(sheet, "look downward", "east");
            PixelLabRow fastFallWest =
                FindAnimationRow(sheet, "look downward", "west");

            if (idleEast == null || idleWest == null)
                throw new InvalidDataException("The PixelLab export needs Idle East and Idle West rows.");
            if (jumpEast == null || jumpWest == null)
                throw new InvalidDataException("The PixelLab export needs Jumping East and Jumping West rows.");
            if (runEast == null || runWest == null)
                throw new InvalidDataException(
                    "The PixelLab export needs the dedicated Running East and Running West rows.");
            if (slowDescentSouth == null)
                throw new InvalidDataException(
                    "The PixelLab export needs the South slow-descending spread-arm row.");
            if (fastFallEast == null || fastFallWest == null)
                throw new InvalidDataException(
                    "The PixelLab export needs East and West look-down rows for Fast Fall.");

            Color32[] sourcePixels = source.GetPixels32();

            WriteStrip(source, sourcePixels, sheet, idleEast, "Idle_East.png");
            WriteStrip(source, sourcePixels, sheet, idleWest, "Idle_West.png");
            WriteStrip(source, sourcePixels, sheet, jumpEast, "Jump_East.png");
            WriteStrip(source, sourcePixels, sheet, jumpWest, "Jump_West.png");
            WriteStrip(source, sourcePixels, sheet, runEast, "Run_East.png");
            WriteStrip(source, sourcePixels, sheet, runWest, "Run_West.png");
            WriteStrip(source, sourcePixels, sheet, slowDescentSouth, "SlowDescent_South.png");
            WriteStrip(source, sourcePixels, sheet, fastFallEast, "FastFall_East.png");
            WriteStrip(source, sourcePixels, sheet, fastFallWest, "FastFall_West.png");
        }

        private static void WriteStrip(
            Texture2D source,
            Color32[] sourcePixels,
            PixelLabSpriteSheet sheet,
            PixelLabRow row,
            string fileName)
        {
            int cellWidth = sheet.cell_size.width;
            int cellHeight = sheet.cell_size.height;
            int frameCount = Mathf.Clamp(row.frame_count, 1, sheet.columns);

            if (cellWidth != TargetFrameWidth || cellHeight != TargetFrameHeight)
                throw new InvalidDataException(
                    "This player import expects 180x180 PixelLab cells.");

            int stripWidth = TargetFrameWidth * frameCount;
            Color32[] stripPixels = new Color32[stripWidth * TargetFrameHeight];

            for (int frame = 0; frame < frameCount; frame++)
            {
                int sourceX = frame * cellWidth;
                int sourceY = source.height - (row.row + 1) * cellHeight;

                // PixelLab declares a cell-center pivot. Preserve that pivot exactly.
                // Do not recenter each frame from its alpha bounds, because doing so creates
                // fake root motion and makes East/West movement look like different speeds.
                for (int localY = 0; localY < cellHeight; localY++)
                {
                    for (int localX = 0; localX < cellWidth; localX++)
                    {
                        int sourceIndex =
                            (sourceY + localY) * source.width + sourceX + localX;
                        int stripX = frame * TargetFrameWidth + localX;
                        stripPixels[localY * stripWidth + stripX] =
                            sourcePixels[sourceIndex];
                    }
                }
            }

            Texture2D strip = new Texture2D(
                stripWidth,
                TargetFrameHeight,
                TextureFormat.RGBA32,
                false);

            try
            {
                strip.SetPixels32(stripPixels);
                strip.Apply(false, false);
                File.WriteAllBytes(
                    GeneratedRoot + "/" + fileName,
                    strip.EncodeToPNG());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(strip);
            }
        }

        private static void FindAlphaBounds(
            Color32[] pixels,
            int textureWidth,
            int textureHeight,
            int sourceX,
            int sourceY,
            int cellWidth,
            int cellHeight,
            out int minX,
            out int minY,
            out int maxX,
            out int maxY)
        {
            minX = cellWidth;
            minY = cellHeight;
            maxX = -1;
            maxY = -1;

            for (int y = 0; y < cellHeight; y++)
            {
                int py = sourceY + y;
                if (py < 0 || py >= textureHeight)
                    continue;

                for (int x = 0; x < cellWidth; x++)
                {
                    int px = sourceX + x;
                    if (px < 0 || px >= textureWidth)
                        continue;

                    Color32 pixel = pixels[py * textureWidth + px];
                    if (pixel.a <= 8)
                        continue;

                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }
        }

        private static PixelLabRow FindExactAnimationRow(
            PixelLabSpriteSheet sheet,
            string animationName,
            string direction)
        {
            if (sheet == null || sheet.rows == null)
                return null;

            for (int i = 0; i < sheet.rows.Length; i++)
            {
                PixelLabRow row = sheet.rows[i];
                if (row == null ||
                    !string.Equals(row.direction, direction, StringComparison.OrdinalIgnoreCase))
                    continue;

                if (string.Equals(
                    (row.animation ?? "").Trim(),
                    animationName,
                    StringComparison.OrdinalIgnoreCase))
                    return row;
            }

            return null;
        }

        private static PixelLabRow FindAnimationRow(
            PixelLabSpriteSheet sheet,
            string animationNeedle,
            string direction)
        {
            if (sheet == null || sheet.rows == null)
                return null;

            for (int i = 0; i < sheet.rows.Length; i++)
            {
                PixelLabRow row = sheet.rows[i];
                if (row == null || !string.Equals(
                    row.direction,
                    direction,
                    StringComparison.OrdinalIgnoreCase))
                    continue;

                string animation = row.animation ?? "";
                if (animation.IndexOf(
                    animationNeedle,
                    StringComparison.OrdinalIgnoreCase) >= 0)
                    return row;
            }

            return null;
        }

        private static ZipArchiveEntry FindEntryByExtension(
            ZipArchive archive,
            string extension)
        {
            foreach (ZipArchiveEntry entry in archive.Entries)
            {
                if (entry.FullName.EndsWith(
                    extension,
                    StringComparison.OrdinalIgnoreCase))
                    return entry;
            }

            return null;
        }

        private static ZipArchiveEntry FindPngEntry(
            ZipArchive archive,
            string expectedPath)
        {
            string expectedName = Path.GetFileName(expectedPath ?? "");

            foreach (ZipArchiveEntry entry in archive.Entries)
            {
                if (!entry.FullName.EndsWith(
                    ".png",
                    StringComparison.OrdinalIgnoreCase))
                    continue;

                if (string.IsNullOrEmpty(expectedName) ||
                    string.Equals(
                        Path.GetFileName(entry.FullName),
                        expectedName,
                        StringComparison.OrdinalIgnoreCase))
                    return entry;
            }

            return null;
        }

        private static void ConfigureGeneratedTextures()
        {
            string[] names =
            {
                "Idle_East.png",
                "Idle_West.png",
                "Jump_East.png",
                "Jump_West.png",
                "Run_East.png",
                "Run_West.png",
                "SlowDescent_South.png",
                "FastFall_East.png",
                "FastFall_West.png"
            };

            for (int i = 0; i < names.Length; i++)
            {
                string path = GeneratedRoot + "/" + names[i];
                TextureImporter importer =
                    AssetImporter.GetAtPath(path) as TextureImporter;

                if (importer == null)
                    throw new InvalidOperationException(
                        "Could not configure generated texture: " + path);

                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Point;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.crunchedCompression = false;
                importer.isReadable = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
            }
        }

        private static void EnsurePlayerPrefabAnimationComponent()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                PlayerPrefabPath);

            if (prefab == null)
            {
                Debug.LogWarning(
                    "Sisyphus: Player prefab not found. Generate the scene once " +
                    "after importing the animation.");
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);

            try
            {
                SisyPlayer player = root.GetComponent<SisyPlayer>();
                if (player == null)
                    throw new InvalidOperationException(
                        "SisyPlayer prefab is missing SisyPlayer.");

                SisyPlayerAnimation animation =
                    root.GetComponent<SisyPlayerAnimation>();

                if (animation == null)
                    animation = root.AddComponent<SisyPlayerAnimation>();

                animation.player = player;
                animation.visual = player.visual;
                animation.frameWidth = TargetFrameWidth;
                animation.frameHeight = TargetFrameHeight;
                animation.pixelsPerUnit = 140f;
                animation.airborneFrame = 3;
                animation.slowDescentFps = 12f;
                animation.slowDescentHoldFrame = 6;
                animation.fastFallFps = 12f;
                animation.fastFallHoldFrame = 6;

                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void ValidateExport(PixelLabExport export)
        {
            if (export == null || export.spritesheet == null)
                throw new InvalidDataException("Unsupported PixelLab JSON format.");

            if (export.spritesheet.cell_size == null ||
                export.spritesheet.cell_size.width <= 0 ||
                export.spritesheet.cell_size.height <= 0)
                throw new InvalidDataException("PixelLab JSON has no valid cell size.");

            if (export.spritesheet.columns <= 0 ||
                export.spritesheet.rows == null ||
                export.spritesheet.rows.Length == 0)
                throw new InvalidDataException("PixelLab JSON has no animation rows.");
        }

        private static void EnsureFolder(string path)
        {
            string fullPath = Path.GetFullPath(path);
            if (!Directory.Exists(fullPath))
                Directory.CreateDirectory(fullPath);
        }

        [Serializable]
        private sealed class PixelLabExport
        {
            public PixelLabSpriteSheet spritesheet;
        }

        [Serializable]
        private sealed class PixelLabSpriteSheet
        {
            public string path;
            public PixelLabSize cell_size;
            public PixelLabSize sheet_size;
            public int columns;
            public PixelLabRow[] rows;
        }

        [Serializable]
        private sealed class PixelLabSize
        {
            public int width;
            public int height;
        }

        [Serializable]
        private sealed class PixelLabRow
        {
            public int row;
            public string type;
            public int frame_count;
            public string animation;
            public string direction;
        }
    }
}
#endif
