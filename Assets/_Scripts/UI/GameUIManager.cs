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
        public delegate void    d_OnPause();
        public delegate void    d_OnHome();
        public delegate void    d_OnResume();

        public d_OnPause        OnPause;
        public d_OnHome         OnHome;
        public d_OnResume       OnResume;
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
        
        public State    stateMain   { get; private set; }
        public SubState stateSub    { get; private set; }

        public event Action<State, State>   stateChanged;

        private GameManager                 _gameManager;
        private PopupViewModel              _popupManager;
        DeadWave.CombatLayout layout;

        private State       _oldState;
        private SubState    _oldSub;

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
                layout = new DeadWave.CombatLayout(transform);
            }

            Time.timeScale = 1;
        }

        void Update() => layout?.Refresh();

        void Start()
        {
            // singleton의 경우 다른 instance들은 생성되었다가 destory되기 때문에 binding되었다가 unbinding됨
            if (instance == this)
            {
                _gameManager = Store.Get<GameManager>(Store.GameManager);
                _popupManager = GetComponentInChildren<PopupViewModel>();
                LevelManager.LevelMessageListener += OnLevelStateChanged;
            }
            SetState(State.Intro);
        }

        protected override void OnDestroy()
        {

            if (instance == this)
            {
                Store.Set<GameUIManager>(Store.GameUIManager, null);
                LevelManager.LevelMessageListener -= OnLevelStateChanged;
            }
            base.OnDestroy();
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
            Time.timeScale = 1f;
            _gameManager.LoadHome();
        }

        public void OnRestartButton()
        {
            SetState(State.Intro);
            _gameManager.RestartLevel();
        }

        public void OnNextButton()
        {
            SetState(State.Intro);
            _gameManager.NextLevel();
        }

        public void OnPauseButton()
        {
            Pause();
        }

        public void OnResumeButton()
        {
            SetState(_oldState, _oldSub);
        }

        public void OnShopReturnButton()
        {
            bool returningToResult = _oldState == State.GameOver;
            SetState(_oldState, _oldSub);
            // Results stay paused. Replace any loan before Next Day can start.
            if (returningToResult)
                MessageDispatcher.SendMessage(null, "OnUpdateInventory", null, 0);
            else
                MessageDispatcher.SendMessage(null, "OnUpdateInventory", null, EnumMessageDelay.NEXT_UPDATE);
        }

        public void OnContinueButton()
        {
            if (DBManager.GetFunds("coins") < GameManager.GameConfig.ContinueFunds)
            {
                OnCoinsClicked();
            }
            else
            {
                _gameManager.ContinueLevel();
            }
        }

        internal string ShopWeapon { get; private set; }

        public void OnCoinsClicked() => OpenShop(null);

        internal void OpenShop(string weapon)
        {
            if (DeadWave.WeeklySurvival.Playing)
            {
                DeadWave.PlayMetrics.Event("weekly_shop_blocked");
                LevelManager.instance?.Guidance?.FieldMessage(DeadWave.GameText.Get("SHOP CLOSED DURING WEEKLY"));
                return;
            }
            if (stateMain == State.Paused && stateSub == SubState.Shop) return;
            ShopWeapon = weapon;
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
            SetState(State.Paused, SubState.Pause);
            // Open PaseMenu
        }

        public void Unpause()
        {
            SetState(State.Normal);
        }

        public void ExitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit ();
#endif

        }

        #endregion

        #region Event Handler Methods
        // LevelManager
        public void OnLevelStateChanged(LevelMessage message)
        {
            //Debug.Log("[OnLevelChanged] " + message);
            if (message == LevelMessage.Start)
            {
                SetState(State.Normal);
            }
            else if (message == LevelMessage.Continue)
            {
                SetState(State.Normal);
            } else if (message == LevelMessage.Complete)
            {
                GameOver(SubState.Complete);
            } else if (message == LevelMessage.Failed)
            {
                GameOver(SubState.Fail);
            }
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
            //Debug.Log("SetState: " + newState + ", " + state + ", " + Time.timeScale);
            //DebugInfoScreen.SetInfo("GameUIState", newState.ToString());

            if (stateMain == newState)
            {

            }
            _oldState = stateMain;
            _oldSub   = stateSub;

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
            stateMain = newState;
            stateSub = sub;
            MessageDispatcher.SendMessage(null, "GameState", new GameState(_oldState, stateMain, stateSub), 0);
        }

        #endregion

        #region utilities
        public static void ShowDialog(string title, string desc, UnityAction action = null, float showTime = 2f)
        {
            //Debug.Log("[popup] [ShowDialog]");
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