using System.Collections.Generic;
using DG.Tweening;
using TinyRoom.Data;
using UnityEngine;

namespace TinyRoom.Gameplay.Room
{
    public class SceneBoard : MonoBehaviour
    {
        public const float PixelsPerUnit = 156f;
        public const int ItemSortingStep = 2;
        private const float MinRoomWidth = 720f;
        private const float RoomHeight = 10f;
        private const float MaxZoom = 2f;
        private const float TourMargin = 10f / PixelsPerUnit;
        private const float TourMinOffset = 100f / PixelsPerUnit;
        private const float TourSideDuration = 0.8f;
        private const float TourCrossDuration = 1.6f;
        private const float TourPause = 0.1f;

        [SerializeField] private Camera _camera;
        [SerializeField] private Transform _content;
        [SerializeField] private SpriteRenderer _background;
        [SerializeField] private Transform _itemParent;
        [SerializeField] private ClutterItemView _itemPrefab;

        private readonly List<ClutterItem> _items = new List<ClutterItem>();
        private readonly Stack<ClutterItemView> _pool = new Stack<ClutterItemView>();
        private readonly List<ClutterItemView> _active = new List<ClutterItemView>();
        private float _roomWidth;
        private float _baseScale = 1f;
        private float _zoom = 1f;
        private Tween _panTween;
        private Sequence _tour;

        public IReadOnlyList<ClutterItem> Items => _items;
        public bool IsTouring => _tour != null && _tour.IsActive() && _tour.IsPlaying();
        public float Zoom => _zoom;
        public Camera Camera => _camera;

        private void Awake()
        {
            if (_camera == null || _content == null || _background == null || _itemParent == null || _itemPrefab == null)
            {
                Debug.LogError("[SceneBoard] Missing references.", this);
            }
        }

        public void Build(StageData level, RoomArtLibrary library)
        {
            Clear();

            Sprite background = library.GetBackground(level.Backdrop);
            if (background == null)
            {
                Debug.LogError($"[SceneBoard] Background '{level.Backdrop}' not found.");
            }
            _background.sprite = background;

            for (int i = 0; i < level.Pieces.Count; i++)
            {
                ClutterItemData data = level.Pieces[i];
                Sprite sprite = library.GetItemSprite(data.Key);
                if (sprite == null)
                {
                    Debug.LogError($"[SceneBoard] Item sprite '{data.Key}' not found.");
                }
                var model = new ClutterItem(i, data, sprite, library.GetShape(data.Key));
                ClutterItemView view = _pool.Count > 0 ? _pool.Pop() : Instantiate(_itemPrefab, _itemParent);
                view.Setup(model, i * ItemSortingStep);
                model.Visual = view;
                _active.Add(view);
                _items.Add(model);
            }

            float width = background != null ? background.rect.width : MinRoomWidth;
            if (level.BoardWidth > 0f && level.BoardWidth < width)
            {
                width = level.BoardWidth;
            }
            if (width < MinRoomWidth)
            {
                width = MinRoomWidth;
            }
            _roomWidth = width / PixelsPerUnit;

            Vector2 cameraSize = CameraSize();
            _baseScale = Mathf.Max(cameraSize.x / _roomWidth, cameraSize.y / RoomHeight);
            _zoom = 1f;
            _content.localPosition = Vector3.zero;
            ApplyView();
        }

        public void Clear()
        {
            StopTour();
            _panTween?.Kill();
            _panTween = null;
            foreach (ClutterItemView view in _active)
            {
                if (view != null)
                {
                    view.Hide();
                    _pool.Push(view);
                }
            }
            _active.Clear();
            _items.Clear();
        }

        public ClutterItem ItemAt(Vector2 roomPoint)
        {
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                ClutterItem item = _items[i];
                if (item.IsActive && item.HitTest(roomPoint))
                {
                    return item;
                }
            }
            return null;
        }

        public bool IsCovered(ClutterItem item)
        {
            return ShapeMath.IsHidden(item, _items);
        }

