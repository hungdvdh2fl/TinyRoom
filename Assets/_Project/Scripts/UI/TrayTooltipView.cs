using System;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace TinyRoom.UI
{
    public class TrayTooltipView : MonoBehaviour
    {
        [SerializeField] private Camera _camera;
        [SerializeField] private Transform _body;
        [SerializeField] private SpriteRenderer _baseLeft;
        [SerializeField] private SpriteRenderer _baseRight;
        [SerializeField] private SpriteRenderer _arrow;
        [SerializeField] private TextMeshPro _text;
        [SerializeField] private float _padding = 0.3f;
        [SerializeField] private float _minHalfWidth = 0.55f;
        [SerializeField] private float _screenMargin = 0.08f;
        [SerializeField] private float _scaleInDuration = 0.25f;
        [SerializeField] private float _holdDuration = 2f;
        [SerializeField] private float _fadeDuration = 1f;
        [SerializeField] private float _followDuration = 0.2f;

        private Vector3 _fullScale;
        private float _arrowBaseY;
        private float _halfWidth;
        private Sequence _sequence;
        private Tween _moveTween;
        private Color _baseColor;
        private Color _arrowColor;

        private void Awake()
        {
            if (_camera == null || _body == null || _baseLeft == null || _baseRight == null || _arrow == null || _text == null)
            {
                Debug.LogError("[TrayTooltipView] Missing references.", this);
                enabled = false;
                return;
            }
            _fullScale = transform.localScale;
            _arrowBaseY = _arrow.transform.localPosition.y;
            _baseColor = _baseLeft.color;
            _arrowColor = _arrow.color;
        }

        public void Show(string label, Vector3 tip, Action onDone)
        {
            Stop();
            gameObject.SetActive(true);
            Layout(label);
            transform.position = new Vector3(tip.x, tip.y, transform.position.z);
            ApplyClamp();
            SetAlpha(1f);
            transform.localScale = Vector3.zero;
            _sequence = DOTween.Sequence().SetLink(gameObject, LinkBehaviour.KillOnDisable);
            _sequence.Append(transform.DOScale(_fullScale, _scaleInDuration).SetEase(Ease.OutBack));
            _sequence.AppendInterval(_holdDuration);
            _sequence.Append(DOVirtual.Float(1f, 0f, _fadeDuration, SetAlpha));
            _sequence.OnComplete(() =>
            {
                _sequence = null;
                Stop();
                onDone?.Invoke();
            });
        }

        public void MoveTo(Vector3 tip)
        {
            if (!gameObject.activeSelf)
            {
                return;
            }
            _moveTween?.Kill();
            _moveTween = DOTween.To(() => transform.position, p =>
            {
                transform.position = p;
                ApplyClamp();
            }, new Vector3(tip.x, tip.y, transform.position.z), _followDuration)
                .SetEase(Ease.OutQuad)
                .SetLink(gameObject, LinkBehaviour.KillOnDisable);
        }

        public void Stop()
        {
            _sequence?.Kill();
            _sequence = null;
            _moveTween?.Kill();
            _moveTween = null;
            if (_fullScale != Vector3.zero)
            {
                transform.localScale = _fullScale;
            }
            gameObject.SetActive(false);
        }

        private void Layout(string label)
        {
            _text.text = label;
            _text.textWrappingMode = TextWrappingModes.NoWrap;
            Vector2 preferred = _text.GetPreferredValues(label);
            Vector2 rect = _text.rectTransform.sizeDelta;
            _text.rectTransform.sizeDelta = new Vector2(preferred.x, rect.y);
            _halfWidth = Mathf.Max(_minHalfWidth, preferred.x * 0.5f + _padding);
            SetHalfWidth(_baseLeft);
            SetHalfWidth(_baseRight);
            float arrowHeight = _arrow.sprite != null ? _arrow.sprite.bounds.size.y * _arrow.transform.localScale.y : 0f;
            _body.localPosition = new Vector3(0f, -(_arrowBaseY + arrowHeight), _body.localPosition.z);
        }

        private void SetHalfWidth(SpriteRenderer sr)
        {
            float scaleX = Mathf.Max(Mathf.Abs(sr.transform.localScale.x), 0.0001f);
            sr.size = new Vector2(_halfWidth / scaleX, sr.size.y);
        }

        private void ApplyClamp()
        {
            float scale = Mathf.Abs(_fullScale.x);
            float halfW = _halfWidth * scale;
            float camHalfW = _camera.orthographicSize * _camera.aspect;
            float camX = _camera.transform.position.x;
            float minX = camX - camHalfW + _screenMargin + halfW;
            float maxX = camX + camHalfW - _screenMargin - halfW;
            float x = transform.position.x;
            float target = minX > maxX ? camX : Mathf.Clamp(x, minX, maxX);
            float shift = scale > 0.0001f ? (target - x) / scale : 0f;
            Vector3 body = _body.localPosition;
            _body.localPosition = new Vector3(shift, body.y, body.z);
            Vector3 arrow = _arrow.transform.localPosition;
            _arrow.transform.localPosition = new Vector3(-shift, arrow.y, arrow.z);
        }

        private void SetAlpha(float alpha)
        {
            Color b = _baseColor;
            b.a = _baseColor.a * alpha;
            _baseLeft.color = b;
            _baseRight.color = b;
            Color a = _arrowColor;
            a.a = _arrowColor.a * alpha;
            _arrow.color = a;
            _text.alpha = alpha;
        }
    }
}
