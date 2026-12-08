using System;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace TinyRoom.UI
{
    public class TutorialView : MonoBehaviour
    {
        [SerializeField] private TutorialHandView _tapHand;
        [SerializeField] private TutorialHandView _pinchHandA;
        [SerializeField] private TutorialHandView _pinchHandB;
        [SerializeField] private Transform _bubble;
        [SerializeField] private TextMeshPro _bubbleText;
        [SerializeField] private SpriteButton _okButton;
        [SerializeField] private Vector2 _bubbleSize = new Vector2(1.6f, 1.2f);
        [SerializeField] private float _bubbleGap = 0.9f;
        [SerializeField] private float _pinchBubbleOffset = 1.8f;
        [SerializeField] private float _pinchStartGap = 0.15f;
        [SerializeField] private float _pinchEndGap = 0.8f;
        [SerializeField] private float _screenMargin = 0.2f;

        private Vector3 _bubbleScale;
        private Tween _bubbleTween;
        private Action _onOk;

        public bool IsShowing => gameObject.activeSelf;

        private void Awake()
        {
            if (_tapHand == null || _bubble == null || _bubbleText == null)
            {
                Debug.LogError("[TutorialView] Missing references.", this);
                return;
            }
            _bubbleScale = _bubble.localScale;
            if (_okButton != null)
            {
                _okButton.Clicked += HandleOk;
            }
        }

        private void OnDestroy()
        {
            if (_okButton != null)
            {
                _okButton.Clicked -= HandleOk;
            }
        }

        public void ShowTap(Vector3 target, string message, Camera camera)
        {
            gameObject.SetActive(true);
            HidePinch();
            _tapHand.PlayTouch(target);
            ShowBubble(message, BubblePosition(target, camera), false);
        }

        public void PointAt(Vector3 target)
        {
            _tapHand.PlayTouch(target);
        }

        public void ShowPinch(Vector3 center, string message, Action onOk)
        {
            gameObject.SetActive(true);
            _tapHand.Stop();
            const float diagonal = 0.7071f;
            var dir = new Vector3(diagonal, diagonal, 0f);
            _pinchHandA.PlayDrag(center + dir * _pinchStartGap, center + dir * _pinchEndGap, 0.6f);
            _pinchHandB.PlayDrag(center - dir * _pinchStartGap, center - dir * _pinchEndGap, 0.6f);
            _onOk = onOk;
            ShowBubble(message, center + Vector3.up * _pinchBubbleOffset, onOk != null);
        }

        public void Hide()
        {
            _tapHand.Stop();
            HidePinch();
            _bubbleTween?.Kill();
            _bubble.gameObject.SetActive(false);
            gameObject.SetActive(false);
        }

        private void HidePinch()
        {
            if (_pinchHandA != null) _pinchHandA.Stop();
            if (_pinchHandB != null) _pinchHandB.Stop();
        }

        private void ShowBubble(string message, Vector3 position, bool showButton)
        {
            _bubbleText.text = message;
            if (_okButton != null)
            {
                _okButton.gameObject.SetActive(showButton);
            }
            _bubble.gameObject.SetActive(true);
            _bubble.position = new Vector3(position.x, position.y, 0f);
            _bubbleTween?.Kill();
            _bubble.localScale = _bubbleScale * 0.02f;
            _bubbleTween = _bubble.DOScale(_bubbleScale, 0.2f).SetEase(Ease.OutBack).SetLink(gameObject);
        }

        private Vector3 BubblePosition(Vector3 target, Camera camera)
        {
            float halfH = camera.orthographicSize;
            float halfW = halfH * camera.aspect;
            Vector3 c = camera.transform.position;
            float y = target.y < c.y ? target.y + _bubbleGap + _bubbleSize.y * 0.5f : target.y - _bubbleGap - _bubbleSize.y * 0.5f;
            float x = Mathf.Clamp(target.x, c.x - halfW + _bubbleSize.x + _screenMargin, c.x + halfW - _bubbleSize.x - _screenMargin);
            return new Vector3(x, y, 0f);
        }

        private void HandleOk()
        {
            Action action = _onOk;
            _onOk = null;
            Hide();
            action?.Invoke();
        }
    }
}
