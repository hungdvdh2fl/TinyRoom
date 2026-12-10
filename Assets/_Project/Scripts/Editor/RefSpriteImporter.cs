using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TinyRoom.Editor
{
    public class RefSpriteImporter : AssetPostprocessor
    {
        public const string RefRoot = "Assets/_Project/RefGame/Ref/";
        private const string MetaFile = "Assets/_Project/RefGame/Ref/sprite_import.json";

        private static Dictionary<string, SpriteImportInfo> _cache;
        private static DateTime _cacheTime;

        [Serializable]
        private class SpriteImportInfo
        {
            public float ppu;
            public float px;
            public float py;
            public float[] border;
        }

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(RefRoot, StringComparison.Ordinal) || !assetPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
            Dictionary<string, SpriteImportInfo> map = LoadMap();
            string name = Path.GetFileNameWithoutExtension(assetPath);
            if (map == null || !map.TryGetValue(name, out SpriteImportInfo info))
            {
                Debug.LogWarning($"[RefSpriteImporter] No import info for '{name}'.");
                return;
            }

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 2048;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spritePixelsPerUnit = info.ppu;
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = new Vector2(info.px, info.py);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            if (info.border != null && info.border.Length == 4)
            {
                settings.spriteBorder = new Vector4(info.border[0], info.border[1], info.border[2], info.border[3]);
            }
            importer.SetTextureSettings(settings);
        }

        private static Dictionary<string, SpriteImportInfo> LoadMap()
        {
            string fullPath = Path.GetFullPath(MetaFile);
            if (!File.Exists(fullPath))
            {
                Debug.LogError($"[RefSpriteImporter] Missing {MetaFile}.");
                return null;
            }
            DateTime time = File.GetLastWriteTimeUtc(fullPath);
            if (_cache != null && time == _cacheTime)
            {
                return _cache;
            }
            _cache = ParseMap(File.ReadAllText(fullPath));
            _cacheTime = time;
            return _cache;
        }

        private static Dictionary<string, SpriteImportInfo> ParseMap(string json)
        {
            var map = new Dictionary<string, SpriteImportInfo>();
            int index = 0;
            while (true)
            {
                int keyStart = json.IndexOf('"', index);
                if (keyStart < 0) break;
                int keyEnd = json.IndexOf('"', keyStart + 1);
                int objStart = json.IndexOf('{', keyEnd);
                int objEnd = json.IndexOf('}', objStart);
                if (keyEnd < 0 || objStart < 0 || objEnd < 0) break;
                string key = json.Substring(keyStart + 1, keyEnd - keyStart - 1);
                string body = json.Substring(objStart, objEnd - objStart + 1);
                map[key] = JsonUtility.FromJson<SpriteImportInfo>(body);
                index = objEnd + 1;
            }
            return map;
        }
    }
}
