using DG.Tweening;
using UnityEngine;

namespace TinyRoom.Gameplay.Room
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class RoomItemView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private Color _highlightColor = new Color(1f, 0.93f, 0.55f, 1f);
        [SerializeField] private Color _cannotTint = new Color(1f, 0.55f, 0.55f, 1f);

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

        private Vector3 _restPosition;
        private Quaternion _restRotation;
        private Vector3 _restScale;
        private Color _restColor = Color.white;
        private float _punchAmount;
        private Tween _poseTween;
        private Tween _highlightTween;

        public SpriteRenderer Renderer => _renderer;

        private void Awake()
        {
            if (_renderer == null)
            {
                _renderer = GetComponent<SpriteRenderer>();
            }
        }

        public void Init(RoomItemModel model, int sortingOrder)
        {
            StopAnims();
            gameObject.name = model.Id;
            _renderer.sprite = model.Sprite;
            _renderer.sortingOrder = sortingOrder;
            _renderer.color = Color.white;
            _renderer.flipX = false;
            _renderer.flipY = false;
            Transform t = transform;
            t.localPosition = model.Position / RoomView.PixelsPerUnit;
            t.localRotation = Quaternion.Euler(0f, 0f, model.Angle);
            t.localScale = new Vector3(model.Scale.x, model.Scale.y, 1f);
            _restPosition = t.localPosition;
            _restRotation = t.localRotation;
            _restScale = t.localScale;
            gameObject.SetActive(true);
        }

        public void PlayCannotMove()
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
                SetPose(0f, new Vector2(1f + s * CannotSquashSpread, 1f - s));
            }).SetEase(Ease.Linear));
            seq.Append(DOVirtual.Float(0f, CannotSettleTime, CannotSettleTime, t =>
            {
                float angle = CannotAngle * Mathf.Sin(t * Mathf.PI * 2f * CannotFrequency) * Decay(t, CannotSettleTime, CannotDamping);
                float s = CannotSquash * Mathf.Cos(t * Mathf.PI * 2f * CannotSquashFrequency) * Decay(t, CannotSettleTime, CannotSquashDamping);
                SetPose(angle, new Vector2(1f + s * CannotSquashSpread, 1f - s));
            }).SetEase(Ease.Linear));
            seq.Insert(0f, DOVirtual.Float(0f, CannotTintTime, CannotTintTime, t =>
            {
                _renderer.color = Color.Lerp(_restColor, _cannotTint, TintAmount(t));
            }).SetEase(Ease.Linear));
            seq.OnComplete(RestorePose);
            _poseTween = seq;
        }

        public void PlayPunch(float strength, float duration)
        {
            _poseTween?.Kill();
            RestorePose();
            _poseTween = DOTween.Punch(() => new Vector3(_punchAmount, 0f, 0f), v =>
            {
                _punchAmount = v.x;
                SetPose(0f, new Vector2(1f + v.x, 1f + v.x));
            }, new Vector3(strength, 0f, 0f), duration, 4, 0.5f).SetLink(gameObject, LinkBehaviour.KillOnDisable).OnComplete(RestorePose);
        }

        private void SetPose(float angle, Vector2 scale)
        {
            Transform t = transform;
            Vector3 pivotLocal = _renderer.sprite != null ? new Vector3(_renderer.sprite.bounds.center.x, _renderer.sprite.bounds.min.y, 0f) : Vector3.zero;
            Vector3 restScale = new Vector3(_restScale.x * scale.x, _restScale.y * scale.y, 1f);
            Quaternion rotation = _restRotation * Quaternion.Euler(0f, 0f, angle);
            Vector3 restPivot = _restRotation * Vector3.Scale(pivotLocal, _restScale);
            Vector3 newPivot = rotation * Vector3.Scale(pivotLocal, restScale);
            t.localScale = restScale;
            t.localRotation = rotation;
            t.localPosition = _restPosition + restPivot - newPivot;
        }

        private void RestorePose()
        {
            _punchAmount = 0f;
            Transform t = transform;
            t.localPosition = _restPosition;
            t.localRotation = _restRotation;
            t.localScale = _restScale;
            if (_renderer != null)
            {
                _renderer.color = _restColor;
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
            if (highlighted)
            {
                _highlightTween = _renderer
                    .DOColor(_highlightColor, 0.45f)
                    .SetLoops(-1, LoopType.Yoyo)
                    .SetEase(Ease.InOutSine)
                    .SetLink(gameObject, LinkBehaviour.KillOnDisable);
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
