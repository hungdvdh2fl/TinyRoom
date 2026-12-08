using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace TinyRoom.Gameplay
{
    public class FeedbackController : MonoBehaviour
    {
        private const float GroupScale = 0.6f;
        private const float IdleDelay = 7f;
        private const float Cooldown = 20f;
        private const float ChainWindow = 0.5f;
        private const int ChainLength = 3;
        private const float WordFontSize = 4.6f;
        private const float WordOffset = 0.25f;
        private const float WordRise = 0.35f;
        private const float EmojiSize = 0.4f;
        private const float EmojiOffset = 0.5f;
        private const float OnFireFontSize = 5.4f;
        private const float OnFireStartOffset = 0.35f;
        private const float OnFireRise = 0.3f;
        private const float OnFireSlamScale = 1.3f;
        private const float OnFireWordEnd = 1.3f;
        private const int EmberCount = 16;
        private const float ScreenMargin = 0.08f;

        [SerializeField] private CollectController _collect;
        [SerializeField] private Camera _camera;
        [SerializeField] private TMP_FontAsset _font;
        [SerializeField] private Material[] _wordMaterials;
        [SerializeField] private Material _onFireMaterial;
        [SerializeField] private Material _additiveMaterial;
        [SerializeField] private Sprite _glow;
        [SerializeField] private Sprite _star;
        [SerializeField] private Sprite _confetti;
        [SerializeField] private Sprite _thumbsUp;
        [SerializeField] private Sprite _clap;
        [SerializeField] private Sprite _clapLines;
        [SerializeField] private ParticleSystem _rewardHitPrefab;
        [SerializeField] private Color[] _confettiColors;
        [SerializeField] private string[] _words = { "Clean!", "Wow!", "Great!", "Neat!", "Amazing!", "Cool!" };
        [SerializeField] private string[] _fireWords = { "On Fire!", "Burning!", "Blazing!" };
        [SerializeField] private int _sortingOrder = 400;
        [SerializeField] private float _boardTop = 2.4f;

        private readonly List<GameObject> _live = new List<GameObject>();
        private bool _isActive;
        private bool _hasTapped;
        private bool _isAfterTrayShrink;
        private float _idleTime;
        private float _nextAllowedTime;
        private int _lastPick = -1;
        private int _chain;
        private float _lastTapTime;
        private int _lastFireWord = -1;

        private void Awake()
        {
            if (_collect == null || _camera == null || _font == null)
            {
                Debug.LogError("[FeedbackController] Missing references.", this);
                return;
            }
            _collect.ItemPicked += OnItemPicked;
            _collect.TrayShrunk += OnTrayShrunk;
        }

        private void OnDestroy()
        {
            if (_collect != null)
            {
                _collect.ItemPicked -= OnItemPicked;
                _collect.TrayShrunk -= OnTrayShrunk;
            }
        }

        private void Update()
        {
            if (_isActive)
            {
                _idleTime += Time.deltaTime;
            }
        }

        public void StartRound()
        {
            Clear();
            _isActive = true;
            _hasTapped = false;
            _isAfterTrayShrink = false;
            _idleTime = 0f;
            _nextAllowedTime = 0f;
            _chain = 0;
        }

        public void StopRound()
        {
            _isActive = false;
        }

        public void Clear()
        {
            foreach (GameObject go in _live)
            {
                if (go != null)
                {
                    DOTween.Kill(go.transform, true);
                    Destroy(go);
                }
            }
            _live.Clear();
        }

        private void OnTrayShrunk()
        {
            _isAfterTrayShrink = true;
        }

        private void OnItemPicked(Vector3 position, bool isMatch)
        {
            if (!_isActive)
            {
                return;
            }
            bool fire = UpdateChain(isMatch);
            if (fire)
            {
                ShowOnFire(position);
            }
            bool afterIdle = _hasTapped && _idleTime >= IdleDelay;
            bool afterShrink = _isAfterTrayShrink;
            _idleTime = 0f;
            _isAfterTrayShrink = false;
            _hasTapped = true;
            if (fire || !isMatch || !(afterShrink || afterIdle) || Time.time < _nextAllowedTime)
            {
                return;
            }
            _nextAllowedTime = Time.time + Cooldown;
            int poolSize = _words.Length + 2;
            int pick = Random.Range(0, _lastPick >= 0 ? poolSize - 1 : poolSize);
            if (_lastPick >= 0 && pick >= _lastPick)
            {
                pick++;
            }
            _lastPick = pick;
            if (pick < _words.Length)
            {
                ShowWord(position, pick);
            }
            else if (pick == _words.Length)
            {
                ShowEmoji(position, _thumbsUp, null);
            }
            else
            {
                ShowEmoji(position, _clap, _clapLines);
            }
        }

        private bool UpdateChain(bool isMatch)
        {
            if (!isMatch)
            {
                _chain = 0;
                return false;
            }
            float now = Time.time;
            if (_chain < 1 || now - _lastTapTime > ChainWindow)
            {
                _chain = 1;
                _lastTapTime = now;
                return false;
            }
            _chain++;
            _lastTapTime = now;
            return _chain % ChainLength == 0;
        }

        private void ShowWord(Vector3 itemPosition, int index)
        {
            Transform group = CreateGroup("FeedbackWord", ClampToBoard(itemPosition + Vector3.up * (WordOffset + 0.2f), 1.3f, 0.35f));
            Transform node = new GameObject("Node").transform;
            node.SetParent(group, false);
            Material material = _wordMaterials != null && _wordMaterials.Length > 0 ? _wordMaterials[index % _wordMaterials.Length] : null;
            TextMeshPro text = CreateText(node, _words[index], WordFontSize, material, _sortingOrder + 2);
            float tilt = Random.value < 0.5f ? -10f : 10f;
            node.localRotation = Quaternion.Euler(0f, 0f, tilt);
            Flash(group, Vector3.zero, 1.6f, new Color(1f, 0.95f, 0.75f, 0.55f), 0.5f);
            RewardHit(group.position, 2.6f * GroupScale);
            Stars(group, 6, 0.6f, 0.08f);

            Sequence seq = DOTween.Sequence().SetLink(group.gameObject);
            seq.Append(node.DOScale(new Vector3(1.3f, 1.15f, 1f), 0.16f).SetEase(Ease.OutQuad));
            seq.Append(node.DOScale(new Vector3(0.92f, 1.06f, 1f), 0.09f).SetEase(Ease.InOutQuad));
            seq.Append(node.DOScale(Vector3.one, 0.12f).SetEase(Ease.OutBack));
            seq.Insert(0.05f, node.DOLocalRotate(new Vector3(0f, 0f, tilt * -0.3f), 0.2f).SetEase(Ease.OutQuad));
            seq.Insert(0.25f, node.DOLocalRotate(Vector3.zero, 0.25f).SetEase(Ease.OutBack));
            seq.Insert(0.2f, node.DOLocalMoveY(WordRise, 0.85f).SetEase(Ease.OutQuad));
            seq.Insert(0.8f, DOVirtual.Float(1f, 0f, 0.25f, a => text.alpha = a));
            seq.OnComplete(() => Release(group.gameObject));
        }

        private void ShowEmoji(Vector3 itemPosition, Sprite sprite, Sprite lines)
        {
            if (sprite == null)
            {
                return;
            }
            Vector3 position = ClampToBoard(itemPosition + new Vector3(0.5f, 0.5f, 0f) * EmojiOffset, 0.2f, 0.4f);
            Transform group = CreateGroup("FeedbackEmoji", position);
            group.localScale = Vector3.one;
            Transform node = new GameObject("Node").transform;
            node.SetParent(group, false);
            SpriteRenderer sr = CreateSprite(node, sprite, EmojiSize, _sortingOrder + 3, false);
            if (lines != null)
            {
                SpriteRenderer lineSr = CreateSprite(node, lines, EmojiSize * 0.75f, _sortingOrder + 2, false);
                lineSr.transform.localPosition = new Vector3(0f, EmojiSize * 0.55f, 0f);
            }
            SetAlpha(group, 0f);
            Stars(group, 5, 0.35f, 0.06f);
            RewardHit(group.position, 1.2f * EmojiSize);

            Sequence seq = DOTween.Sequence().SetLink(group.gameObject);
            seq.Append(node.DOLocalMoveY(0.064f, 0.24f).SetEase(Ease.OutCubic));
            seq.Join(node.DOScale(1.15f, 0.24f).SetEase(Ease.OutQuad));
            seq.Join(DOVirtual.Float(0f, 1f, 0.1f, a => SetAlpha(group, a)));
            seq.Join(node.DOLocalRotate(new Vector3(0f, 0f, 10f), 0.24f).SetEase(Ease.OutQuad));
            seq.Append(node.DOLocalMoveY(0f, 0.16f).SetEase(Ease.InOutQuad));
            seq.Join(node.DOScale(1f, 0.16f).SetEase(Ease.InOutQuad));
            seq.Join(node.DOLocalRotate(new Vector3(0f, 0f, -5f), 0.16f).SetEase(Ease.InOutQuad));
            seq.Append(node.DOLocalRotate(Vector3.zero, 0.2f).SetEase(Ease.OutBack));
            seq.AppendInterval(0.3f);
            seq.Append(node.DOLocalMoveY(0.2f, 0.3f).SetEase(Ease.InQuad));
            seq.Join(DOVirtual.Float(1f, 0f, 0.3f, a => SetAlpha(group, a)));
            seq.Join(node.DOScale(0.85f, 0.3f));
            seq.OnComplete(() => Release(group.gameObject));
            if (sr == null)
            {
                seq.Kill();
            }
        }

        private void ShowOnFire(Vector3 itemPosition)
        {
            int index = Random.Range(0, _lastFireWord >= 0 ? _fireWords.Length - 1 : _fireWords.Length);
            if (_lastFireWord >= 0 && index >= _lastFireWord)
            {
                index++;
            }
            _lastFireWord = index;
            Transform group = CreateGroup("OnFire", ClampToBoard(itemPosition + Vector3.up * OnFireStartOffset, 1.4f, 0.4f));
            Transform node = new GameObject("Node").transform;
            node.SetParent(group, false);
            TextMeshPro text = CreateText(node, _fireWords[index], OnFireFontSize, _onFireMaterial, _sortingOrder + 4);
            node.localScale = Vector3.one * OnFireSlamScale;
            text.alpha = 0f;
            Flash(group, Vector3.zero, 2.4f, new Color(1f, 0.6f, 0.2f, 0.6f), 0.45f);
            Embers(group);

            Sequence seq = DOTween.Sequence().SetLink(group.gameObject);
            seq.Append(DOVirtual.Float(0f, 1f, 0.08f, a => text.alpha = a));
            seq.Join(node.DOScale(Vector3.one, 0.18f).SetEase(Ease.OutBack));
            seq.Insert(0.1f, node.DOLocalMoveY(OnFireRise, OnFireWordEnd - 0.1f).SetEase(Ease.OutQuad));
            seq.Insert(OnFireWordEnd - 0.3f, DOVirtual.Float(1f, 0f, 0.3f, a => text.alpha = a));
            seq.OnComplete(() => Release(group.gameObject));
        }

        private Transform CreateGroup(string name, Vector3 position)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(position.x, position.y, 0f);
            go.transform.localScale = Vector3.one * GroupScale;
            _live.Add(go);
            return go.transform;
        }

        private TextMeshPro CreateText(Transform parent, string value, float fontSize, Material material, int order)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMeshPro>();
            text.font = _font;
            if (material != null)
            {
                text.fontSharedMaterial = material;
            }
            text.fontSize = fontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.rectTransform.sizeDelta = new Vector2(6f, 1.5f);
            text.sortingOrder = order;
            text.text = value;
            return text;
        }

        private SpriteRenderer CreateSprite(Transform parent, Sprite sprite, float size, int order, bool additive)
        {
            if (sprite == null)
            {
                return null;
            }
            var go = new GameObject("Sprite");
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            if (additive && _additiveMaterial != null)
            {
                sr.sharedMaterial = _additiveMaterial;
            }
            float s = size / Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y, 0.0001f);
            go.transform.localScale = new Vector3(s, s, 1f);
            return sr;
        }

        private void Flash(Transform group, Vector3 local, float size, Color color, float duration)
        {
            SpriteRenderer sr = CreateSprite(group, _glow, size, _sortingOrder, true);
            if (sr == null)
            {
                return;
            }
            sr.color = color;
            Transform t = sr.transform;
            t.localPosition = local;
            Vector3 target = t.localScale;
            t.localScale = target * 0.3f;
            Sequence seq = DOTween.Sequence().SetLink(sr.gameObject);
            seq.Append(t.DOScale(target, duration * 0.4f).SetEase(Ease.OutQuad));
            seq.Insert(duration * 0.3f, sr.DOFade(0f, duration * 0.7f));
        }

        private void Stars(Transform group, int count, float radius, float size)
        {
            for (int i = 0; i < count; i++)
            {
                SpriteRenderer sr = CreateSprite(group, _star, size / GroupScale * Random.Range(0.75f, 1.25f), _sortingOrder + 5, true);
                if (sr == null)
                {
                    return;
                }
                Transform t = sr.transform;
                float angle = (i + Random.Range(-0.35f, 0.35f)) / count * Mathf.PI * 2f;
                float dist = radius / GroupScale * Random.Range(0.85f, 1f);
                t.localPosition = new Vector3(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist, 0f);
                Vector3 target = t.localScale;
                t.localScale = Vector3.zero;
                float delay = Random.Range(0f, 0.25f);
                Sequence seq = DOTween.Sequence().SetLink(sr.gameObject);
                seq.Insert(delay, t.DOScale(target, 0.2f).SetEase(Ease.OutBack));
                seq.Insert(delay, t.DOLocalRotate(new Vector3(0f, 0f, 90f), 0.6f, RotateMode.FastBeyond360));
                seq.Insert(delay + 0.35f, t.DOScale(Vector3.zero, 0.25f).SetEase(Ease.InQuad));
            }
        }

        private void Embers(Transform group)
        {
            for (int i = 0; i < EmberCount; i++)
            {
                SpriteRenderer sr = CreateSprite(group, _confetti, Random.Range(0.06f, 0.12f) / GroupScale, _sortingOrder + 1, true);
                if (sr == null)
                {
                    return;
                }
                sr.color = Color.Lerp(new Color(1f, 0.45f, 0.1f), new Color(1f, 0.85f, 0.3f), Random.value);
                Transform t = sr.transform;
                float x = Random.Range(-1.4f, 1.4f) / GroupScale;
                t.localPosition = new Vector3(x, Random.Range(-0.2f, 0.1f) / GroupScale, 0f);
                float duration = Random.Range(0.6f, 1.1f);
                Sequence seq = DOTween.Sequence().SetLink(sr.gameObject);
                seq.Append(t.DOLocalMove(t.localPosition + new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(0.6f, 1.2f), 0f) / GroupScale, duration).SetEase(Ease.OutCubic));
                seq.Join(t.DOLocalRotate(new Vector3(0f, 0f, Random.Range(-180f, 180f)), duration, RotateMode.FastBeyond360));
                seq.Insert(duration * 0.55f, sr.DOFade(0f, duration * 0.45f));
            }
        }

        private void RewardHit(Vector3 position, float scale)
        {
            if (_rewardHitPrefab == null)
            {
                return;
            }
            ParticleSystem ps = Instantiate(_rewardHitPrefab, transform);
            ps.transform.position = new Vector3(position.x, position.y, 0f);
            ps.transform.localScale = Vector3.one * scale;
            foreach (ParticleSystemRenderer r in ps.GetComponentsInChildren<ParticleSystemRenderer>(true))
            {
                r.sortingOrder = _sortingOrder - 1;
            }
            ps.Play(true);
            _live.Add(ps.gameObject);
            DOVirtual.DelayedCall(2f, () => Release(ps.gameObject)).SetLink(ps.gameObject);
        }

        private static void SetAlpha(Transform group, float alpha)
        {
            foreach (SpriteRenderer sr in group.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr.name != "Sprite" || sr.transform.parent == group)
                {
                    continue;
                }
                Color c = sr.color;
                c.a = alpha;
                sr.color = c;
            }
        }

        private Vector3 ClampToBoard(Vector3 position, float halfWidth, float halfHeight)
        {
            float camHalfH = _camera.orthographicSize;
            float camHalfW = camHalfH * _camera.aspect;
            Vector3 c = _camera.transform.position;
            float minX = c.x - camHalfW + halfWidth + ScreenMargin;
            float maxX = c.x + camHalfW - halfWidth - ScreenMargin;
            float minY = c.y - camHalfH + halfHeight + ScreenMargin;
            float maxY = Mathf.Min(c.y + camHalfH - halfHeight - ScreenMargin, _boardTop - halfHeight);
            return new Vector3(Mathf.Clamp(position.x, minX, Mathf.Max(minX, maxX)), Mathf.Clamp(position.y, minY, Mathf.Max(minY, maxY)), 0f);
        }

        private void Release(GameObject go)
        {
            if (go == null)
            {
                return;
            }
            _live.Remove(go);
            Destroy(go);
        }
    }
}
