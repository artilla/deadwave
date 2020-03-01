using System;
using UnityEngine;
using com.ootii.Messages;
using ARFPS;
using Input = ARFPS.Input;
using Core;
using State = Core.GameState.State;
using SubState = Core.GameState.SubState;
using System.Collections;
using SIS;
using UnityEngine.Events;

namespace ARZombieShooter
{
    public class IGameUIManager
    {
        public delegate void d_OnPause();
        public delegate void d_OnHome();
        public delegate void d_OnResume();

        public d_OnPause    OnPause;
        public d_OnHome     OnHome;
        public d_OnResume   OnResume;
    }
  
    public class GameUIManager : Singleton<GameUIManager>
    {
        [SerializeField] private GameObject menuCanvas; //Menu Canvas
        [SerializeField] private GameObject hudCanvas; //HUD Canvas
        [SerializeField] private GameObject gameOverCanvas; //HUD Canvas
        [SerializeField] private GameObject CompleteView; //HUD Canvas
        [SerializeField] private GameObject FaileView; //HUD Canvas
        [SerializeField] private GameObject MobileInputUI; //HUD Canvas
        [SerializeField] private bool       pauseGame; //Set game pause
        [SerializeField] private bool       isActive = false; //Menu active state

        public State state { get; private set; }

        public event Action<State, State>   stateChanged;

        private LevelManager                _levelManager;
        private GameManager                 _gameManager;
        private PopupViewModel              _popupManager;

        #region MonoBehaviour
        /// <summary>
        /// Set initial values, cache attached components and configure the controls
        /// </summary>
        protected override void Awake()
        {
            base.Awake();
            if (instance == this)
            {
                Store.Set<GameUIManager>(Store.GameUIManager, this);
            }

            Time.timeScale = 1;
        }

        void Start()
        {
            Debug.Log("GameUIManager [Start]");
            // singleton의 경우 다른 instance들은 생성되었다가 destory되기 때문에 binding되었다가 unbinding됨
            if (instance == this)
            {
                _gameManager = Store.Get<GameManager>(Store.GameManager);
                _levelManager = Store.Get<LevelManager>(Store.LevelManager);
                _popupManager = GetComponentInChildren<PopupViewModel>();

                MessageDispatcher.AddListener("LevelManager", "OnLevelChanged", OnLevelChanged, true);
                _levelManager.OnLevelCompleted += OnLevelCompleted;
                _levelManager.OnLevelFailed += OnLevelFailed;
            }
            Debug.Log("GameUIManager [Start] levelManager: " + _levelManager);

            SetState(State.Intro);
        }

        protected override void OnDestroy()
        {
            Debug.Log("GameUIManager [OnDestroy]");
            base.OnDestroy();
            // singleton일 경우 
            if (instance == this)
            {
                Store.Set<GameUIManager>(Store.GameUIManager, null);
                MessageDispatcher.RemoveListener("LevelManager", "OnLevelChanged", OnLevelChanged, true);
                _levelManager.OnLevelCompleted -= OnLevelCompleted;
                _levelManager.OnLevelFailed -= OnLevelFailed;
            }
        }
        #endregion


        #region UI Binding Methods

        public void OnExitButton()
        {
            Debug.Log("OnExitButton");
            ExitGame();
        }

        // CompleteView/Home
        // PauseView/MainMenu
        public void OnHomeButton()
        {
            Debug.Log("OnHomeButton");
            SetState(State.Normal);
            _gameManager.LoadHome();
        }

        public void OnRestartButton()
        {
            Debug.Log("OnRestartButton");
            SetState(State.Normal);
            _gameManager.RestartLevel();
        }

        public void OnNextButton()
        {
            Debug.Log("OnNextButton");
            SetState(State.Normal);
            _gameManager.NextLevel();
        }

        public void OnPauseButton()
        {
            Debug.Log("OnPauseButton");
            Pause();
        }

