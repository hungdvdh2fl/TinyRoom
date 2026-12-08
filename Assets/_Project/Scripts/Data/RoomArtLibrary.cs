using System.Collections.Generic;
using UnityEngine;

namespace TinyRoom.Data
{
    [CreateAssetMenu(fileName = "RoomArtLibrary", menuName = "TinyRoom/Room Art Library")]
    public class RoomArtLibrary : ScriptableObject
    {
        [SerializeField] private Sprite[] _items;
        [SerializeField] private Sprite[] _backgrounds;
        [SerializeField] private TextAsset _shapes;
        [SerializeField] private TextAsset _names;
        [SerializeField] private TextAsset[] _levels;

        private Dictionary<string, Sprite> _itemMap;
        private Dictionary<string, Sprite> _backgroundMap;
        private Dictionary<string, Vector2[]> _shapeMap;
        private Dictionary<int, string> _nameMap;

        public int LevelCount => _levels == null ? 0 : _levels.Length;

        public LevelData LoadLevel(int index)
        {
            if (_levels == null || index < 0 || index >= _levels.Length || _levels[index] == null)
            {
                Debug.LogError($"[RoomArtLibrary] Level index {index} is not available.");
                return null;
            }
            return JsonUtility.FromJson<LevelData>(_levels[index].text);
        }

        public Sprite GetItemSprite(string id)
        {
            EnsureMaps();
            _itemMap.TryGetValue(id, out Sprite sprite);
            return sprite;
        }

        public Sprite GetBackground(string backgroundName)
        {
            EnsureMaps();
            _backgroundMap.TryGetValue(backgroundName, out Sprite sprite);
            return sprite;
        }

        public Vector2[] GetShape(string id)
        {
            EnsureMaps();
            _shapeMap.TryGetValue(id, out Vector2[] shape);
            return shape;
        }

        public string GetTypeName(int type)
        {
            EnsureMaps();
            return _nameMap.TryGetValue(type, out string value) ? value : string.Empty;
        }

        private void EnsureMaps()
        {
            if (_itemMap != null)
            {
                return;
            }

            _itemMap = BuildSpriteMap(_items);
            _backgroundMap = BuildSpriteMap(_backgrounds);

            _shapeMap = new Dictionary<string, Vector2[]>();
            if (_shapes != null)
            {
                ItemShapeList list = JsonUtility.FromJson<ItemShapeList>(_shapes.text);
                foreach (ItemShapeEntry entry in list.Shapes)
                {
                    int count = entry.Points.Length / 2;
                    var points = new Vector2[count];
                    for (int i = 0; i < count; i++)
                    {
                        points[i] = new Vector2(entry.Points[i * 2], entry.Points[i * 2 + 1]);
                    }
                    _shapeMap[entry.Id] = points;
                }
            }

            _nameMap = new Dictionary<int, string>();
            if (_names != null)
            {
                ItemNameList list = JsonUtility.FromJson<ItemNameList>(_names.text);
                foreach (ItemNameEntry entry in list.Names)
                {
                    _nameMap[entry.Type] = entry.Name;
                }
            }
        }

        private static Dictionary<string, Sprite> BuildSpriteMap(Sprite[] sprites)
        {
            var map = new Dictionary<string, Sprite>();
            if (sprites == null)
            {
                return map;
            }
            foreach (Sprite sprite in sprites)
            {
                if (sprite != null)
                {
                    map[sprite.name] = sprite;
                }
            }
            return map;
        }

        private void OnValidate()
        {
            _itemMap = null;
        }
    }
}
