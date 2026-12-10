using DG.Tweening;
using TinyRoom.Core;
using TMPro;
using UnityEngine;

namespace TinyRoom.UI
{
    public class OrderBoxView : MonoBehaviour
    {
        private const int StampOrder = 211;
        private const int BurstOrder = 215;
        private const int TwinkleOrder = 216;

        [SerializeField] private GameObject _root;
        [SerializeField] private Transform _itemTarget;
        [SerializeField] private Vector2 _itemTargetSize = new Vector2(0.66f, 0.5f);
        [SerializeField] private Transform _mouth;
        [SerializeField] private TextMeshPro _nameText;
        [SerializeField] private TextMeshPro _countText;
        [SerializeField] private GameObject _lid;
        [SerializeField] private Transform _lidHolder;
        [SerializeField] private GameObject _lockedRoot;
        [SerializeField] private SpriteButton _unlockButton;
        [SerializeField] private TextMeshPro _unlockText;
        [SerializeField] private string _unlockLabel = "Unlock";
        [SerializeField] private Sprite _stampSprite;
        [SerializeField] private Sprite _twinkleSprite;
        [SerializeField] private Material _additiveMaterial;
        [SerializeField] private ParticleSystem _burstPrefab;
        [SerializeField] private ParticleSystem _rewardHitPrefab;
        [SerializeField] private float _width = 1.2f;

        private Vector3 _restScale;
        private Vector3 _restPosition;
        private Vector3 _lidRestPosition;
        private SpriteRenderer[] _lidSprites;
        private SpriteRenderer[] _fadeSprites;
        private Color[] _fadeColors;
        private TMP_Text[] _fadeTexts;
        private float _localHalfHeight;
        private Sequence _sequence;
        private Tween _punch;
        private Tween _squash;
        private Tween _move;
        private SpriteRenderer _stamp;
        private ParticleSystem _burst;
        private ParticleSystem _rewardHit;
        private SpriteRenderer[] _twinkles;

        public Transform DropPoint => _itemTarget;
        public Transform Opening => _mouth != null ? _mouth : _itemTarget;
        public Transform RowRoot => transform;
        public float TargetSize => Mathf.Min(_itemTargetSize.x, _itemTargetSize.y) * transform.lossyScale.x;
        public SpriteButton OpenButton => _unlockButton;

        private void Awake()
        {
            if (_root == null || _itemTarget == null || _nameText == null || _countText == null || _lockedRoot == null || _unlockButton == null)
            {
                Debug.LogError("[OrderBoxView] Missing references.", this);
            }
            _restScale = _root.transform.localScale;
            _restPosition = _root.transform.localPosition;
            if (_lidHolder != null)
            {
                _lidRestPosition = _lidHolder.localPosition;
            }
            _lidSprites = _lid != null ? _lid.GetComponentsInChildren<SpriteRenderer>(true) : new SpriteRenderer[0];
            _fadeSprites = _root.GetComponentsInChildren<SpriteRenderer>(true);
            _fadeColors = new Color[_fadeSprites.Length];
            for (int i = 0; i < _fadeSprites.Length; i++)
            {
                _fadeColors[i] = _fadeSprites[i].color;
            }
            _fadeTexts = _root.GetComponentsInChildren<TMP_Text>(true);
            Bounds bounds = default;
            bool hasBounds = false;
            foreach (SpriteRenderer sr in _fadeSprites)
            {
                if (sr.sprite == null) continue;
                if (!hasBounds) { bounds = sr.bounds; hasBounds = true; }
                else bounds.Encapsulate(sr.bounds);
            }
            _localHalfHeight = hasBounds ? bounds.extents.y / Mathf.Max(_root.transform.lossyScale.y, 0.0001f) : 0.5f;
            if (_unlockText != null)
            {
                _unlockText.text = _unlockLabel;
            }
        }

        public void ResetState()
        {
            KillTweens();
            _root.transform.localScale = _restScale;
            _root.transform.localPosition = _restPosition;
            SetAlpha(1f);
            if (_lid != null)
            {
                _lid.SetActive(false);
            }
            if (_lidHolder != null)
            {
                _lidHolder.localPosition = _lidRestPosition;
            }
            if (_stamp != null)
            {
                _stamp.gameObject.SetActive(false);
            }
        }

