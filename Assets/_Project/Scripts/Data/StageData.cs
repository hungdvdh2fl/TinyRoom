using System;
using System.Collections.Generic;

namespace TinyRoom.Data
{
    [Serializable]
    public class StageData
    {
        public const float DefaultTimeLimit = 120f;

        public int StageNo;
        public string Label;
        public string Backdrop;
        public float TimeCap;
        public int Tier;
        public float BoardWidth;
        public List<StageOrderData> Requests = new List<StageOrderData>();
        public List<ClutterItemData> Pieces = new List<ClutterItemData>();

        public float EffectiveTimeLimit => TimeCap > 0f ? TimeCap : DefaultTimeLimit;
    }

    [Serializable]
    public class StageOrderData
    {
        public int Category;
        public int Amount;
    }

    [Serializable]
    public class ClutterItemData
    {
        public string Key;
        public string Variant;
        public float X;
        public float Y;
        public float SizeX;
        public float SizeY;
        public float Rotation;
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
