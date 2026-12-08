using System;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace TinyRoom.UI
{
    public class DialogView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _blackout;
        [SerializeField] private Transform _root;
        [SerializeField] private TextMeshPro _titleText;
        [SerializeField] private TextMeshPro _infoText;
        [SerializeField] private SpriteButton _primaryButton;
        [SerializeField] private TextMeshPro _primaryText;
        [SerializeField] private SpriteButton _secondaryButton;
        [SerializeField] private TextMeshPro _secondaryText;
        [SerializeField] private SpriteButton _closeButton;

        private float _blackoutAlpha = 0.86f;
        private Sequence _sequence;
        private Action _onPrimary;
        private Action _onSecondary;
        private Action _onClose;

        public bool IsOpen => gameObject.activeSelf;

        private void Awake()
        {
            if (_root == null || _primaryButton == null)
            {
                Debug.LogError("[DialogView] Missing references.", this);
            }
            if (_blackout != null)
            {
                _blackoutAlpha = _blackout.color.a;
            }
            _primaryButton.Clicked += HandlePrimary;
            if (_secondaryButton != null) _secondaryButton.Clicked += HandleSecondary;
            if (_closeButton != null) _closeButton.Clicked += HandleClose;
        }

        private void OnDestroy()
        {
            if (_primaryButton != null) _primaryButton.Clicked -= HandlePrimary;
            if (_secondaryButton != null) _secondaryButton.Clicked -= HandleSecondary;
            if (_closeButton != null) _closeButton.Clicked -= HandleClose;
        }

        public void Show(string title, string info, string primaryLabel, Action onPrimary, string secondaryLabel = null, Action onSecondary = null, Action onClose = null)
        {
            _onPrimary = onPrimary;
            _onSecondary = onSecondary;
            _onClose = onClose;
            if (_titleText != null && title != null) _titleText.text = title;
            if (_infoText != null && info != null) _infoText.text = info;
            if (_primaryText != null && primaryLabel != null) _primaryText.text = primaryLabel;
            if (_secondaryText != null && secondaryLabel != null) _secondaryText.text = secondaryLabel;
            if (_closeButton != null) _closeButton.gameObject.SetActive(onClose != null);

            gameObject.SetActive(true);
            _sequence?.Kill();
            _sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject, LinkBehaviour.KillOnDisable);
            if (_blackout != null)
            {
                Color c = _blackout.color;
                c.a = 0f;
                _blackout.color = c;
                _sequence.Join(_blackout.DOFade(_blackoutAlpha, 0.2f));
            }
            _root.localScale = Vector3.one * 0.6f;
            _sequence.Join(_root.DOScale(Vector3.one, 0.3f).SetEase(Ease.OutBack));
        }

        public void Hide()
        {
            _sequence?.Kill();
            _sequence = null;
            gameObject.SetActive(false);
        }

        private void HandlePrimary()
        {
            Action action = _onPrimary;
            Hide();
            action?.Invoke();
        }

        private void HandleSecondary()
        {
            Action action = _onSecondary;
            Hide();
            action?.Invoke();
        }

        private void HandleClose()
        {
            Action action = _onClose;
            Hide();
            action?.Invoke();
        }
    }
}