        public void ShowSealed()
        {
            ResetState();
            gameObject.SetActive(true);
            _root.SetActive(false);
            _lockedRoot.SetActive(true);
        }

        public void ShowIdle()
        {
            ResetState();
            gameObject.SetActive(false);
        }

        public void ShowRequest(string itemName, int got, int total)
        {
            gameObject.SetActive(true);
            _lockedRoot.SetActive(false);
            _root.SetActive(true);
            _nameText.text = itemName;
            SetProgress(got, total);
        }

        public void SetProgress(int got, int total)
        {
            _countText.text = got + "/" + total;
        }

        public void MoveTo(float x, float duration, AnimationCurve curve, float delay)
        {
            _move?.Kill();
            if (duration <= 0f || !gameObject.activeInHierarchy)
            {
                Vector3 p = transform.localPosition;
                transform.localPosition = new Vector3(x, p.y, p.z);
                return;
            }
            Tweener tween = transform.DOLocalMoveX(x, duration).SetDelay(delay).SetLink(gameObject, LinkBehaviour.KillOnDisable);
            if (curve != null && curve.length > 1)
            {
                tween.SetEase(curve);
            }
            else
            {
                tween.SetEase(Ease.OutCubic);
            }
            _move = tween;
        }

        public void PlayReceive()
        {
            _punch?.Kill(true);
            _root.transform.localScale = _restScale;
            _punch = _root.transform.DOPunchScale(_restScale * 0.1f, 0.24f, 4, 0.5f).SetLink(gameObject, LinkBehaviour.KillOnDisable);
        }

        public void SquashOnEnter(float amount = 0.13f, float duration = 0.42f, int bounces = 3)
        {
            _squash?.Kill();
            Transform root = _root.transform;
            _squash = DOVirtual.Float(0f, 1f, duration, t =>
            {
                float v = amount * (1f - t) * (1f - t) * Mathf.Sin(t * Mathf.PI * bounces);
                root.localScale = new Vector3(_restScale.x * (1f + v), _restScale.y * (1f - v), _restScale.z);
                root.localPosition = new Vector3(_restPosition.x, _restPosition.y - v * _localHalfHeight * _restScale.y, _restPosition.z);
            }).SetEase(Ease.Linear).SetLink(gameObject, LinkBehaviour.KillOnDisable).OnComplete(() =>
            {
                root.localScale = _restScale;
                root.localPosition = _restPosition;
            });
        }

        public void PlayReject()
        {
            _punch?.Kill(true);
            _punch = _root.transform.DOPunchPosition(new Vector3(_restScale.x * 0.04f, 0f, 0f), 0.32f, 8, 0.5f).SetLink(gameObject, LinkBehaviour.KillOnDisable);
        }

        public Sequence PlayFilled()
        {
            KillTweens();
            Transform root = _root.transform;
            Vector3 center = root.position;
            _sequence = DOTween.Sequence().SetLink(gameObject, LinkBehaviour.KillOnDisable);
            _sequence.Append(DropLid(0.5f, 0.12f, Ease.InCubic));
            _sequence.AppendCallback(() =>
            {
                AudioService.Play(SfxType.BasketComplete);
                FlashLid(0.7f, 0.25f);
            });
            _sequence.Append(Squash(1.1f, 0.86f, 0.05f, Ease.OutQuad));
            _sequence.Append(Squash(1f, 1f, 0.1f, Ease.OutBack));
            _sequence.AppendCallback(CreateStamp);
            _sequence.Append(DOVirtual.Float(0f, 1f, 0.12f, SlamStamp).SetEase(Ease.InQuad));
            _sequence.AppendCallback(() =>
            {
                PlayRewardHit(center);
                PlayBurst(center);
                Twinkle(center, 4, 0.45f, 0.22f);
            });
            _sequence.Append(Squash(1.18f, 0.76f, 0.05f, Ease.OutQuad));
            _sequence.Append(Squash(0.92f, 1.12f, 0.07f, Ease.InOutQuad));
            _sequence.Append(Squash(1f, 1f, 0.09f, Ease.OutQuad));
            _sequence.AppendInterval(0.08f);
            _sequence.AppendCallback(() =>
            {
                AudioService.Play(SfxType.BasketLeave);
                Twinkle(center, 3, 0.35f, 0.18f);
            });
            _sequence.Append(DOVirtual.Float(1f, 0f, 0.24f, SetAlpha).SetEase(Ease.InQuad));
            _sequence.Join(root.DOScale(_restScale * 1.08f, 0.24f).SetEase(Ease.OutQuad));
            _sequence.AppendCallback(() =>
            {
                if (_stamp != null) _stamp.gameObject.SetActive(false);
            });
            return _sequence;
        }

