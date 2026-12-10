using System;
using System.Collections.Generic;
using DG.Tweening;
using TinyRoom.Core;
using UnityEngine;

namespace TinyRoom.UI
{
    public class StageClearFx : MonoBehaviour
    {
        [Serializable]
        public class Emitter
        {
            public ParticleSystem Particles;
            public float StartDelay;
            public int Amount;
            public bool UseTint;
            public Color Tint;
        }

        [SerializeField] private Camera _camera;
        [SerializeField] private Transform[] _hudTop;
        [SerializeField] private Transform[] _hudBottom;
        [SerializeField] private float _hudExitDelay;
        [SerializeField] private float _hudExitDuration = 0.4f;
        [SerializeField] private float _hudExitOvershoot = 1.70158f;
        [SerializeField] private float _hudExitDistance = 3.5f;
        [SerializeField] private float _hudExitStagger = 0.03f;
        [SerializeField] private Transform _title;
        [SerializeField] private Vector2 _titleScreenPoint = new Vector2(0.5f, 0.792f);
        [SerializeField] private float _titleScale = 1f;
        [SerializeField] private float _titleDelay = 0.4f;
        [SerializeField] private float _titleInDuration = 0.45f;
        [SerializeField] private float _titleDropHeight = 4f;
        [SerializeField] private float _titlePunch = 0.15f;
        [SerializeField] private float _titlePunchDuration = 0.3f;
        [SerializeField] private float _titleHold = 0.7f;
        [SerializeField] private float _titleOutDuration = 0.3f;
        [SerializeField] private Emitter[] _emitters;
        [SerializeField] private float _shimmerDelay = 0.3f;
        [SerializeField] private float _lingerAfterHandOff = 1f;

        private readonly List<Tween> _tweens = new List<Tween>();
        private Vector3[] _topRest;
        private Vector3[] _bottomRest;

        private void Awake()
        {
            if (_camera == null || _title == null)
            {
                Debug.LogError("[StageClearFx] Missing references.", this);
                return;
            }
            _topRest = Capture(_hudTop);
            _bottomRest = Capture(_hudBottom);
            _title.gameObject.SetActive(false);
        }

        public void Play(Action onHandOff)
        {
            Stop();
            gameObject.SetActive(true);
            Sequence hud = DOTween.Sequence().SetLink(gameObject);
            ExitGroup(hud, _hudTop, _topRest, 1f);
            ExitGroup(hud, _hudBottom, _bottomRest, -1f);
            _tweens.Add(hud);

            foreach (Emitter emitter in _emitters ?? Array.Empty<Emitter>())
            {
                if (emitter.Particles == null) continue;
                Emitter e = emitter;
                _tweens.Add(DOVirtual.DelayedCall(e.StartDelay, () => Emit(e)).SetLink(gameObject));
            }
            _tweens.Add(DOVirtual.DelayedCall(_shimmerDelay, () => AudioService.Play(SfxType.LevelEndWinRewardShimmer)).SetLink(gameObject));

            Vector3 world = _camera.ViewportToWorldPoint(new Vector3(_titleScreenPoint.x, _titleScreenPoint.y, 0f));
            world.z = 0f;
            _title.gameObject.SetActive(false);
            _title.position = world + Vector3.up * _titleDropHeight;
            _title.localScale = Vector3.one * _titleScale;
            Sequence title = DOTween.Sequence().SetLink(gameObject);
            title.AppendInterval(_titleDelay);
            title.AppendCallback(() => _title.gameObject.SetActive(true));
            title.Append(_title.DOMove(world, _titleInDuration).SetEase(Ease.OutBack));
            if (_titlePunch > 0f)
            {
                title.Append(_title.DOPunchScale(Vector3.one * _titleScale * _titlePunch, _titlePunchDuration, 5, 0.5f));
            }
            title.AppendInterval(_titleHold);
            title.Append(_title.DOScale(0f, _titleOutDuration).SetEase(Ease.InBack));
            title.AppendCallback(() => _title.gameObject.SetActive(false));
            _tweens.Add(title);
            float handOff = _titleDelay + _titleInDuration + _titlePunchDuration + _titleHold + _titleOutDuration;
            _tweens.Add(DOVirtual.DelayedCall(handOff, () => onHandOff?.Invoke()).SetLink(gameObject));
            _tweens.Add(DOVirtual.DelayedCall(handOff + _lingerAfterHandOff, Stop).SetLink(gameObject));
        }

        public void Restore()
        {
            Stop();
            Restore(_hudTop, _topRest);
            Restore(_hudBottom, _bottomRest);
        }

        public void Stop()
        {
            foreach (Tween t in _tweens)
            {
                t?.Kill();
            }
            _tweens.Clear();
            if (_title != null)
            {
                _title.gameObject.SetActive(false);
            }
        }

        private void ExitGroup(Sequence seq, Transform[] items, Vector3[] rest, float direction)
        {
            if (items == null) return;
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] == null) continue;
                items[i].localPosition = rest[i];
                seq.Insert(_hudExitDelay + _hudExitStagger * i,
                    items[i].DOLocalMoveY(rest[i].y + _hudExitDistance * direction, _hudExitDuration).SetEase(Ease.InBack, _hudExitOvershoot));
            }
        }

        private void Emit(Emitter e)
        {
            Transform t = e.Particles.transform;
            t.position = new Vector3(_camera.transform.position.x, _camera.transform.position.y, 0f);
            if (e.UseTint)
            {
                ParticleSystem.MainModule main = e.Particles.main;
                main.startColor = e.Tint;
            }
            e.Particles.Emit(e.Amount);
        }

        private static Vector3[] Capture(Transform[] items)
        {
            var result = new Vector3[items == null ? 0 : items.Length];
            for (int i = 0; i < result.Length; i++)
            {
                result[i] = items[i] != null ? items[i].localPosition : Vector3.zero;
            }
            return result;
        }

        private static void Restore(Transform[] items, Vector3[] rest)
        {
            if (items == null) return;
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] == null) continue;
                items[i].DOKill();
                items[i].localPosition = rest[i];
            }
        }
    }
}
