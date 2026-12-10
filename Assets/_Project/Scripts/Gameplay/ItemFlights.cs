using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace TinyRoom.Gameplay
{
    public class ItemFlights : MonoBehaviour
    {
        private const float FlySpeed = 14.103f;
        private const float FlyMinDuration = 0.35f;
        private const float FlyMaxDuration = 0.7f;
        private const float SquatDuration = 0.08f;
        private const float DropDuration = 0.1f;
        private const float LeanAngle = 8f;
        private const float TrayPunchDuration = 0.24f;
        private const float TrayJumpPower = 0.3f;
        private const float TrailWorldScale = 0.6f;
        private const float StarsBelowMouth = 0.084f;
        private const int StarCount = 4;
        private const float StarSpanHalfWidth = 0.3f;
        private const int MaxPoolSize = 32;

        [SerializeField] private SpriteRenderer _flightPrefab;
        [SerializeField] private ParticleSystem _trailPrefab;
        [SerializeField] private ParticleSystem _enterStarsPrefab;
        [SerializeField] private Color _shadowColor = new Color(0f, 0f, 0f, 0.4f);
        [SerializeField] private float _shadowMaxOffset = 0.2f;
        [SerializeField] private float _shadowTakeoffPortion = 0.3f;
        [SerializeField] private int _flyOrder = 200;
        [SerializeField] private int _raisedOrder = 228;
        [SerializeField] private int _mouthOrder = 200;
        [SerializeField] private float _basketSpinMin = 50f;
        [SerializeField] private float _basketSpinMax = 170f;
        [SerializeField] private float _basketSpinMaxSpeed = 380f;
        [SerializeField] private float _trailFadeOnEnter = 0.12f;

        private readonly Stack<SpriteRenderer> _pool = new Stack<SpriteRenderer>();
        private readonly List<Flight> _active = new List<Flight>();
        private readonly Stack<ParticleSystem> _trailPool = new Stack<ParticleSystem>();
        private readonly Dictionary<ParticleSystem, TrailRenderer> _trailLines = new Dictionary<ParticleSystem, TrailRenderer>();
        private readonly Stack<ParticleSystem> _starsPool = new Stack<ParticleSystem>();
        private readonly Stack<SpriteRenderer> _shadowPool = new Stack<SpriteRenderer>();
        private int _orderCounter;
        private float _trailLineTime;

        public int ActiveCount => _active.Count;

        private class Flight
        {
            public SpriteRenderer Flyer;
            public SpriteRenderer Shadow;
            public ParticleSystem Trail;
            public Sequence Sequence;
            public float ShadowProgress;
            public float ShadowLift;
            public int OwnOrder;
        }

        private void Awake()
        {
            if (_flightPrefab == null)
            {
                Debug.LogError("[ItemFlights] Missing flight prefab.", this);
            }
        }

        private void LateUpdate()
        {
            for (int i = 0; i < _active.Count; i++)
            {
                Flight f = _active[i];
                if (f.Shadow == null || !f.Shadow.gameObject.activeSelf)
                {
                    continue;
                }
                Transform ft = f.Flyer.transform;
                Transform st = f.Shadow.transform;
                float lift = f.ShadowLift;
                st.SetPositionAndRotation(ft.position + new Vector3(0f, -_shadowMaxOffset * lift, 0f), ft.rotation);
                st.localScale = ft.localScale;
                f.Shadow.sprite = f.Flyer.sprite;
                f.Shadow.flipX = f.Flyer.flipX;
                Color c = _shadowColor;
                c.a *= f.Flyer.color.a;
                f.Shadow.color = c;
                f.Shadow.sortingOrder = f.Flyer.sortingOrder - 4;
                f.Shadow.maskInteraction = f.Flyer.maskInteraction;
            }
        }

        public void FlyToBasket(Sprite sprite, Vector3 from, float angle, Vector2 fromScale, Transform mouth, Transform basketRoot,
            float targetSize, float delay, Action onEnterMouth, Action onLanded)
        {
            Flight f = Spawn(sprite, from, angle, fromScale, false);
            Transform t = f.Flyer.transform;
            Bounds local = sprite != null ? sprite.bounds : new Bounds(Vector3.zero, Vector3.one);
            float sx = Mathf.Abs(fromScale.x);
            float sy = Mathf.Abs(fromScale.y);
            float worldSize = Mathf.Max(sx * local.size.x, sy * local.size.y);
            float fit = worldSize > 0f ? Mathf.Min(1f, targetSize / worldSize) : 1f;
            var endScale = new Vector3(fit * fromScale.x, fit * fromScale.y, 1f);

            float a = (local.center.y + local.extents.y) * endScale.y;
            float b = (local.center.y - local.extents.y) * endScale.y;
            float upper = Mathf.Max(a, b);
            float lower = Mathf.Min(a, b);
            float height = upper - lower;
            Vector3 mouthPos = mouth.position;
            mouthPos.z = 0f;
            Vector3 hover = mouthPos + Vector3.up * (0.15f * height - lower);
            Vector3 inside = mouthPos + Vector3.down * (0.15f * height + upper * 1.25f);

            Vector3 start = t.position;
            float baseTravel = Mathf.Clamp(Vector2.Distance(start, hover) / FlySpeed, FlyMinDuration, FlyMaxDuration);
            float duration = Mathf.Clamp(baseTravel * 0.85f, 0.3f, 0.52f);
            float arc = Mathf.Clamp(Vector2.Distance(start, hover) * 0.3f, 0.35f, 0.9f);
            float apexY = Mathf.Max(hover.y, start.y) + arc;
            Vector3 raised = start + Vector3.up * 0.03f;
            var control = new Vector3(start.x + (hover.x - start.x) * 0.55f, apexY, 0f);
            float baseX = basketRoot != null ? basketRoot.position.x : 0f;
            Func<Vector3> drift = () => basketRoot != null ? new Vector3(basketRoot.position.x - baseX, 0f, 0f) : Vector3.zero;

            AttachTrail(f);
            f.Flyer.sortingOrder = _raisedOrder;
            Vector3 startScale = t.localScale;

            Sequence seq = DOTween.Sequence().SetLink(f.Flyer.gameObject, LinkBehaviour.KillOnDisable);
            seq.AppendInterval(delay);
            seq.Append(t.DOScale(new Vector3(startScale.x * 1.22f, startScale.y * 0.78f, 1f), SquatDuration).SetEase(Ease.OutQuad));
            seq.Join(t.DOMove(raised, SquatDuration).SetEase(Ease.OutQuad));
            float t0 = delay + SquatDuration;
            seq.Append(DOVirtual.Float(0f, 1f, duration, p =>
            {
                float u = 1f - p;
                Vector3 pos = u * u * raised + 2f * u * p * control + p * p * (hover + drift());
                t.position = new Vector3(pos.x, pos.y, 0f);
            }).SetEase(Ease.Linear));
            seq.Insert(t0, t.DOScale(new Vector3(startScale.x * 0.82f, startScale.y * 1.22f, 1f), duration * 0.22f).SetEase(Ease.OutQuad));
            seq.Insert(t0 + duration * 0.22f, t.DOScale(endScale, duration * 0.78f).SetEase(Ease.InOutSine));
            float startAngle = Mathf.DeltaAngle(0f, angle);
            float lean = hover.x < start.x ? LeanAngle : -LeanAngle;
            float spinLimit = Mathf.Max(0f, _basketSpinMaxSpeed) * duration;
            float spin = Mathf.Min(UnityEngine.Random.Range(_basketSpinMin, _basketSpinMax), spinLimit);
            if (UnityEngine.Random.value < 0.5f)
            {
                spin = -spin;
            }
            Ease spinEase = UnityEngine.Random.value < 0.5f ? Ease.OutSine : Ease.InOutSine;
            seq.Insert(t0, DOVirtual.Float(0f, 1f, duration, p =>
            {
                float eased = DOVirtual.EasedValue(0f, 1f, p, Ease.InOutSine);
                float z = startAngle * (1f - eased) + Mathf.Sin(p * Mathf.PI) * lean + spin * DOVirtual.EasedValue(0f, 1f, p, spinEase);
                t.rotation = Quaternion.Euler(0f, 0f, z);
            }).SetEase(Ease.Linear));
            float denominator = 2f * apexY - start.y - hover.y;
            float apexTime = denominator > 0.0001f ? (apexY - start.y) / denominator : 0.5f;
            seq.InsertCallback(t0 + duration * apexTime, () => f.Flyer.sortingOrder = f.OwnOrder);
            seq.AppendCallback(() =>
            {
                f.Flyer.sortingOrder = _mouthOrder;
                f.Flyer.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                DetachTrail(f);
                onEnterMouth?.Invoke();
            });
            seq.Append(DOVirtual.Float(0f, 1f, DropDuration, p =>
            {
                Vector3 pos = Vector3.Lerp(hover, inside, p) + drift();
                t.position = new Vector3(pos.x, pos.y, 0f);
            }).SetEase(Ease.InQuad));
            seq.Join(t.DOScale(new Vector3(endScale.x * 0.75f, endScale.y * 1.35f, 1f), DropDuration).SetEase(Ease.InQuad));
            seq.AppendCallback(() =>
            {
                PlayEnterStars(mouthPos + drift() + Vector3.down * StarsBelowMouth, basketRoot);
                Release(f);
                onLanded?.Invoke();
            });
            f.Sequence = seq;
        }

        public void FlyToSlot(Sprite sprite, Vector3 from, float angle, Vector2 fromScale, Vector3 target, float targetSize, float delay, Action onLanded)
        {
            Flight f = Spawn(sprite, from, angle, fromScale, true);
            Transform t = f.Flyer.transform;
            Vector2 size = sprite != null ? (Vector2)sprite.bounds.size : Vector2.one;
            float uniform = targetSize / Mathf.Max(size.x, size.y, 0.0001f);
            var endScale = new Vector3(Mathf.Sign(fromScale.x) * uniform, Mathf.Sign(fromScale.y) * uniform, 1f);
            target.z = 0f;
            float duration = Mathf.Clamp(Vector2.Distance(from, target) / FlySpeed, FlyMinDuration, FlyMaxDuration);
            float spin = UnityEngine.Random.Range(-30f, 30f);

            Sequence seq = DOTween.Sequence().SetLink(f.Flyer.gameObject, LinkBehaviour.KillOnDisable);
            seq.AppendInterval(delay);
            seq.Append(t.DOPunchScale(new Vector3(fromScale.x * 0.2f, fromScale.y * 0.2f, 0f), TrayPunchDuration, 4, 0.5f));
            float travelStart = delay + TrayPunchDuration;
            seq.Append(t.DOJump(target, TrayJumpPower, 1, duration).SetEase(Ease.InOutQuad));
            seq.Join(t.DOScale(endScale, duration).SetEase(Ease.InOutQuad));
            seq.Join(t.DORotate(new Vector3(0f, 0f, spin), duration * 0.5f));
            seq.Insert(travelStart + duration * 0.5f, t.DORotate(Vector3.zero, duration * 0.5f));
            seq.Insert(travelStart, DOVirtual.Float(0f, 1f, duration, p => f.ShadowLift = Mathf.Clamp01(p / Mathf.Max(_shadowTakeoffPortion, 0.01f)) * (1f - p)).SetEase(Ease.Linear));
            seq.AppendCallback(() =>
            {
                Release(f);
                onLanded?.Invoke();
            });
            f.Sequence = seq;
        }

        public void Clear()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                Flight f = _active[i];
                f.Sequence?.Kill();
                Release(f);
            }
        }

        private Flight Spawn(Sprite sprite, Vector3 from, float angle, Vector2 fromScale, bool withShadow)
        {
            SpriteRenderer flyer = _pool.Count > 0 ? _pool.Pop() : Instantiate(_flightPrefab, transform);
            flyer.gameObject.SetActive(true);
            flyer.sprite = sprite;
            flyer.color = Color.white;
            flyer.maskInteraction = SpriteMaskInteraction.None;
            int own = _flyOrder + (_orderCounter++ % 20);
            flyer.sortingOrder = own;
            Transform t = flyer.transform;
            t.SetParent(transform, false);
            t.position = new Vector3(from.x, from.y, 0f);
            t.rotation = Quaternion.Euler(0f, 0f, angle);
            t.localScale = new Vector3(fromScale.x, fromScale.y, 1f);

            var f = new Flight { Flyer = flyer, OwnOrder = own };
            f.Shadow = withShadow ? GetShadow(flyer) : null;
            _active.Add(f);
            return f;
        }

        private SpriteRenderer GetShadow(SpriteRenderer flyer)
        {
            SpriteRenderer sr;
            if (_shadowPool.Count > 0)
            {
                sr = _shadowPool.Pop();
            }
            else
            {
                var shadowGo = new GameObject("Shadow");
                shadowGo.transform.SetParent(transform, false);
                sr = shadowGo.AddComponent<SpriteRenderer>();
            }
            sr.gameObject.SetActive(true);
            sr.sprite = flyer.sprite;
            sr.color = new Color(_shadowColor.r, _shadowColor.g, _shadowColor.b, 0f);
            sr.sortingOrder = flyer.sortingOrder - 4;
            return sr;
        }

        private void AttachTrail(Flight f)
        {
            if (_trailPrefab == null)
            {
                return;
            }
            ParticleSystem trail;
            if (_trailPool.Count > 0)
            {
                trail = _trailPool.Pop();
            }
            else
            {
                trail = Instantiate(_trailPrefab, transform);
                if (trail.TryGetComponent(out TrailRenderer created))
                {
                    _trailLines[trail] = created;
                    _trailLineTime = created.time;
                }
            }
            trail.gameObject.SetActive(true);
            trail.transform.SetParent(f.Flyer.transform, false);
            trail.transform.localPosition = Vector3.zero;
            float inv = 1f / Mathf.Max(Mathf.Abs(f.Flyer.transform.localScale.x), 0.0001f);
            trail.transform.localScale = Vector3.one * TrailWorldScale * inv;
            trail.Clear(true);
            if (_trailLines.TryGetValue(trail, out TrailRenderer line))
            {
                DOTween.Kill(line);
                line.time = _trailLineTime;
                line.Clear();
                line.emitting = true;
            }
            trail.Play(true);
            f.Trail = trail;
        }

        private void DetachTrail(Flight f)
        {
            ParticleSystem trail = f.Trail;
            if (trail == null)
            {
                return;
            }
            f.Trail = null;
            trail.transform.SetParent(transform, true);
            trail.transform.localScale = Vector3.one * TrailWorldScale;
            trail.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (_trailLines.TryGetValue(trail, out TrailRenderer line))
            {
                line.emitting = false;
                DOTween.Kill(line);
                DOTween.To(() => line.time, x => line.time = x, 0f, _trailFadeOnEnter).SetTarget(line).SetLink(line.gameObject);
            }
            DOVirtual.DelayedCall(0.6f, () => ReturnTrail(trail)).SetLink(gameObject);
        }

        private void ReturnTrail(ParticleSystem trail)
        {
            if (trail == null)
            {
                return;
            }
            trail.Clear(true);
            trail.gameObject.SetActive(false);
            if (_trailPool.Count < MaxPoolSize)
            {
                _trailPool.Push(trail);
            }
            else
            {
                _trailLines.Remove(trail);
                Destroy(trail.gameObject);
            }
        }

        private void PlayEnterStars(Vector3 position, Transform follow)
        {
            if (_enterStarsPrefab == null)
            {
                return;
            }
            ParticleSystem stars = _starsPool.Count > 0 ? _starsPool.Pop() : Instantiate(_enterStarsPrefab, transform);
            stars.gameObject.SetActive(true);
            stars.transform.position = new Vector3(position.x, position.y, 0f);
            float scale = follow != null ? follow.lossyScale.x : 1f;
            stars.transform.localScale = Vector3.one * scale;
            stars.Clear(true);
            var emit = new ParticleSystem.EmitParams { applyShapeToPosition = true };
            for (int i = 0; i < StarCount; i++)
            {
                float x = Mathf.Lerp(-StarSpanHalfWidth, StarSpanHalfWidth, (i + 0.5f) / StarCount) * 0.6f * scale;
                emit.position = new Vector3(position.x + x, position.y, 0f);
                stars.Emit(emit, 1);
            }
            DOVirtual.DelayedCall(1.2f, () =>
            {
                if (stars == null) return;
                stars.gameObject.SetActive(false);
                if (_starsPool.Count < MaxPoolSize) _starsPool.Push(stars);
                else Destroy(stars.gameObject);
            }).SetLink(gameObject);
        }

        private void Release(Flight f)
        {
            if (!_active.Remove(f))
            {
                return;
            }
            DetachTrail(f);
            if (f.Shadow != null)
            {
                f.Shadow.gameObject.SetActive(false);
                if (_shadowPool.Count < MaxPoolSize)
                {
                    _shadowPool.Push(f.Shadow);
                }
                else
                {
                    Destroy(f.Shadow.gameObject);
                }
                f.Shadow = null;
            }
            SpriteRenderer flyer = f.Flyer;
            if (flyer == null)
            {
                return;
            }
            if (_pool.Count >= MaxPoolSize)
            {
                Destroy(flyer.gameObject);
                return;
            }
            flyer.maskInteraction = SpriteMaskInteraction.None;
            flyer.gameObject.SetActive(false);
            _pool.Push(flyer);
        }
    }
}
