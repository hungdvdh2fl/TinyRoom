using DG.Tweening;
using TinyRoom.Core;
using TinyRoom.Data;
using TinyRoom.Gameplay.Room;
using TinyRoom.UI;
using UnityEngine;

namespace TinyRoom.Gameplay
{
    public enum PlayPhase
    {
        None = 0,
        Active = 1,
        Cleared = 2,
        Lost = 3
    }

    public class GameController : MonoBehaviour
    {
        private const string LevelPrefsKey = "TinyRoom.LevelIndex";

        [SerializeField] private RoomArtLibrary _library;
        [SerializeField] private SceneBoard _room;
        [SerializeField] private CollectController _collect;
        [SerializeField] private BoosterController _boosters;
        [SerializeField] private GameInput _input;
        [SerializeField] private HudView _hud;
        [SerializeField] private PowerUpDock _boosterBar;
        [SerializeField] private AudioService _audio;
        [SerializeField] private FeedbackController _feedback;
        [SerializeField] private TutorialController _tutorial;
        [SerializeField] private HintController _hint;
        [SerializeField] private TrayTooltipController _trayTooltip;
        [SerializeField] private StageClearFx _roomClear;
        [SerializeField] private DialogView _winDialog;
        [SerializeField] private DialogView _failDialog;
        [SerializeField] private DialogView _pauseDialog;
        [SerializeField] private DifficultyThemeView[] _difficultyThemes;
        [SerializeField] private int _targetFrameRate = 60;
        [SerializeField] private int _tourMinLevel = 3;
        [SerializeField] private float _tourDelay = 0.3f;
        [SerializeField] private string _winTitle = "Well Done!";
        [SerializeField] private string _continueLabel = "Continue";
        [SerializeField] private string _failTitle = "Level Failed";
        [SerializeField] private string _trayFullInfo = "Tray is full!";
        [SerializeField] private string _tryAgainLabel = "Try Again";
        [SerializeField] private string _pauseTitle = "Paused";
        [SerializeField] private string _quitLabel = "Retry";

        private StageData _level;
        private int _levelIndex;
        private PlayPhase _state;
        private bool _isPaused;
        private Tween _tourDelayTween;

        private void Awake()
        {
            if (_library == null || _room == null || _collect == null || _boosters == null || _input == null || _hud == null ||
                _winDialog == null || _failDialog == null || _pauseDialog == null)
            {
                Debug.LogError("[GameController] Missing references.", this);
                enabled = false;
                return;
            }
            Application.targetFrameRate = _targetFrameRate;
            _input.RoomTapped += OnRoomTapped;
            _collect.Won += OnWon;
            _collect.Failed += OnFailed;
            _hud.PauseButton.Clicked += OnPauseClicked;
        }

        private void OnDestroy()
        {
            if (_input != null) _input.RoomTapped -= OnRoomTapped;
            if (_collect != null)
            {
                _collect.Won -= OnWon;
                _collect.Failed -= OnFailed;
            }
            if (_hud != null) _hud.PauseButton.Clicked -= OnPauseClicked;
            _tourDelayTween?.Kill();
            Time.timeScale = 1f;
        }

        private void Start()
        {
            _winDialog.Hide();
            _failDialog.Hide();
            _pauseDialog.Hide();
            if (_audio != null)
            {
                _audio.PlayMusic();
            }
            int saved = PlayerPrefs.GetInt(LevelPrefsKey, 0);
            LoadLevel(saved >= 0 && saved < _library.LevelCount ? saved : 0);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && _state == PlayPhase.Active && !_isPaused && _collect.HasMoved)
            {
                OnPauseClicked();
            }
        }

