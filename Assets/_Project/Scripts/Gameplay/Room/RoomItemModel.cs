using TinyRoom.Data;
using UnityEngine;

namespace TinyRoom.Gameplay.Room
{
    public class RoomItemModel
    {
        public readonly int Index;
        public readonly string Id;
        public readonly int Type;
        public readonly Vector2 Position;
        public readonly Vector2 Scale;
        public readonly float Angle;
        public readonly Sprite Sprite;
        public readonly Vector2[] Poly;
        public readonly Rect Bounds;

        public bool Alive = true;
        public RoomItemView View;

        public RoomItemModel(int index, RoomItemData data, Sprite sprite, Vector2[] shape)
        {
            Index = index;
            Id = data.Id;
            Type = ParseType(data.Id);
            Position = new Vector2(data.X, data.Y);
            Scale = new Vector2(data.ScaleX, data.ScaleY);
            Angle = data.Angle;
            Sprite = sprite;
            Poly = RoomGeometry.ToWorld(shape ?? FallbackShape(sprite), Position, Scale, Angle);
            Bounds = RoomGeometry.BoundsOf(Poly);
        }

        public bool Contains(Vector2 roomPoint)
        {
            return Bounds.Contains(roomPoint) && RoomGeometry.Inside(roomPoint, Poly);
        }

        public static int ParseType(string id)
        {
            int dash = id.IndexOf('-');
            string head = dash >= 0 ? id.Substring(0, dash) : id;
            return int.TryParse(head, out int type) ? type : -1;
        }

        private static Vector2[] FallbackShape(Sprite sprite)
        {
            Vector2 half = sprite == null ? Vector2.one * 20f : (Vector2)sprite.bounds.extents * RoomView.PixelsPerUnit;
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
