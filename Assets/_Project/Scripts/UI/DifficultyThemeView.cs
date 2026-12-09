using TMPro;
using UnityEngine;

namespace TinyRoom.UI
{
    public class DifficultyThemeView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer[] _renderers;
        [SerializeField] private Sprite[] _sprites;
        [SerializeField] private TextMeshPro[] _texts;
        [SerializeField] private Material[] _fontMaterials;

        public void Apply(int difficulty)
        {
            Sprite sprite = Pick(_sprites, difficulty);
            if (sprite != null && _renderers != null)
            {
                foreach (SpriteRenderer target in _renderers)
                {
                    if (target != null)
                    {
                        target.sprite = sprite;
                    }
                }
            }

            Material material = Pick(_fontMaterials, difficulty);
            if (material != null && _texts != null)
            {
                foreach (TextMeshPro text in _texts)
                {
                    if (text != null)
                    {
                        text.fontSharedMaterial = material;
                    }
                }
            }
        }

        private static T Pick<T>(T[] values, int difficulty) where T : Object
        {
            if (values == null || values.Length == 0)
            {
                return null;
            }
            return values[Mathf.Clamp(difficulty, 0, values.Length - 1)];
        }
    }
}
