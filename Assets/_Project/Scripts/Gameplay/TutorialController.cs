using System.Collections.Generic;
using DG.Tweening;
using TinyRoom.Data;
using TinyRoom.Gameplay.Room;
using TinyRoom.UI;
using UnityEngine;

namespace TinyRoom.Gameplay
{
    public class TutorialController : MonoBehaviour
    {
        private const string TapTutorialKey = "TinyRoom.TapGuideDone";
        private const string PinchTutorialKey = "TinyRoom.PinchGuideDone";
        private const string LegacyTapTutorialKey = "LEVEL_TAP_TUTORIAL";
        private const string LegacyPinchTutorialKey = "LEVEL_PINCH_TUTORIAL";
        private const int TapTutorialLevel = 1;
        private const int PinchTutorialLevel = 2;
        private const float ShowDelay = 0.5f;
        private const int TextCollectLimit = 3;
        private const float ScreenMargin = 0.2f;

        [SerializeField] private SceneBoard _room;
        [SerializeField] private CollectController _collect;
        [SerializeField] private GameInput _input;
        [SerializeField] private TutorialView _view;
        [SerializeField] private SpriteButton[] _blockedButtons;
        [SerializeField] private string _tapMessage = "Tap the highlighted items to fill the order!";
        [SerializeField] private string _pinchMessage = "Pinch with two fingers to zoom in!";

        private readonly List<ClutterItem> _targets = new List<ClutterItem>();
        private int _orderType = -1;
        private int _orderCount;
        private int _collected;
        private bool _isTapActive;
        private bool _isPinchActive;
        private string _pendingDoneKey;
        private Tween _delay;

        public bool IsShowing => _isTapActive || _isPinchActive;

        private void Awake()
        {
            if (_room == null || _collect == null || _input == null || _view == null)
            {
                Debug.LogError("[TutorialController] Missing references.", this);
                return;
            }
            _collect.ItemCollected += OnItemCollected;
            _input.Zoomed += OnZoomed;
            _view.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            _delay?.Kill();
            if (_collect != null) _collect.ItemCollected -= OnItemCollected;
            if (_input != null) _input.Zoomed -= OnZoomed;
        }

        public void Prepare(StageData level)
        {
            Stop();
            _pendingDoneKey = null;
            int number = level.StageNo;
            if (number == TapTutorialLevel && !IsDone(TapTutorialKey, LegacyTapTutorialKey) && level.Requests.Count > 0)
            {
                _orderType = level.Requests[0].Category;
                _orderCount = level.Requests[0].Amount;
                _collected = 0;
                _isTapActive = true;
                _collect.TapFilter = IsTarget;
                SetButtonsBlocked(true);
                _delay = DOVirtual.DelayedCall(ShowDelay, ShowTap).SetLink(gameObject);
            }
            else if (number == PinchTutorialLevel && !IsDone(PinchTutorialKey, LegacyPinchTutorialKey))
            {
                _isPinchActive = true;
                _delay = DOVirtual.DelayedCall(ShowDelay, ShowPinch).SetLink(gameObject);
            }
        }

        public void Stop()
        {
            _delay?.Kill();
            _delay = null;
            foreach (ClutterItem item in _targets)
            {
                if (item.Visual != null) item.Visual.SetHighlighted(false);
            }
            _targets.Clear();
            _isTapActive = false;
            _isPinchActive = false;
            _collect.TapFilter = null;
            SetButtonsBlocked(false);
            if (_view != null && _view.gameObject.activeSelf)
            {
                _view.Hide();
            }
        }

        public void SaveDoneOnWin()
        {
            if (!string.IsNullOrEmpty(_pendingDoneKey))
            {
                PlayerPrefs.SetInt(_pendingDoneKey, 1);
                _pendingDoneKey = null;
            }
        }

        private static bool IsDone(string key, string legacyKey)
        {
            if (PlayerPrefs.GetInt(key, 0) != 0)
            {
                return true;
            }
            if (PlayerPrefs.GetInt(legacyKey, 0) == 0)
            {
                return false;
            }
            PlayerPrefs.SetInt(key, 1);
            return true;
        }

        private bool IsTarget(ClutterItem item)
        {
            return item.Category == _orderType;
        }

        private void ShowTap()
        {
            RefreshTargets();
            ClutterItem target = PickTarget();
            if (target == null)
            {
                FinishTap();
                return;
            }
            _view.ShowTap(_room.RoomToWorld(target.Bounds.center), _tapMessage, _room.Camera);
        }

        private void ShowPinch()
        {
            Vector3 center = _room.Camera.transform.position;
            center.z = 0f;
            _view.ShowPinch(center, _pinchMessage, FinishPinch);
        }

        private void OnZoomed()
        {
            if (_isPinchActive)
            {
                FinishPinch();
            }
        }

        private void FinishPinch()
        {
            _isPinchActive = false;
            _pendingDoneKey = PinchTutorialKey;
            PlayerPrefs.SetInt(PinchTutorialKey, 1);
            _view.Hide();
        }

        private void OnItemCollected(ClutterItem item)
        {
            if (!_isTapActive || item.Category != _orderType)
            {
                return;
            }
            if (item.Visual != null)
            {
                item.Visual.SetHighlighted(false);
            }
            _targets.Remove(item);
            _collected++;
            if (_collected >= _orderCount)
            {
                FinishTap();
                return;
            }
            ClutterItem next = PickTarget();
            if (next == null)
            {
                FinishTap();
                return;
            }
            if (_collected >= TextCollectLimit)
            {
                _view.Hide();
                _view.gameObject.SetActive(true);
                _view.PointAt(_room.RoomToWorld(next.Bounds.center));
            }
            else
            {
                _view.ShowTap(_room.RoomToWorld(next.Bounds.center), _tapMessage, _room.Camera);
            }
        }

        private void FinishTap()
        {
            _pendingDoneKey = TapTutorialKey;
            Stop();
        }

        private void RefreshTargets()
        {
            _targets.Clear();
            foreach (ClutterItem item in _room.Items)
            {
                if (item.IsActive && item.Category == _orderType)
                {
                    _targets.Add(item);
                    if (item.Visual != null) item.Visual.SetHighlighted(true);
                }
            }
        }

        private ClutterItem PickTarget()
        {
            ClutterItem fallback = null;
            for (int i = _targets.Count - 1; i >= 0; i--)
            {
                ClutterItem item = _targets[i];
                if (!item.IsActive || _room.IsCovered(item))
                {
                    continue;
                }
                if (IsOnScreen(item))
                {
                    return item;
                }
                if (fallback == null)
                {
                    fallback = item;
                }
            }
            if (fallback != null)
            {
                _room.PanIntoView(fallback.Bounds.center, 0.4f);
            }
            return fallback;
        }

        private bool IsOnScreen(ClutterItem item)
        {
            Camera cam = _room.Camera;
            Vector3 world = _room.RoomToWorld(item.Bounds.center);
            float halfH = cam.orthographicSize - ScreenMargin;
            float halfW = cam.orthographicSize * cam.aspect - ScreenMargin;
            Vector3 c = cam.transform.position;
            return Mathf.Abs(world.x - c.x) <= halfW && Mathf.Abs(world.y - c.y) <= halfH;
        }

        private void SetButtonsBlocked(bool blocked)
        {
            if (_blockedButtons == null)
            {
                return;
            }
            foreach (SpriteButton button in _blockedButtons)
            {
                if (button != null)
                {
                    button.Blocked = blocked;
                }
            }
        }
    }
}