        public Tween PlayNextOrder()
        {
            KillTweens();
            SetAlpha(1f);
            if (_lid != null)
            {
                _lid.SetActive(false);
            }
            if (_lidHolder != null)
            {
                _lidHolder.localPosition = _lidRestPosition;
            }
            _root.transform.localPosition = _restPosition;
            _root.transform.localScale = Vector3.zero;
            _sequence = DOTween.Sequence().SetLink(gameObject, LinkBehaviour.KillOnDisable);
            _sequence.Append(_root.transform.DOScale(_restScale, 0.35f).SetEase(Ease.OutBack));
            return _sequence;
        }

        public void PlayOpen()
        {
            KillTweens();
            _root.transform.localScale = new Vector3(_restScale.x * 0.1f, _restScale.y * 0.8f, _restScale.z);
            _sequence = DOTween.Sequence().SetLink(gameObject, LinkBehaviour.KillOnDisable);
            _sequence.Append(_root.transform.DOScale(_restScale, 0.38f).SetEase(Ease.OutBack));
        }

        private Tween DropLid(float height, float duration, Ease ease)
        {
            Sequence seq = DOTween.Sequence();
            if (_lid == null || _lidHolder == null)
            {
                return seq;
            }
            seq.AppendCallback(() =>
            {
                _lid.SetActive(true);
                _lidHolder.localPosition = _lidRestPosition + new Vector3(0f, height, 0f);
                SetLidAlpha(0f);
            });
            seq.Append(_lidHolder.DOLocalMoveY(_lidRestPosition.y, duration).SetEase(ease));
            seq.Insert(0f, DOVirtual.Float(0f, 1f, Mathf.Min(0.1f, duration), SetLidAlpha));
            return seq;
        }

        private Tween Squash(float x, float y, float duration, Ease ease)
        {
            Transform root = _root.transform;
            Sequence seq = DOTween.Sequence();
            seq.Append(root.DOScale(new Vector3(_restScale.x * x, _restScale.y * y, _restScale.z), duration).SetEase(ease));
            seq.Join(root.DOLocalMoveY(_restPosition.y - (1f - y) * _localHalfHeight * _restScale.y, duration).SetEase(ease));
            return seq;
        }

        private void FlashLid(float peak, float duration)
        {
            foreach (SpriteRenderer sr in _lidSprites)
            {
                Color baseColor = sr.color;
                DOVirtual.Float(peak, 0f, duration, v =>
                {
                    if (sr != null) sr.color = Color.Lerp(baseColor, Color.white, v);
                }).SetLink(gameObject, LinkBehaviour.KillOnDisable).OnComplete(() =>
                {
                    if (sr != null) sr.color = baseColor;
                });
            }
        }

        private void CreateStamp()
        {
            if (_stampSprite == null)
            {
                return;
            }
            if (_stamp == null)
            {
                var go = new GameObject("Stamp");
                go.transform.SetParent(_root.transform, false);
                _stamp = go.AddComponent<SpriteRenderer>();
                _stamp.sprite = _stampSprite;
                _stamp.sortingOrder = StampOrder;
            }
            _stamp.gameObject.SetActive(true);
            _stamp.color = Color.white;
            SlamStamp(0f);
        }

        private void SlamStamp(float t)
        {
            if (_stamp == null)
            {
                return;
            }
            float size = _width * 0.62f * 0.55f;
            float spriteSize = Mathf.Max(_stampSprite.bounds.size.x, _stampSprite.bounds.size.y, 0.0001f);
            float scale = size / spriteSize * (2.2f - 1.2f * t);
            Transform st = _stamp.transform;
            st.localPosition = new Vector3(0f, 0.04f, 0f);
            st.localScale = new Vector3(scale, scale, 1f);
            st.localRotation = Quaternion.Euler(0f, 0f, -30f + 20f * t);
            Color c = _stamp.color;
            c.a = Mathf.Clamp01(t * 3f);
            _stamp.color = c;
        }

