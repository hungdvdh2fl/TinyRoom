using TinyRoom.Data;
using UnityEngine;

namespace TinyRoom.Gameplay.Room
{
    public class ClutterItem
    {
        public readonly int Order;
        public readonly string Key;
        public readonly int Category;
        public readonly Vector2 Pos;
        public readonly Vector2 Size;
        public readonly float Rotation;
        public readonly Sprite Art;
        public readonly Vector2[] Poly;
        public readonly Rect Bounds;

        public bool IsActive = true;
        public ClutterItemView Visual;

        public ClutterItem(int index, ClutterItemData data, Sprite sprite, Vector2[] shape)
        {
            Order = index;
            Key = data.Key;
            Category = ParseType(data.Key);
            Pos = new Vector2(data.X, data.Y);
            Size = new Vector2(data.SizeX, data.SizeY);
            Rotation = data.Rotation;
            Art = sprite;
            Poly = ShapeMath.ToWorldPoint(shape ?? FallbackShape(sprite), Pos, Size, Rotation);
            Bounds = ShapeMath.GetBounds(Poly);
        }

        public bool HitTest(Vector2 roomPoint)
        {
            return Bounds.Contains(roomPoint) && ShapeMath.ContainsPoint(roomPoint, Poly);
        }

        public static int ParseType(string id)
        {
            int dash = id.IndexOf('-');
            string head = dash >= 0 ? id.Substring(0, dash) : id;
            return int.TryParse(head, out int type) ? type : -1;
        }

        private static Vector2[] FallbackShape(Sprite sprite)
        {
            Vector2 half = sprite == null ? Vector2.one * 20f : (Vector2)sprite.bounds.extents * SceneBoard.PixelsPerUnit;
            return new[]
            {
                new Vector2(-half.x, -half.y),
                new Vector2(half.x, -half.y),
                new Vector2(half.x, half.y),
                new Vector2(-half.x, half.y)
            };
        }
    }
}
