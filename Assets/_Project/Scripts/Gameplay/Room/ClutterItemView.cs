using DG.Tweening;
using UnityEngine;

namespace TinyRoom.Gameplay.Room
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class ClutterItemView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private Material _outlineMaterial;
        [SerializeField] private float _pulseScale = 1.06f;
        [SerializeField] private float _pulseDuration = 0.6f;
        [SerializeField] private float _outlineAlphaMin = 0.5f;
        [SerializeField] private Color _cannotTint = new Color(1f, 0.55f, 0.55f, 1f);

        private static readonly int OutlineAlphaId = Shader.PropertyToID("_OutlineAlpha");
        private static readonly int PixelsPerUnitId = Shader.PropertyToID("_PixelsPerUnit");

        private const float CannotSquashTime = 0.06f;
        private const float CannotSquash = 0.06f;
        private const float CannotSettleTime = 0.31f;
        private const float CannotAngle = 7f;
        private const float CannotFrequency = 4f;
        private const float CannotDamping = 7f;
        private const float CannotSquashFrequency = 4f;
        private const float CannotSquashDamping = 9f;
        private const float CannotSquashSpread = 0.7f;
        private const float CannotTintIn = 0.05f;
        private const float CannotTintHold = 0.16f;
        private const float CannotTintTime = 0.4f;

        private Vector3 _basePosition;
        private Quaternion _baseRotation;
        private Vector3 _baseScale;
        private Color _baseColor = Color.white;
        private float _bounceAmount;
        private Tween _poseTween;
        private Tween _highlightTween;
        private Material _baseMaterial;
        private MaterialPropertyBlock _propertyBlock;
        private float _pulse = 1f;
        private bool _isHighlighted;

        public SpriteRenderer Body => _renderer;

        private void Awake()
        {
            if (_renderer == null)
            {
                _renderer = GetComponent<SpriteRenderer>();
            }
            _baseMaterial = _renderer.sharedMaterial;
            _propertyBlock = new MaterialPropertyBlock();
            if (_outlineMaterial == null)
            {
                Debug.LogError("[ClutterItemView] Missing outline material.", this);
            }
        }

        public void Setup(ClutterItem model, int sortingOrder)
        {
            StopAnims();
            gameObject.name = model.Key;
            _renderer.sprite = model.Art;
            _renderer.sortingOrder = sortingOrder;
            _renderer.color = Color.white;
            _renderer.flipX = false;
            _renderer.flipY = false;
            Transform t = transform;
            t.localPosition = model.Pos / SceneBoard.PixelsPerUnit;
            t.localRotation = Quaternion.Euler(0f, 0f, model.Rotation);
            t.localScale = new Vector3(model.Size.x, model.Size.y, 1f);
            _basePosition = t.localPosition;
            _baseRotation = t.localRotation;
            _baseScale = t.localScale;
            gameObject.SetActive(true);
        }

        public void PlayBlocked()
        {
            if (_poseTween != null && _poseTween.IsActive())
            {
                return;
            }
            RestorePose();
            Sequence seq = DOTween.Sequence().SetLink(gameObject, LinkBehaviour.KillOnDisable);
            seq.Append(DOVirtual.Float(0f, CannotSquashTime, CannotSquashTime, t =>
            {
                float s = CannotSquash * (t / CannotSquashTime);
                ApplyPose(0f, new Vector2(1f + s * CannotSquashSpread, 1f - s));
            }).SetEase(Ease.Linear));
            seq.Append(DOVirtual.Float(0f, CannotSettleTime, CannotSettleTime, t =>
            {
                float angle = CannotAngle * Mathf.Sin(t * Mathf.PI * 2f * CannotFrequency) * Decay(t, CannotSettleTime, CannotDamping);
                float s = CannotSquash * Mathf.Cos(t * Mathf.PI * 2f * CannotSquashFrequency) * Decay(t, CannotSettleTime, CannotSquashDamping);
                ApplyPose(angle, new Vector2(1f + s * CannotSquashSpread, 1f - s));
            }).SetEase(Ease.Linear));
            seq.Insert(0f, DOVirtual.Float(0f, CannotTintTime, CannotTintTime, t =>
            {
                _renderer.color = Color.Lerp(_baseColor, _cannotTint, TintAmount(t));
            }).SetEase(Ease.Linear));
            seq.OnComplete(RestorePose);
            _poseTween = seq;
        }

        public void PlayBounce(float strength, float duration)
        {
            _poseTween?.Kill();
            RestorePose();
            _poseTween = DOTween.Punch(() => new Vector3(_bounceAmount, 0f, 0f), v =>
            {
                _bounceAmount = v.x;
                ApplyPose(0f, new Vector2(1f + v.x, 1f + v.x));
            }, new Vector3(strength, 0f, 0f), duration, 4, 0.5f).SetLink(gameObject, LinkBehaviour.KillOnDisable).OnComplete(RestorePose);
        }

        private void ApplyPose(float angle, Vector2 scale)
        {
            Transform t = transform;
            Vector3 pivotLocal = _renderer.sprite != null ? new Vector3(_renderer.sprite.bounds.center.x, _renderer.sprite.bounds.min.y, 0f) : Vector3.zero;
            Vector3 restScale = new Vector3(_baseScale.x * scale.x * _pulse, _baseScale.y * scale.y * _pulse, 1f);
            Quaternion rotation = _baseRotation * Quaternion.Euler(0f, 0f, angle);
            Vector3 restPivot = _baseRotation * Vector3.Scale(pivotLocal, _baseScale);
            Vector3 newPivot = rotation * Vector3.Scale(pivotLocal, restScale);
            t.localScale = restScale;
            t.localRotation = rotation;
            t.localPosition = _basePosition + restPivot - newPivot;
        }

        private void RestorePose()
        {
            _bounceAmount = 0f;
            Transform t = transform;
            t.localPosition = _basePosition;
            t.localRotation = _baseRotation;
            t.localScale = _baseScale;
            if (_renderer != null)
            {
                _renderer.color = _baseColor;
            }
        }

        private static float Decay(float t, float duration, float damping)
        {
            float p = Mathf.Clamp01(t / duration);
            return Mathf.Exp(-damping * t) * (1f - p * p * p);
        }

        private static float TintAmount(float t)
        {
            if (t < CannotTintIn)
            {
                float a = t / -CannotTintIn + 1f;
                return 1f - a * a;
            }
            if (t < CannotTintHold)
            {
                return 1f;
            }
            float f = 1f - Mathf.Clamp01((t - CannotTintHold) / (CannotTintTime - CannotTintHold));
            return f * f;
        }

        public void SetHighlighted(bool highlighted)
        {
            _highlightTween?.Kill();
            _highlightTween = null;
            _renderer.color = Color.white;
            if (!highlighted)
            {
                ResetHighlight();
                return;
            }
            _isHighlighted = true;
            if (_outlineMaterial != null)
            {
                _renderer.sharedMaterial = _outlineMaterial;
            }
            ApplyPulse(0f);
            _highlightTween = DOVirtual.Float(0f, 1f, _pulseDuration, ApplyPulse)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetLink(gameObject, LinkBehaviour.KillOnDisable);
        }

        private void ApplyPulse(float t)
        {
            _pulse = Mathf.Lerp(1f, _pulseScale, t);
            if (_outlineMaterial != null && _renderer.sprite != null)
            {
                _renderer.GetPropertyBlock(_propertyBlock);
                _propertyBlock.SetFloat(OutlineAlphaId, Mathf.Lerp(_outlineAlphaMin, 1f, t));
                _propertyBlock.SetFloat(PixelsPerUnitId, _renderer.sprite.pixelsPerUnit);
                _renderer.SetPropertyBlock(_propertyBlock);
            }
            if (_poseTween == null || !_poseTween.IsActive())
            {
                ApplyPose(0f, Vector2.one);
            }
        }

        private void ResetHighlight()
        {
            if (!_isHighlighted)
            {
                return;
            }
            _isHighlighted = false;
            _pulse = 1f;
            if (_renderer != null)
            {
                _renderer.sharedMaterial = _baseMaterial;
                _propertyBlock.Clear();
                _renderer.SetPropertyBlock(_propertyBlock);
            }
            if (_poseTween == null || !_poseTween.IsActive())
            {
                RestorePose();
            }
        }

        public void Hide()
        {
            StopAnims();
            gameObject.SetActive(false);
        }

        private void StopAnims()
        {
            _poseTween?.Kill();
            _poseTween = null;
            _highlightTween?.Kill();
            _highlightTween = null;
            ResetHighlight();
            if (_renderer != null)
            {
                _renderer.color = Color.white;
            }
        }

        private void OnDisable()
        {
            _poseTween = null;
            _highlightTween = null;
        }
    }
}
