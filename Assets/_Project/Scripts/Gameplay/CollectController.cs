using System;
using System.Collections.Generic;
using DG.Tweening;
using TinyRoom.Core;
using TinyRoom.Data;
using TinyRoom.Gameplay.Room;
using TinyRoom.UI;
using UnityEngine;

namespace TinyRoom.Gameplay
{
    public enum FailReason
    {
        None = 0,
        Timeout = 1,
        TrayFull = 2
    }

    public class CollectController : MonoBehaviour
    {
        private const float SmartTouchRadiusDefault = 24f;

        [SerializeField] private RoomView _room;
        [SerializeField] private HudView _hud;
        [SerializeField] private ItemFlights _flights;
        [SerializeField] private RoomArtLibrary _library;
        [SerializeField] private int _initialBaskets = 2;
        [SerializeField] private int _initialSlots = 5;
        [SerializeField] private float _smartTouchRadius = SmartTouchRadiusDefault;
        [SerializeField] private float _rowSpacing = 0.892f;
        [SerializeField] private float _rowSlideDuration = 0.4f;
        [SerializeField] private AnimationCurve _rowSlideCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [SerializeField] private float _rowExitDuration = 0.28f;
        [SerializeField] private float _rowExitDistance = 1.6f;
        [SerializeField] private string _coveredToast = "Something is on top of it";
        [SerializeField] private string _oneSlotLeftToast = "One slot left!";

        private readonly List<LevelOrderData> _orders = new List<LevelOrderData>();
        private readonly List<TrayEntry> _tray = new List<TrayEntry>();
        private readonly List<int> _wantedBuffer = new List<int>();
        private Basket[] _baskets = Array.Empty<Basket>();
        private Action[] _unlockHandlers = Array.Empty<Action>();
        private int _nextOrder;
        private int _completedOrders;
        private int _openBaskets;
        private int _openSlots;
        private int _pendingFlights;
        private int _pendingSequences;
        private bool _isRoundActive;
        private bool _isTimeUp;
        private bool _isCoverToastShown;
        private bool _isOneSlotToastShown;
        private bool _isTrayWarned;
        private Sequence _endDelay;
        private readonly Vector3[] _shiftFrom = new Vector3[16];
        private readonly bool[] _shiftPending = new bool[16];

        public event Action FirstMove;
        public event Action<RoomItemModel> ItemCollected;
        public event Action<Vector3, bool> ItemPicked;
        public event Action TrayShrunk;
        public event Action Won;
        public event Action<FailReason> Failed;

        public bool IsRoundActive => _isRoundActive;
        public Func<RoomItemModel, bool> TapFilter { get; set; }
        public bool IsBusy => _pendingFlights > 0 || _pendingSequences > 0;
        public bool HasMoved { get; private set; }

        private class Basket
        {
            public int Index;
            public bool Open;
            public int Type = -1;
            public int Total;
            public int Reserved;
            public int Landed;
            public bool Closing;
            public BasketView View;

            public bool Wants(int type)
            {
                return Open && !Closing && Type >= 0 && Type == type && Reserved < Total;
            }
        }

        private class TrayEntry
        {
            public RoomItemModel Item;
            public bool Landed;
        }

