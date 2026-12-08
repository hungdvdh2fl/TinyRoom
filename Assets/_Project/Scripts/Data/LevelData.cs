using System;
using System.Collections.Generic;

namespace TinyRoom.Data
{
    [Serializable]
    public class LevelData
    {
        public const float DefaultTimeLimit = 120f;

        public int LevelNumber;
        public string Title;
        public string Background;
        public float TimeLimit;
        public int Difficulty;
        public float PlayAreaWidth;
        public List<LevelOrderData> Orders = new List<LevelOrderData>();
        public List<RoomItemData> Items = new List<RoomItemData>();

        public float EffectiveTimeLimit => TimeLimit > 0f ? TimeLimit : DefaultTimeLimit;
    }

    [Serializable]
    public class LevelOrderData
    {
        public int Type;
        public int Count;
    }

    [Serializable]
    public class RoomItemData
    {
        public string Id;
        public string Kind;
        public float X;
        public float Y;
        public float ScaleX;
        public float ScaleY;
        public float Angle;
    }

    [Serializable]
    public class ItemShapeList
    {
        public List<ItemShapeEntry> Shapes = new List<ItemShapeEntry>();
    }

    [Serializable]
    public class ItemShapeEntry
    {
        public string Id;
        public float[] Points;
    }

    [Serializable]
    public class ItemNameList
    {
        public List<ItemNameEntry> Names = new List<ItemNameEntry>();
    }

    [Serializable]
    public class ItemNameEntry
    {
        public int Type;
        public string Name;
    }
}
