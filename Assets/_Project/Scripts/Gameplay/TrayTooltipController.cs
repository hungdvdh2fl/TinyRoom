using System.Collections.Generic;
using DG.Tweening;
using TinyRoom.Data;
using TinyRoom.Gameplay.Room;
using TinyRoom.UI;
using UnityEngine;

namespace TinyRoom.Gameplay
{
    public class TrayTooltipController : MonoBehaviour
    {
        [SerializeField] private CollectController _collect;
        [SerializeField] private RoomArtLibrary _library;
        [SerializeField] private TrayTooltipView _view;
        [SerializeField] private float _landAnimDuration = 0.22f;
        [SerializeField] private float _tipOffset = 0.02f;

        private readonly Queue<ClutterItem> _queue = new Queue<ClutterItem>();
        private readonly List<Tween> _landDelays = new List<Tween>();
        private ClutterItem _current;
        private bool _isActive;

        private void Awake()
        {
            if (_collect == null || _library == null || _view == null)
            {
                Debug.LogError("[TrayTooltipController] Missing references.", this);
                enabled = false;
                return;
            }
            _collect.TrayItemLanded += OnTrayItemLanded;
            _collect.TrayShrunk += OnTrayShrunk;
        }

        private void OnDestroy()
        {
            if (_collect != null)
            {
                _collect.TrayItemLanded -= OnTrayItemLanded;
                _collect.TrayShrunk -= OnTrayShrunk;
            }
            KillLandDelays();
        }

        public void BeginRound()
        {
            Clear();
            _isActive = enabled;
        }

        public void StopRound()
        {
            _isActive = false;
            Clear();
        }

        private void Clear()
        {
            KillLandDelays();
            _queue.Clear();
            _current = null;
            if (_view != null)
            {
                _view.Stop();
            }
        }

        private void KillLandDelays()
        {
            foreach (Tween tween in _landDelays)
            {
                tween?.Kill();
            }
            _landDelays.Clear();
        }

        private void OnTrayItemLanded(ClutterItem item)
        {
            if (!_isActive)
            {
                return;
            }
            Tween delay = null;
            delay = DOVirtual.DelayedCall(_landAnimDuration, () =>
            {
                _landDelays.Remove(delay);
                _queue.Enqueue(item);
                TryShowNext();
            }).SetLink(gameObject);
            _landDelays.Add(delay);
        }

        private void OnTrayShrunk()
        {
            if (!_isActive || _current == null)
            {
                return;
            }
            if (_collect.TryGetTraySlot(_current, out HoldSlotView slot))
            {
                _view.MoveTo(TipOf(slot));
                return;
            }
            _current = null;
            _view.Stop();
            TryShowNext();
        }

        private void TryShowNext()
        {
            if (!_isActive || _current != null)
            {
                return;
            }
            while (_queue.Count > 0)
            {
                ClutterItem item = _queue.Dequeue();
                if (!_collect.TryGetTraySlot(item, out HoldSlotView slot))
                {
                    continue;
                }
                string label = _library.GetTypeName(item.Category);
                if (string.IsNullOrEmpty(label))
                {
                    continue;
                }
                _current = item;
                _view.Show(label, TipOf(slot), OnShowDone);
                return;
            }
        }

        private void OnShowDone()
        {
            _current = null;
            TryShowNext();
        }

        private Vector3 TipOf(HoldSlotView slot)
        {
            Vector3 center = slot.ItemTarget;
            return new Vector3(center.x, center.y - slot.IconWorldSize * 0.5f - _tipOffset, 0f);
        }
    }
}