        private void Awake()
        {
            if (_room == null || _hud == null || _flights == null || _library == null)
            {
                Debug.LogError("[CollectController] Missing references.", this);
                return;
            }
            BasketView[] views = _hud.Baskets;
            _baskets = new Basket[views.Length];
            _unlockHandlers = new Action[views.Length];
            for (int i = 0; i < views.Length; i++)
            {
                _baskets[i] = new Basket { Index = i, View = views[i] };
                int index = i;
                _unlockHandlers[i] = () => UnlockBasket(index);
                views[i].UnlockButton.Clicked += _unlockHandlers[i];
            }
            TraySlotView[] slots = _hud.Slots;
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i].UnlockButton.Clicked += UnlockSlot;
            }
        }

        private void OnDestroy()
        {
            _endDelay?.Kill();
            if (_hud == null)
            {
                return;
            }
            for (int i = 0; i < _baskets.Length && i < _unlockHandlers.Length; i++)
            {
                if (_baskets[i].View != null)
                {
                    _baskets[i].View.UnlockButton.Clicked -= _unlockHandlers[i];
                }
            }
            foreach (TraySlotView slot in _hud.Slots)
            {
                if (slot != null)
                {
                    slot.UnlockButton.Clicked -= UnlockSlot;
                }
            }
        }

        public void StartRound(LevelData level)
        {
            ClearRound();
            _orders.AddRange(level.Orders);
            _openBaskets = Mathf.Clamp(_initialBaskets, 1, _baskets.Length);
            _openSlots = Mathf.Clamp(_initialSlots, 1, _hud.Slots.Length);
            for (int i = 0; i < _baskets.Length; i++)
            {
                Basket basket = _baskets[i];
                basket.Open = i < _openBaskets;
                basket.View.ResetVisuals();
                if (basket.Open)
                {
                    TakeOrder(basket);
                }
            }
            RefreshBaskets();
            UpdateBasketRow(false);
            RefreshTray();
            _isRoundActive = true;
        }

        public void ClearRound()
        {
            _endDelay?.Kill();
            _endDelay = null;
            _flights.Clear();
            _orders.Clear();
            _tray.Clear();
            _nextOrder = 0;
            _completedOrders = 0;
            _pendingFlights = 0;
            _pendingSequences = 0;
            _isRoundActive = false;
            _isTimeUp = false;
            _isCoverToastShown = false;
            _isOneSlotToastShown = false;
            _isTrayWarned = false;
            HasMoved = false;
            foreach (Basket basket in _baskets)
            {
                basket.Type = -1;
                basket.Total = basket.Reserved = basket.Landed = 0;
                basket.Closing = false;
                basket.View.ResetVisuals();
            }
            foreach (TraySlotView slot in _hud.Slots)
            {
                slot.SetWarn(false);
            }
            _hud.HideToast();
        }

        public void StopRound()
        {
            _isRoundActive = false;
        }

        public void TapAt(Vector2 roomPoint)
        {
            if (!CanAct())
            {
                return;
            }
            RoomItemModel hit = _room.ItemAt(roomPoint);
            if (TapFilter != null)
            {
                if (hit != null && TapFilter(hit) && !_room.IsCovered(hit))
                {
                    Tap(hit);
                }
                else
                {
                    AudioService.Play(SfxType.TapMiss, 0.2f);
                }
                return;
            }
            if (hit != null && !_room.IsCovered(hit))
            {
                Tap(hit);
                return;
            }
            RoomItemModel smart = FindSmartTouchItem(roomPoint);
            if (smart != null)
            {
                Tap(smart);
                return;
            }
            if (hit != null)
            {
                Tap(hit);
            }
        }

        public bool CanAct()
        {
            return _isRoundActive && !_isTimeUp;
        }

        public void NotifyTimeUp()
        {
            _isTimeUp = true;
            CheckEnd();
        }

        public bool IsWanted(int type)
        {
            foreach (Basket basket in _baskets)
            {
                if (basket.Wants(type))
                {
                    return true;
                }
            }
            return false;
        }

        public void FillWantedTypes(List<int> types)
        {
            types.Clear();
            foreach (Basket basket in _baskets)
            {
                if (basket.Open && !basket.Closing && basket.Type >= 0 && basket.Reserved < basket.Total && !types.Contains(basket.Type))
                {
                    types.Add(basket.Type);
                }
            }
        }

        public bool CollectByBooster(RoomItemModel item)
        {
            if (!CanAct() || item == null || !item.Alive || !IsWanted(item.Type))
            {
                return false;
            }
            MarkMoved();
            Collect(item);
            return true;
        }

        private void Tap(RoomItemModel item)
        {
            MarkMoved();
            if (_room.IsCovered(item))
            {
                item.View.PlayCannotMove();
                AudioService.Play(SfxType.Deny, 0.3f);
                if (!_isCoverToastShown)
                {
                    _isCoverToastShown = true;
                    _hud.ShowToast(_coveredToast);
                }
                return;
            }
            if (!IsWanted(item.Type) && _tray.Count >= _openSlots)
            {
                item.View.PlayCannotMove();
                AudioService.Play(SfxType.Deny, 0.3f);
                return;
            }
            Collect(item);
        }

        private void MarkMoved()
        {
            if (HasMoved)
            {
                return;
            }
            HasMoved = true;
            FirstMove?.Invoke();
        }

        private RoomItemModel FindSmartTouchItem(Vector2 roomPoint)
        {
            if (_smartTouchRadius <= 0f)
            {
                return null;
            }
            FillWantedTypes(_wantedBuffer);
            RoomItemModel best = null;
            float bestDistance = _smartTouchRadius;
            IReadOnlyList<RoomItemModel> items = _room.Items;
            for (int i = items.Count - 1; i >= 0; i--)
            {
                RoomItemModel item = items[i];
                if (!item.Alive || !_wantedBuffer.Contains(item.Type))
                {
                    continue;
                }
                Rect b = item.Bounds;
                if (roomPoint.x < b.xMin - bestDistance || roomPoint.x > b.xMax + bestDistance ||
                    roomPoint.y < b.yMin - bestDistance || roomPoint.y > b.yMax + bestDistance)
                {
                    continue;
                }
                float distance = RoomGeometry.DistanceTo(roomPoint, item.Poly);
                if (distance <= bestDistance && !_room.IsCovered(item))
                {
                    best = item;
                    bestDistance = distance;
                }
            }
            return best;
        }

        private void Collect(RoomItemModel item)
        {
            Vector3 from = _room.RoomToWorld(item.Position);
            float worldScale = _room.WorldScale;
            var fromScale = new Vector2(item.Scale.x * worldScale, item.Scale.y * worldScale);
            _room.Remove(item);
            ItemCollected?.Invoke(item);

            Basket basket = PickBasket(item.Type);
            ItemPicked?.Invoke(from, basket != null);
            if (basket != null)
            {
                basket.Reserved++;
                AudioService.Play(SfxType.ItemTapBasket);
                _hud.PlayCorrect(from);
                FlyToBasket(item, basket, from, item.Angle, fromScale, 0f);
                return;
            }

            var entry = new TrayEntry { Item = item };
            _tray.Add(entry);
            int slotIndex = _tray.Count - 1;
            TraySlotView slot = _hud.Slots[Mathf.Min(slotIndex, _hud.Slots.Length - 1)];
            _pendingFlights++;
            AudioService.Play(SfxType.ItemTapTray);
            _flights.FlyToSlot(item.Sprite, from, item.Angle, fromScale, slot.ItemTarget, slot.IconWorldSize, 0f, () => LandInTray(entry));
            RefreshTrayWarning();
        }

        private void FlyToBasket(RoomItemModel item, Basket basket, Vector3 from, float angle, Vector2 fromScale, float delay)
        {
            _pendingFlights++;
            BasketView view = basket.View;
            _flights.FlyToBasket(item.Sprite, from, angle, fromScale, view.Mouth, view.RowRoot, view.TargetSize, delay, null, () => LandInBasket(basket));
        }

        private Basket PickBasket(int type)
        {
            Basket best = null;
            foreach (Basket basket in _baskets)
            {
                if (basket.Wants(type) && (best == null || basket.Reserved > best.Reserved))
                {
                    best = basket;
                }
            }
            return best;
        }

        private void LandInBasket(Basket basket)
        {
            _pendingFlights--;
            basket.Landed++;
            basket.View.SetCount(basket.Landed, basket.Total);
            basket.View.SquashOnEnter();
            AudioService.Play(SfxType.ItemLandBasket, 0.05f);
            if (basket.Landed >= basket.Total)
            {
                CompleteBasket(basket);
                return;
            }
            CheckEnd();
        }

        private void LandInTray(TrayEntry entry)
        {
            _pendingFlights--;
            entry.Landed = true;
            int index = _tray.IndexOf(entry);
            if (index >= 0 && index < _hud.Slots.Length)
            {
                _hud.Slots[index].PlayLand();
            }
            AudioService.Play(SfxType.ItemLandTray, 0.05f);
            RefreshTray();

            Basket basket = PickBasket(entry.Item.Type);
            if (basket != null)
            {
                PullFromTray(basket);
            }
            if (_tray.Count == _openSlots - 1 && !_isOneSlotToastShown && _tray.Count > 0)
            {
                _isOneSlotToastShown = true;
                _hud.ShowToast(_oneSlotLeftToast);
            }
            CheckEnd();
        }

        private void CompleteBasket(Basket basket)
        {
            basket.Closing = true;
            _completedOrders++;
            _pendingSequences++;
            basket.View.PlayComplete().OnComplete(() =>
            {
                _pendingSequences--;
                basket.Closing = false;
                TakeOrder(basket);
                if (basket.Type >= 0)
                {
                    RefreshBasket(basket);
                    AudioService.Play(SfxType.BasketAppear);
                    basket.View.PlayNewOrder();
                    PullFromTray(basket);
                    RefreshBaskets();
                    CheckEnd();
                    return;
                }
                _pendingSequences++;
                basket.View.ResetVisuals();
                Vector3 p = basket.View.transform.localPosition;
                basket.View.transform.DOLocalMoveX(p.x + _rowExitDistance, _rowExitDuration).SetEase(Ease.InBack)
                    .SetLink(basket.View.gameObject).OnComplete(() =>
                    {
                        _pendingSequences--;
                        RefreshBaskets();
                        UpdateBasketRow(true);
                        CheckEnd();
                    });
            });
        }

        private void TakeOrder(Basket basket)
        {
            basket.Reserved = 0;
            basket.Landed = 0;
            if (_nextOrder < _orders.Count)
            {
                LevelOrderData order = _orders[_nextOrder++];
                basket.Type = order.Type;
                basket.Total = order.Count;
            }
            else
            {
                basket.Type = -1;
                basket.Total = 0;
            }
        }

        private void PullFromTray(Basket basket)
        {
            bool pulled = false;
            for (int i = 0; i < _tray.Count && basket.Wants(basket.Type);)
            {
                TrayEntry entry = _tray[i];
                if (!entry.Landed || entry.Item.Type != basket.Type)
                {
                    i++;
                    continue;
                }
                TraySlotView slot = _hud.Slots[Mathf.Min(i, _hud.Slots.Length - 1)];
                Vector3 from = slot.ItemTarget;
                for (int k = i + 1; k < _tray.Count && k < _hud.Slots.Length; k++)
                {
                    _shiftFrom[k - 1] = _hud.Slots[k].ItemTarget;
                    _shiftPending[k - 1] = true;
                }
                float size = slot.IconWorldSize;
                Vector2 spriteSize = entry.Item.Sprite != null ? (Vector2)entry.Item.Sprite.bounds.size : Vector2.one;
                float uniform = size / Mathf.Max(spriteSize.x, spriteSize.y, 0.0001f);
                var fromScale = new Vector2(Mathf.Sign(entry.Item.Scale.x) * uniform, Mathf.Sign(entry.Item.Scale.y) * uniform);
                _tray.RemoveAt(i);
                basket.Reserved++;
                FlyToBasket(entry.Item, basket, from, 0f, fromScale, 0.08f);
                pulled = true;
            }
            if (pulled)
            {
                TrayShrunk?.Invoke();
                RefreshTray();
                for (int k = 0; k < _shiftPending.Length && k < _hud.Slots.Length; k++)
                {
                    if (_shiftPending[k] && k < _tray.Count && _tray[k].Landed)
                    {
                        _hud.Slots[k].PlayShiftFrom(_shiftFrom[k]);
                    }
                    _shiftPending[k] = false;
                }
            }
        }

        private void UnlockBasket(int index)
        {
            if (!_isRoundActive || index < 0 || index >= _baskets.Length)
            {
                return;
            }
            Basket basket = _baskets[index];
            if (basket.Open || _nextOrder >= _orders.Count)
            {
                basket.View.PlayDeny();
                return;
            }
            basket.Open = true;
            _openBaskets++;
            TakeOrder(basket);
            RefreshBasket(basket);
            basket.View.PlayUnlock();
            AudioService.Play(SfxType.Unlock);
            PullFromTray(basket);
            RefreshBaskets();
            UpdateBasketRow(true);
        }

        private void UnlockSlot()
        {
            if (!_isRoundActive || _openSlots >= _hud.Slots.Length)
            {
                return;
            }
            _openSlots++;
            _hud.Slots[_openSlots - 1].SetLocked(false);
            _hud.Slots[_openSlots - 1].PlayUnlock();
            AudioService.Play(SfxType.Unlock);
            _isOneSlotToastShown = false;
            RefreshTray();
        }

        private void RefreshBaskets()
        {
            foreach (Basket basket in _baskets)
            {
                RefreshBasket(basket);
            }
        }

        private void RefreshBasket(Basket basket)
        {
            if (basket.Closing)
            {
                return;
            }
            if (!basket.Open)
            {
                if (_nextOrder < _orders.Count)
                {
                    basket.View.ShowLocked();
                }
                else
                {
                    basket.View.ShowEmpty();
                }
                return;
            }
            if (basket.Type < 0)
            {
                basket.View.ShowEmpty();
                return;
            }
            basket.View.ShowOrder(_library.GetTypeName(basket.Type), basket.Landed, basket.Total);
        }

        private void UpdateBasketRow(bool animate)
        {
            int visible = 0;
            foreach (Basket basket in _baskets)
            {
                if (basket.View.gameObject.activeSelf)
                {
                    visible++;
                }
            }
            float x = -(visible - 1) * _rowSpacing * 0.5f;
            foreach (Basket basket in _baskets)
            {
                if (!basket.View.gameObject.activeSelf)
                {
                    continue;
                }
                basket.View.MoveTo(x, animate ? _rowSlideDuration : 0f, _rowSlideCurve, 0f);
                x += _rowSpacing;
            }
        }

        private void RefreshTray()
        {
            TraySlotView[] slots = _hud.Slots;
            for (int i = 0; i < slots.Length; i++)
            {
                bool locked = i >= _openSlots;
                slots[i].SetLocked(locked);
                if (locked)
                {
                    continue;
                }
                TrayEntry entry = i < _tray.Count ? _tray[i] : null;
                if (entry != null && entry.Landed)
                {
                    slots[i].SetItem(entry.Item.Sprite, entry.Item.Scale.x < 0f, entry.Item.Scale.y < 0f);
                }
                else
                {
                    slots[i].SetItem(null, false, false);
                }
            }
            RefreshTrayWarning();
        }

        private void RefreshTrayWarning()
        {
            bool warn = _tray.Count > 0 && _tray.Count >= _openSlots - 1;
            if (warn == _isTrayWarned)
            {
                return;
            }
            _isTrayWarned = warn;
            if (warn)
            {
                AudioService.Play(SfxType.TrayWarning, 0.3f);
            }
            TraySlotView[] slots = _hud.Slots;
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i].SetWarn(warn && i < _openSlots);
            }
        }

        private bool IsSettled()
        {
            if (_pendingFlights > 0 || _pendingSequences > 0)
            {
                return false;
            }
            foreach (Basket basket in _baskets)
            {
                if (basket.Closing)
                {
                    return false;
                }
            }
            return true;
        }

        private bool IsAllDone()
        {
            if (_completedOrders < _orders.Count)
            {
                return false;
            }
            foreach (Basket basket in _baskets)
            {
                if (basket.Open && basket.Type >= 0)
                {
                    return false;
                }
            }
            return true;
        }

        private void CheckEnd()
        {
            if (!_isRoundActive || !IsSettled())
            {
                return;
            }
            if (IsAllDone())
            {
                _isRoundActive = false;
                _endDelay = DOTween.Sequence().AppendInterval(0.35f).OnComplete(() => Won?.Invoke()).SetLink(gameObject);
                return;
            }
            if (_tray.Count >= _openSlots)
            {
                _isRoundActive = false;
                _endDelay = DOTween.Sequence().AppendInterval(0.35f).OnComplete(() => Failed?.Invoke(FailReason.TrayFull)).SetLink(gameObject);
                return;
            }
            if (_isTimeUp)
            {
                _isRoundActive = false;
                Failed?.Invoke(FailReason.Timeout);
            }
        }
    }
}
