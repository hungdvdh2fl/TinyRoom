using DG.Tweening;
using UnityEngine;

namespace TinyRoom.UI
{
    public class TraySlotView : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private SpriteRenderer _icon;
        [SerializeField] private SpriteRenderer[] _backgrounds;
        [SerializeField] private float _iconMaxSize = 0.4f;
        [SerializeField] private GameObject _lockedRoot;
        [SerializeField] private SpriteButton _unlockButton;
        [SerializeField] private Color _warnColor = new Color(1f, 0.55f, 0.45f, 1f);

        private Color[] _backgroundColors;
        private Tween _warnTween;
        private Tween _landPunch;
        private Vector3 _rootScale;

        public SpriteButton UnlockButton => _unlockButton;
        public Vector3 ItemTarget => _icon.transform.position;
        public float IconWorldSize => _iconMaxSize * transform.lossyScale.x;

        private void Awake()
        {
            if (_root == null || _icon == null || _lockedRoot == null || _unlockButton == null)
            {
                Debug.LogError("[TraySlotView] Missing references.", this);
            }
            _rootScale = _root.transform.localScale;
            _backgroundColors = new Color[_backgrounds == null ? 0 : _backgrounds.Length];
            for (int i = 0; i < _backgroundColors.Length; i++)
            {
                _backgroundColors[i] = _backgrounds[i].color;
            }
        }

        public void SetLocked(bool locked)
        {
            _root.SetActive(!locked);
            _lockedRoot.SetActive(locked);
            if (locked)
            {
                SetItem(null, false, false);
            }
        }

        public void SetItem(Sprite sprite, bool mirrorX, bool mirrorY)
        {
            _icon.sprite = sprite;
            _icon.enabled = sprite != null;
            if (sprite == null)
            {
                return;
            }
            Vector2 size = sprite.bounds.size;
            float scale = _iconMaxSize / Mathf.Max(size.x, size.y, 0.0001f);
            _icon.transform.localScale = new Vector3(mirrorX ? -scale : scale, mirrorY ? -scale : scale, 1f);
        }

        public void PlayLand()
        {
            _landPunch?.Kill(true);
            _root.transform.localScale = _rootScale;
            _landPunch = _root.transform.DOPunchScale(_rootScale * 0.15f, 0.22f, 1, 0f).SetLink(gameObject, LinkBehaviour.KillOnDisable);
        }

        public void PlayShiftFrom(Vector3 fromIconPosition)
        {
            Transform icon = _icon.transform;
            icon.DOKill(true);
            Vector3 rest = icon.localPosition;
            icon.position = new Vector3(fromIconPosition.x, fromIconPosition.y, icon.position.z);
            icon.DOLocalMove(rest, 0.2f).SetEase(Ease.OutQuad).SetLink(gameObject, LinkBehaviour.KillOnDisable);
        }

        public void PlayUnlock()
        {
            _root.transform.DOKill(true);
            _root.transform.localScale = _rootScale * 0.5f;
            _root.transform.DOScale(_rootScale, 0.26f).SetEase(Ease.OutBack).SetLink(gameObject, LinkBehaviour.KillOnDisable);
        }

        public void SetWarn(bool warn)
        {
            _warnTween?.Kill();
            _warnTween = null;
            for (int i = 0; i < _backgroundColors.Length; i++)
            {
                _backgrounds[i].color = _backgroundColors[i];
            }
            if (!warn || _backgrounds == null)
            {
                return;
            }
            Sequence seq = DOTween.Sequence().SetLoops(-1, LoopType.Yoyo).SetLink(gameObject, LinkBehaviour.KillOnDisable);
            for (int i = 0; i < _backgrounds.Length; i++)
            {
                seq.Join(_backgrounds[i].DOColor(_warnColor, 0.7f));
            }
            _warnTween = seq;
        }

        private void OnDisable()
        {
            _warnTween = null;
            _landPunch = null;
        }
    }
}