        public void Remove(ClutterItem item)
        {
            item.IsActive = false;
            if (item.Visual != null)
            {
                item.Visual.Hide();
            }
        }

        public int CountAlive(int type)
        {
            int count = 0;
            foreach (ClutterItem item in _items)
            {
                if (item.IsActive && item.Category == type)
                {
                    count++;
                }
            }
            return count;
        }

        public Vector2 ScreenToRoom(Vector2 screenPosition)
        {
            Vector3 world = _camera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, -_camera.transform.position.z));
            Vector3 local = _content.InverseTransformPoint(world);
            return new Vector2(local.x, local.y) * PixelsPerUnit;
        }

        public Vector3 RoomToWorld(Vector2 roomPosition)
        {
            return _content.TransformPoint(roomPosition / PixelsPerUnit);
        }

        public Vector3 ScreenToWorld(Vector2 screenPosition)
        {
            Vector3 world = _camera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, -_camera.transform.position.z));
            world.z = 0f;
            return world;
        }

        public float WorldScale => _content.lossyScale.x;

        public void Pan(Vector2 worldDelta)
        {
            StopTour();
            _panTween?.Kill();
            _content.localPosition += new Vector3(worldDelta.x, worldDelta.y, 0f);
            ApplyView();
        }

        public void ZoomAround(float zoom, Vector3 worldPivot)
        {
            StopTour();
            _panTween?.Kill();
            zoom = Mathf.Clamp(zoom, 1f, MaxZoom);
            float ratio = zoom / _zoom;
            _zoom = zoom;
            Vector3 position = _content.localPosition;
            _content.localPosition = new Vector3(
                worldPivot.x - (worldPivot.x - position.x) * ratio,
                worldPivot.y - (worldPivot.y - position.y) * ratio,
                0f);
            ApplyView();
        }

        public void PanIntoView(Vector2 roomPoint, float duration)
        {
            StopTour();
            _panTween?.Kill();
            Vector3 world = RoomToWorld(roomPoint);
            Vector3 target = _content.localPosition - new Vector3(world.x, world.y, 0f);
            target = Clamp(target);
            _panTween = _content.DOLocalMove(target, duration).SetEase(Ease.OutCubic).SetLink(gameObject);
        }

        public void PlayTour()
        {
            float offset = (_roomWidth * _baseScale - CameraSize().x) * 0.5f - TourMargin;
            if (offset < TourMinOffset)
            {
                return;
            }
            StopTour();
            _panTween?.Kill();
            _tour = DOTween.Sequence()
                .Append(_content.DOLocalMoveX(offset, TourSideDuration).SetEase(Ease.InOutSine))
                .AppendInterval(TourPause)
                .Append(_content.DOLocalMoveX(-offset, TourCrossDuration).SetEase(Ease.InOutSine))
                .AppendInterval(TourPause)
                .Append(_content.DOLocalMoveX(0f, TourSideDuration).SetEase(Ease.InOutSine))
                .SetLink(gameObject);
        }

        public void StopTour()
        {
            if (_tour != null)
            {
                _tour.Kill();
                _tour = null;
            }
        }

        private void ApplyView()
        {
            float scale = _baseScale * _zoom;
            _content.localScale = new Vector3(scale, scale, 1f);
            _content.localPosition = Clamp(_content.localPosition);
        }

        private Vector3 Clamp(Vector3 position)
        {
            float scale = _baseScale * _zoom;
            Vector2 cameraSize = CameraSize();
            float maxX = Mathf.Max(0f, (scale * _roomWidth - cameraSize.x) * 0.5f);
            float maxY = Mathf.Max(0f, (scale * RoomHeight - cameraSize.y) * 0.5f);
            return new Vector3(Mathf.Clamp(position.x, -maxX, maxX), Mathf.Clamp(position.y, -maxY, maxY), 0f);
        }

        private Vector2 CameraSize()
        {
            float height = _camera.orthographicSize * 2f;
            return new Vector2(height * _camera.aspect, height);
        }
    }
}
