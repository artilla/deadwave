using System;
using UnityEngine;
using com.ootii.Messages;
using ARFPS;
using Input = ARFPS.Input;
using Core;
using State = Core.GameState.State;
using SubState = Core.GameState.SubState;
using System.Collections;

namespace ARZombieShooter
{
    public class IGameUIManager
    {
        public delegate void d_OnPause();
        public delegate void d_OnHome();
        public delegate void d_OnResume();

        public d_OnPause OnPause;
        public d_OnHome OnHome;
        public d_OnResume OnResume;
    }
  
    public class GameUIManager : Singleton<GameUIManager>
    {
        [SerializeField] private GameObject menuCanvas; //Menu Canvas
        [SerializeField] private GameObject hudCanvas; //HUD Canvas
        [SerializeField] private GameObject gameOverCanvas; //HUD Canvas
        [SerializeField] private GameObject CompleteView; //HUD Canvas
        [SerializeField] private GameObject FaileView; //HUD Canvas
        [SerializeField] private GameObject MobileInputUI; //HUD Canvas
        [SerializeField] private bool pauseGame; //Set game pause
        [SerializeField] private bool isActive = false; //Menu active state

        /// <summary>
        /// Gets the current UI state
        /// </summary>
        public State state { get; private set; }

        /// <summary>
        /// Fires when the <see cref="State"/> changes
        /// should only allow firing when TouchUI is used
        /// </summary>
        public event Action<State, State> stateChanged;

        //private ARFPSController playerController;
        //private Health playerHealth;
        //private GameManager gameManager;
        private ILevelManager levelManager;
        private IGameManager gameManager;

        #region MonoBehaviour
        /// <summary>
        /// Set initial values, cache attached components
        /// and configure the controls
        /// </summary>
        protected override void Awake()
        {
            base.Awake();
            Time.timeScale = 1;
            // singleton의 경우 나머지 것들은 binding되었다가 unbinding됨
            if(instance == this )
            {
                gameManager = Binder<IGameManager>.Bind();
                levelManager = Binder<ILevelManager>.Bind();
            }
            Debug.Log("GameUIManager [Awake] levelManager: " + levelManager);
        }

        private void OnEnable()
        {
            Debug.Log("GameUIManager [OnEnable]");
            //MessageDispatcher.AddListener("LevelManager", "LevelFailed", OnLevelFailed, true);
            //MessageDispatcher.AddListener("LevelManager", "LevelCompleted", OnLevelCompleted, true);
            levelManager.OnLevelCompleted += OnLevelCompleted;
            levelManager.OnLevelFailed += OnLevelFailed;
        }

        private void OnDisable()
        {
            //MessageDispatcher.RemoveListener("LevelManager", "LevelFailed", OnLevelFailed, true);
            //MessageDispatcher.RemoveListener("LevelManager", "LevelCompleted", OnLevelCompleted, true);
            levelManager.OnLevelCompleted -= OnLevelCompleted;
            levelManager.OnLevelFailed -= OnLevelFailed;
        }

        void Start()
        {
            Debug.Log("GameUIManager [Start]");
            //gameManager = GameObject.FindGameObjectWithTag("GameManager").GetComponent<GameManager>();
            //playerController = GameManager.instance.Player.GetComponent<ARFPSController>();
            //playerHealth = GameManager.instance.Player.GetComponent<Health>();
            //CompleteView.SetActive(false);
            SetState(State.Normal);
        }

        protected override void OnDestroy()
        {
            Debug.Log("GameUIManager [OnDestroy]");
            base.OnDestroy();
            // singleton일 경우 
            if (instance == this)
            {
                Binder<IGameManager>.Unbind();
                Binder<ILevelManager>.Unbind();
            }
        }

        /// <summary>
        /// Called every frame
        /// </summary>
        public void Update()
        {
            Handler();
        }

        #endregion

        #region Privates for MonoBehaviour
        /// <summary>
        /// Enabled/Disabled menu and HUD by keycode action
        /// </summary>
        protected void Handler()
        {
            if (Input.GetButtonDown("Pause"))
            {
                if( state == State.Paused )
                {
                    Unpause();
                } else
                {
                    Pause();
                }
            }

            //if (InputManager.GetButtonDown("Menu"))
            //{
            //    isActive = !isActive;
            //    menuCanvas.SetActive(isActive);
            //    hudCanvas.SetActive(!isActive);
            //    if (playerHealth.IsAlive)
            //        Game.Instance.PlayerControllPause(isActive);
            //    playerController.MouseLook.SetCursorLock(!isActive);
            //    if (pauseGame) Time.timeScale = (isActive) ? 0 : 1;
            //}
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
            gameManager.LoadHome();
        }

        public void OnRestartButton()
        {
            Debug.Log("OnRestartButton");
            gameManager.RestartLevel();
        }

        public void OnNextButton()
        {
            Debug.Log("OnNextButton");
            gameManager.LoadNextLevel();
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

        #endregion

        #region Public Methods
        /// <summary>
        /// Called when the game is over
        /// </summary>
        public void GameOver(SubState sub)
        {
            SetState(State.GameOver, sub);
        }

        /// <summary>
        /// Pause the game and display the pause menu
        /// </summary>
        public void Pause()
        {
            Debug.Log("Pause");
            SetState(State.Paused);
        }

        /// <summary>
        /// Resume the game and close the pause menu
        /// </summary>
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

        #region Privates 
        void OnLevelFailed()
        {
            Debug.Log("OnLevelFailed");
            GameOver(SubState.Fail);
        }

        void OnLevelCompleted()
        {
            Debug.Log("OnLevelCompleted");
            //if( CompleteView != null )
            //{
            //    CompleteView.SetActive(true);
            //}
            GameOver(SubState.Complete);
        }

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
                case State.Normal:
                    Time.timeScale = 1f;
                    break;
                case State.Paused:
                    Time.timeScale = 0f;
                    Debug.Log("set timeScale: " + Time.timeScale);
                    break;
                case State.GameOver:
                    StartCoroutine(WaitKillCam(2.0f));
                    Debug.Log("set timeScale: " + Time.timeScale);
                    break;
                default:
                    throw new ArgumentOutOfRangeException("newState", newState, null);
            }
            state = newState;
            MessageDispatcher.SendMessage(null, "GameState", new GameState(oldState, newState, sub), 0);
            //if (stateChanged != null)
            //{
            //    Debug.Log("call stateChanged");
            //    stateChanged(oldState, state);
            //}
        }

        #endregion

        #region utilities
        private IEnumerator WaitKillCam(float waitTime)
        {
            Debug.Log("WaitKillCam: " + Time.time);
            yield return new WaitForSeconds(waitTime);
            Time.timeScale = 0f;
            Debug.Log("WaitKillCam: " + Time.time);
        }
        #endregion









    }
}