        public void OnResumeButton()
        {
            Debug.Log("OnResumeButton");
            Unpause();
        }

        public void OnShopReturnButton()
        {
            Debug.Log("OnShopReturnButton");
            Unpause();
            MessageDispatcher.SendMessage(null, "OnUpdateInventory", null, EnumMessageDelay.NEXT_UPDATE);
        }

        public void OnContinueButton()
        {
            Debug.Log("OnContinueButton");
            if (DBManager.GetFunds("coins") < 50 )
            {
                _popupManager.Show("Not enough coins! \n Buy coins at Shop menu");
            } else
            {
                _gameManager.ContinueLevel();
            }
        }

        public void OnCoinsClicked()
        {
            Debug.Log("OnCoinsClicked");
            SetState(State.Paused, SubState.Shop);
            //_gameManager.Player.GetComponent<PlayerHandler>().IncreaseCurrentAmmo();
        }

        #endregion

        #region Public Methods
        public void GameOver(SubState sub)
        {
            SetState(State.GameOver, sub);
        }

        public void Pause()
        {
            Debug.Log("Pause");
            SetState(State.Paused, SubState.Pause);
            // Open PaseMenu
        }

        public void Unpause()
        {
            Debug.Log("Unpause");
            SetState(State.Normal);
        }

        public void ButtonClicked()
        {
            Debug.Log("ButtonClicked");
        }

        public void ExitGame()
        {
            Debug.Log("ExitGame");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit ();
#endif

        }

        #endregion

        #region Event Handler Methods
        // LevelManager
        void OnLevelChanged(IMessage rMessage)
        {
            Debug.Log("[OnLevelChanged] " + rMessage);
            LevelMessage cmd = (LevelMessage)rMessage.Data;
            if (cmd == LevelMessage.Start)
            {
                SetState(State.Normal);
            }
            else if (cmd == LevelMessage.Continue)
            {
                SetState(State.Normal);
            }
        }

        public void OnLevelFailed()
        {
            Debug.Log("OnLevelFailed");
            GameOver(SubState.Fail);
        }

        public void OnLevelCompleted()
        {
            Debug.Log("OnLevelCompleted");
            GameOver(SubState.Complete);
        }
        #endregion

        #region Privates 

        /// <summary>
        /// Changes the state and fires <see cref="stateChanged"/>
        /// </summary>
        /// <param name="newState">The state to change to</param>
        /// <exception cref="ArgumentOutOfRangeException">thrown on an invalid state</exception>
        void SetState(State newState, SubState sub = 0)
        {
            Debug.Log("SetState: " + newState + ", " + state + ", " + Time.timeScale);
            DebugInfoScreen.SetInfo("GameUIState", newState.ToString());

            if (state == newState)
            {

            }
            State oldState = state;
            //if (oldState == State.Paused || oldState == State.GameOver)
            //{
            //    Time.timeScale = 1f;
            //}

            switch (newState)
            {
                case State.Intro:
                case State.Normal:
                    Time.timeScale = 1f;
                    break;
                case State.Paused:
                    Time.timeScale = 0f;
                    Debug.Log("set timeScale: " + Time.timeScale);
                    break;
                case State.GameOver:
                    Time.timeScale = 0f;
                    Debug.Log("set timeScale: " + Time.timeScale);
                    break;
                default:
                    throw new ArgumentOutOfRangeException("newState", newState, null);
            }
            state = newState;
            MessageDispatcher.SendMessage(null, "GameState", new GameState(oldState, newState, sub), 0);
        }

        #endregion

        #region utilities
        public static void ShowDialog(string title, string desc, UnityAction action = null, float showTime = 2f)
        {
            Debug.Log("[popup] [ShowDialog]");
            if (instance && instance._popupManager)
            {
                instance._popupManager.ShowDialog(title, desc, action, showTime);
            } else
            {
                action?.Invoke();
            }
        }
        #endregion

    }
}