using DG.Tweening;
using UnityEngine;

namespace TinyRoom.UI
{
    public class BoosterBarView : MonoBehaviour
    {
        [SerializeField] private Camera _camera;
        [SerializeField] private Transform[] _buttons;
        [SerializeField] private int _leftButton;
        [SerializeField] private int _rightButton = 2;
        [SerializeField] private float _bottomInset = 0.635f;
        [SerializeField] private float _leftInset = 0.567f;
        [SerializeField] private float _rightInset = 0.54f;
        [SerializeField] private float _entranceDistance = 1.6f;
        [SerializeField] private float _entranceDuration = 0.45f;
        [SerializeField] private float _entranceDelay = 0.05f;
        [SerializeField] private float _entranceStagger = 0.08f;
        [SerializeField] private float _entranceOvershoot = 1.70158f;

        private Vector3[] _docked;
        private Sequence _entrance;

        private void Awake()
        {
            if (_camera == null || _buttons == null || _buttons.Length == 0)
            {
                Debug.LogError("[BoosterBarView] Missing references.", this);
                return;
            }
            Dock();
        }

        public void Dock()
        {
            float height = _camera.orthographicSize * 2f;
            float width = height * _camera.aspect;
            Vector3 center = _camera.transform.position;
            float y = center.y - height * 0.5f + _bottomInset;
            float left = center.x - width * 0.5f + _leftInset;
            float right = center.x + width * 0.5f - _rightInset;
            _docked = new Vector3[_buttons.Length];
            int middleCount = _buttons.Length - 2;
            int middleIndex = 0;
            for (int i = 0; i < _buttons.Length; i++)
            {
                float x;
                if (i == _leftButton)
                {
                    x = left;
                }
                else if (i == _rightButton)
                {
                    x = right;
                }
                else
                {
                    middleIndex++;
                    x = Mathf.Lerp(left, right, middleIndex / (float)(middleCount + 1));
                }
                Vector3 world = new Vector3(x, y, 0f);
                Transform parent = _buttons[i].parent;
                _docked[i] = parent != null ? parent.InverseTransformPoint(world) : world;
                _buttons[i].localPosition = _docked[i];
            }
        }

        public void PlayEntrance()
        {
            if (_docked == null)
            {
                return;
            }
            _entrance?.Kill();
            _entrance = DOTween.Sequence().SetLink(gameObject);
            for (int i = 0; i < _buttons.Length; i++)
            {
                Transform button = _buttons[i];
                button.localPosition = _docked[i] + Vector3.down * _entranceDistance;
                _entrance.Insert(_entranceDelay + _entranceStagger * i,
                    button.DOLocalMove(_docked[i], _entranceDuration).SetEase(Ease.OutBack, _entranceOvershoot));
            }
        }

        private void OnDisable()
        {
            _entrance?.Kill();
            _entrance = null;
        }
    }
}