        public void LoadLevel(int index)
        {
            SetPaused(false);
            _winDialog.Hide();
            _failDialog.Hide();
            _pauseDialog.Hide();
            _levelIndex = index;
            _level = _library.LoadLevel(index);
            if (_level == null)
            {
                _state = PlayPhase.None;
                return;
            }
            PlayerPrefs.SetInt(LevelPrefsKey, index);

            if (_roomClear != null) _roomClear.Restore();
            _room.Build(_level, _library);
            _collect.StartRound(_level);
            _boosters.ResetForRound();
            int levelNumber = _level.StageNo > 0 ? _level.StageNo : index + 1;
            _hud.SetLevel(levelNumber);
            ApplyDifficultyTheme(_level.Tier);
            _state = PlayPhase.Active;
            _input.ModalRoot = null;
            _input.RoomEnabled = true;
            if (_boosterBar != null)
            {
                _boosterBar.PlayIntro();
            }
            if (_feedback != null) _feedback.StartRound();
            if (_tutorial != null) _tutorial.Prepare(_level);
            if (_hint != null) _hint.BeginRound();
            if (_trayTooltip != null) _trayTooltip.BeginRound();
            _tourDelayTween?.Kill();
            _tourDelayTween = null;
            if (levelNumber >= _tourMinLevel)
            {
                _tourDelayTween = DOVirtual.DelayedCall(_tourDelay, PlayTour, true).SetLink(gameObject);
            }
        }

        private void PlayTour()
        {
            _tourDelayTween = null;
            if (_state == PlayPhase.Active && !_collect.HasMoved)
            {
                _room.PlayTour();
            }
        }

        private void ApplyDifficultyTheme(int difficulty)
        {
            if (_difficultyThemes == null)
            {
                return;
            }
            foreach (DifficultyThemeView theme in _difficultyThemes)
            {
                if (theme != null)
                {
                    theme.Apply(difficulty);
                }
            }
        }

        private void OnRoomTapped(Vector2 roomPoint)
        {
            if (_state != PlayPhase.Active || _isPaused)
            {
                return;
            }
            _room.StopTour();
            if (_boosters.IsHandArmed)
            {
                _boosters.TapArmed(roomPoint);
                return;
            }
            _collect.TapAt(roomPoint);
        }

        private void OnWon()
        {
            _state = PlayPhase.Cleared;
            _boosters.CancelArmed();
            StopRoundHelpers();
            if (_tutorial != null) _tutorial.SaveDoneOnWin();
            _input.RoomEnabled = false;
            if (_roomClear != null)
            {
                _roomClear.Play(ShowWinDialog);
            }
            else
            {
                ShowWinDialog();
            }
        }

        private void ShowWinDialog()
        {
            if (_state != PlayPhase.Cleared)
            {
                return;
            }
            AudioService.Play(SfxType.LevelWin);
            ShowModal(_winDialog);
            _winDialog.Show(_winTitle, null, _continueLabel, OnContinue);
        }

        private void StopRoundHelpers()
        {
            if (_feedback != null) _feedback.StopRound();
            if (_hint != null) _hint.StopRound();
            if (_trayTooltip != null) _trayTooltip.StopRound();
            if (_tutorial != null) _tutorial.Stop();
        }

        private void OnFailed(LoseCause reason)
        {
            _state = PlayPhase.Lost;
            _boosters.CancelArmed();
            StopRoundHelpers();
            AudioService.Play(SfxType.LevelFail);
            ShowModal(_failDialog);
            _failDialog.Show(_failTitle, _trayFullInfo, _tryAgainLabel, Restart);
        }

        private void OnPauseClicked()
        {
            if (_state != PlayPhase.Active || _isPaused)
            {
                return;
            }
            SetPaused(true);
            ShowModal(_pauseDialog);
            _pauseDialog.Show(_pauseTitle, null, _continueLabel, Resume, _quitLabel, Restart, Resume);
        }

        private void Resume()
        {
            SetPaused(false);
            _input.ModalRoot = null;
            _input.RoomEnabled = _state == PlayPhase.Active;
        }

        private void Restart()
        {
            LoadLevel(_levelIndex);
        }

        private void OnContinue()
        {
            int next = _levelIndex + 1;
            LoadLevel(next < _library.LevelCount ? next : 0);
        }

        private void ShowModal(DialogView dialog)
        {
            _input.RoomEnabled = false;
            _input.ModalRoot = dialog.transform;
        }

        private void SetPaused(bool paused)
        {
            _isPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
        }
    }
}
