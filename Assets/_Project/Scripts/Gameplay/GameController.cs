using TinyRoom.Core;
using TinyRoom.Data;
using TinyRoom.Gameplay.Room;
using TinyRoom.UI;
using UnityEngine;

namespace TinyRoom.Gameplay
{
    public enum GameState
    {
        None = 0,
        Play = 1,
        Won = 2,
        Fail = 3
    }

    public class GameController : MonoBehaviour
    {
        private const string LevelPrefsKey = "TinyRoom.LevelIndex";

        [SerializeField] private RoomArtLibrary _library;
        [SerializeField] private RoomView _room;
        [SerializeField] private CollectController _collect;
        [SerializeField] private BoosterController _boosters;
        [SerializeField] private GameInput _input;
        [SerializeField] private HudView _hud;
        [SerializeField] private BoosterBarView _boosterBar;
        [SerializeField] private AudioService _audio;
        [SerializeField] private FeedbackController _feedback;
        [SerializeField] private TutorialController _tutorial;
        [SerializeField] private HintController _hint;
        [SerializeField] private RoomClearView _roomClear;
        [SerializeField] private DialogView _winDialog;
        [SerializeField] private DialogView _failDialog;
        [SerializeField] private DialogView _pauseDialog;
        [SerializeField] private int _targetFrameRate = 60;
        [SerializeField] private string _winTitle = "Well Done!";
        [SerializeField] private string _continueLabel = "Continue";
        [SerializeField] private string _failTitle = "Level Failed";
        [SerializeField] private string _trayFullInfo = "Tray is full!";
        [SerializeField] private string _timeoutInfo = "Out of time!";
        [SerializeField] private string _tryAgainLabel = "Try Again";
        [SerializeField] private string _pauseTitle = "Paused";
        [SerializeField] private string _quitLabel = "Retry";

        private LevelData _level;
        private int _levelIndex;
        private GameState _state;
        private float _timeLeft;
        private bool _isTimerRunning;
        private bool _isPaused;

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
            _collect.FirstMove += OnFirstMove;
            _collect.Won += OnWon;
            _collect.Failed += OnFailed;
            _hud.PauseButton.Clicked += OnPauseClicked;
        }

        private void OnDestroy()
        {
            if (_input != null) _input.RoomTapped -= OnRoomTapped;
            if (_collect != null)
            {
                _collect.FirstMove -= OnFirstMove;
                _collect.Won -= OnWon;
                _collect.Failed -= OnFailed;
            }
            if (_hud != null) _hud.PauseButton.Clicked -= OnPauseClicked;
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

        private void Update()
        {
            if (_state != GameState.Play || !_isTimerRunning || _isPaused)
            {
                return;
            }
            _timeLeft -= Time.deltaTime;
            if (_timeLeft <= 0f)
            {
                _timeLeft = 0f;
                _isTimerRunning = false;
                _boosters.CancelArmed();
                _collect.NotifyTimeUp();
            }
            _hud.SetTimer(_timeLeft, _level.EffectiveTimeLimit);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && _state == GameState.Play && !_isPaused && _collect.HasMoved)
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
                _state = GameState.None;
                return;
            }
            PlayerPrefs.SetInt(LevelPrefsKey, index);

            if (_roomClear != null) _roomClear.Restore();
            _room.Build(_level, _library);
            _collect.StartRound(_level);
            _boosters.ResetForRound();
            _hud.SetLevel(_level.LevelNumber > 0 ? _level.LevelNumber : index + 1);
            _timeLeft = _level.EffectiveTimeLimit;
            _isTimerRunning = false;
            _hud.ResetTimer(_timeLeft);
            _state = GameState.Play;
            _input.ModalRoot = null;
            _input.RoomEnabled = true;
            if (_boosterBar != null)
            {
                _boosterBar.PlayEntrance();
            }
            if (_feedback != null) _feedback.StartRound();
            if (_tutorial != null) _tutorial.Prepare(_level);
            if (_hint != null) _hint.BeginRound();
        }

        private void OnRoomTapped(Vector2 roomPoint)
        {
            if (_state != GameState.Play || _isPaused)
            {
                return;
            }
            if (_boosters.IsHandArmed)
            {
                if (!_collect.HasMoved)
                {
                    OnFirstMove();
                }
                _boosters.TapArmed(roomPoint);
                return;
            }
            _collect.TapAt(roomPoint);
        }

        private void OnFirstMove()
        {
            if (_state == GameState.Play && !_isTimerRunning && _timeLeft > 0f)
            {
                _isTimerRunning = true;
            }
        }

        private void OnWon()
        {
            _state = GameState.Won;
            _isTimerRunning = false;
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
            if (_state != GameState.Won)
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
            if (_tutorial != null) _tutorial.Stop();
        }

        private void OnFailed(FailReason reason)
        {
            _state = GameState.Fail;
            _isTimerRunning = false;
            _boosters.CancelArmed();
            StopRoundHelpers();
            AudioService.Play(reason == FailReason.Timeout ? SfxType.LevelLose : SfxType.LevelFail);
            ShowModal(_failDialog);
            _failDialog.Show(_failTitle, reason == FailReason.Timeout ? _timeoutInfo : _trayFullInfo, _tryAgainLabel, Restart);
        }

        private void OnPauseClicked()
        {
            if (_state != GameState.Play || _isPaused)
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
            _input.RoomEnabled = _state == GameState.Play;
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