        private void PlayBurst(Vector3 position)
        {
            if (_burstPrefab == null)
            {
                return;
            }
            if (_burst == null)
            {
                _burst = Instantiate(_burstPrefab, transform);
                foreach (ParticleSystemRenderer r in _burst.GetComponentsInChildren<ParticleSystemRenderer>(true))
                {
                    r.sortingOrder = BurstOrder;
                }
            }
            _burst.transform.position = new Vector3(position.x, position.y, 0f);
            _burst.Clear(true);
            _burst.Play(true);
        }

        private void PlayRewardHit(Vector3 position)
        {
            if (_rewardHitPrefab == null)
            {
                return;
            }
            if (_rewardHit == null)
            {
                _rewardHit = Instantiate(_rewardHitPrefab, transform);
                foreach (ParticleSystemRenderer r in _rewardHit.GetComponentsInChildren<ParticleSystemRenderer>(true))
                {
                    r.sortingOrder = BurstOrder - 1;
                }
            }
            _rewardHit.transform.position = new Vector3(position.x, position.y, 0f);
            _rewardHit.transform.localScale = Vector3.one * 1.6f;
            _rewardHit.Clear(true);
            _rewardHit.Play(true);
        }

        private void Twinkle(Vector3 position, int count, float radius, float size)
        {
            if (_twinkleSprite == null)
            {
                return;
            }
            if (_twinkles == null || _twinkles.Length < 6)
            {
                _twinkles = new SpriteRenderer[6];
                for (int i = 0; i < _twinkles.Length; i++)
                {
                    var go = new GameObject("Twinkle");
                    go.transform.SetParent(transform, false);
                    _twinkles[i] = go.AddComponent<SpriteRenderer>();
                    _twinkles[i].sprite = _twinkleSprite;
                    _twinkles[i].sortingOrder = TwinkleOrder;
                    if (_additiveMaterial != null)
                    {
                        _twinkles[i].sharedMaterial = _additiveMaterial;
                    }
                    go.SetActive(false);
                }
            }
            float spriteSize = Mathf.Max(_twinkleSprite.bounds.size.x, _twinkleSprite.bounds.size.y, 0.0001f);
            for (int i = 0; i < count && i < _twinkles.Length; i++)
            {
                SpriteRenderer sr = _twinkles[i];
                Transform t = sr.transform;
                float angle = (i / (float)count + Random.Range(-0.35f, 0.35f) / count) * Mathf.PI * 2f;
                float dist = radius * Random.Range(0.4f, 1f) * transform.lossyScale.x;
                float s = size * Random.Range(0.75f, 1.25f) / spriteSize * transform.lossyScale.x;
                float delay = Random.Range(0f, 0.15f);
                t.DOKill();
                sr.gameObject.SetActive(true);
                t.position = position + new Vector3(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist, 0f);
                t.localScale = Vector3.zero;
                t.localRotation = Quaternion.identity;
                Sequence seq = DOTween.Sequence().SetTarget(t).SetLink(sr.gameObject, LinkBehaviour.KillOnDisable);
                seq.Insert(delay, t.DOScale(new Vector3(s, s, 1f), 0.16f).SetEase(Ease.OutBack));
                seq.Insert(delay, t.DOLocalRotate(new Vector3(0f, 0f, 90f), 0.45f, RotateMode.FastBeyond360));
                seq.Insert(delay + 0.25f, t.DOScale(Vector3.zero, 0.2f).SetEase(Ease.InQuad));
                seq.OnComplete(() => sr.gameObject.SetActive(false));
            }
        }

        private void SetAlpha(float alpha)
        {
            for (int i = 0; i < _fadeSprites.Length; i++)
            {
                if (_fadeSprites[i] == null) continue;
                Color c = _fadeColors[i];
                c.a *= alpha;
                _fadeSprites[i].color = c;
            }
            foreach (TMP_Text text in _fadeTexts)
            {
                if (text != null) text.alpha = alpha;
            }
        }

        private void SetLidAlpha(float alpha)
        {
            foreach (SpriteRenderer sr in _lidSprites)
            {
                Color c = sr.color;
                c.a = alpha;
                sr.color = c;
            }
        }

        private void KillTweens()
        {
            _sequence?.Kill();
            _sequence = null;
            _punch?.Kill();
            _punch = null;
            _squash?.Kill();
            _squash = null;
        }

        private void OnDisable()
        {
            _sequence = null;
            _punch = null;
            _squash = null;
            _move = null;
        }
    }
}
