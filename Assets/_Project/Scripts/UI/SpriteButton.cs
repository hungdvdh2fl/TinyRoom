using System;
using DG.Tweening;
using TinyRoom.Core;
using UnityEngine;

namespace TinyRoom.UI
{
    [RequireComponent(typeof(Collider))]
    public class SpriteButton : MonoBehaviour
    {
        [SerializeField] private Transform _pressTarget;
        [SerializeField] private float _pressScale = 0.92f;

        private Vector3 _restScale = Vector3.one;
        private Tween _tween;
        private bool _isPressed;

        public event Action Clicked;

        public bool Interactable { get; set; } = true;

        public bool Blocked { get; set; }

        private void Awake()
        {
            if (_pressTarget == null)
            {
                _pressTarget = transform;
            }
            _restScale = _pressTarget.localScale;
        }

        private void OnDisable()
        {
            _tween?.Kill();
            _tween = null;
            _isPressed = false;
            if (_pressTarget != null)
            {
                _pressTarget.localScale = _restScale;
            }
        }

        public void Press()
        {
            if (!Interactable || Blocked)
            {
                return;
            }
            _isPressed = true;
            _tween?.Kill();
            _tween = _pressTarget.DOScale(_restScale * _pressScale, 0.08f).SetUpdate(true).SetLink(gameObject, LinkBehaviour.KillOnDisable);
        }

        public void Release(bool click)
        {
            if (!_isPressed)
            {
                return;
            }
            _isPressed = false;
            _tween?.Kill();
            _tween = _pressTarget.DOScale(_restScale, 0.15f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject, LinkBehaviour.KillOnDisable);
            if (click && Interactable && !Blocked)
            {
                AudioService.Play(SfxType.ButtonClick);
                Clicked?.Invoke();
            }
        }
    }
}
