using DG.Tweening;
using TMPro;
using UnityEngine;

namespace TinyRoom.UI
{
    public class PowerUpButtonView : MonoBehaviour
    {
        [SerializeField] private SpriteButton _button;
        [SerializeField] private GameObject _countBadge;
        [SerializeField] private TextMeshPro _countText;
        [SerializeField] private GameObject _addBadge;
        [SerializeField] private GameObject _armedGlow;
        [SerializeField] private GameObject _disc;
        [SerializeField] private GameObject _armedDisc;
        [SerializeField] private Transform _icon;

        private Tween _tween;
        private Vector3 _iconScale;

        public SpriteButton Button => _button;
        public Vector3 IconPosition => _icon != null ? _icon.position : transform.position;

        private void Awake()
        {
            if (_button == null || _countBadge == null || _countText == null)
            {
                Debug.LogError("[PowerUpButtonView] Missing references.", this);
            }
            if (_icon != null)
            {
                _iconScale = _icon.localScale;
            }
        }

        public void SetCount(int count)
        {
            _countBadge.SetActive(count > 0);
            _countText.text = count.ToString();
            if (_addBadge != null)
            {
                _addBadge.SetActive(false);
            }
            _button.Interactable = count > 0;
        }

        public void SetArmed(bool armed)
        {
            if (_armedGlow != null) _armedGlow.SetActive(armed);
            if (_armedDisc != null) _armedDisc.SetActive(armed);
            if (_disc != null) _disc.SetActive(!armed);
        }

        public void PlayDeny()
        {
            if (_icon == null)
            {
                return;
            }
            _tween?.Kill(true);
            _icon.localScale = _iconScale;
            _tween = _icon.DOPunchRotation(new Vector3(0f, 0f, 14f), 0.35f, 10, 0.5f).SetLink(gameObject, LinkBehaviour.KillOnDisable);
        }

        public void PlayUse()
        {
            if (_icon == null)
            {
                return;
            }
            _tween?.Kill(true);
            _icon.localScale = _iconScale;
            _tween = _icon.DOPunchScale(_iconScale * 0.25f, 0.3f, 5, 0.5f).SetLink(gameObject, LinkBehaviour.KillOnDisable);
        }

        private void OnDisable()
        {
            _tween = null;
        }
    }
}
