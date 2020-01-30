using UnityEngine;
using UnityEngine.UI;
using com.ootii.Messages;
using Core;

namespace ARZombieShooter
{
	/// <summary>
	/// In-game pause menu
	/// </summary>
	public class PauseMenu : MonoBehaviour
	{
		/// <summary>
		/// Enum to represent state of pause menu
		/// </summary>
		protected enum State
		{
			Open,
			LevelSelectPressed,
			RestartPressed,
			Closed
		}

        /// <summary>
        /// The CanvasGroup that holds the pause menu UI
        /// </summary>
        public GameObject pauseButton;

        public Canvas pauseMenuCanvas;

		public Text titleText;
		
		public Text descriptionText;

		/// <summary>
		/// The buttons present in the pause menu
		/// </summary>
		public Button levelSelectConfirmButton;

		public Button restartConfirmButton;
		
		public Button levelSelectButton;
		
		public Button restartButton;

		public Image topPanel;

		/// <summary>
		/// Color to change the top panel to highlight confirmation button
		/// </summary>
		public Color topPanelDisabledColor = new Color(0f, 0f, 0f, 1f);

		/// <summary>
		/// State of pause menu
		/// </summary>
		protected State m_State;

        /// <summary>
        /// Hide the pause menu on awake
        /// </summary>
        protected void Awake()
        {
            SetPauseMenuCanvas(false);
            m_State = State.Closed;
        }

        private void OnEnable()
        {
            Debug.Log(this.name + " [OnEnable] " + "AddListener(GameState)");
            MessageDispatcher.AddListener("GameState", OnGameStateChanged, true);
            //MessageDispatcher.AddListener("CurrentAmmo", OnCurrentAmmoUpdated, true);
        }

        private void OnDisable()
        {
            Debug.Log(this.name + " [OnDisable] " + "RemoveListener(GameState)");
            MessageDispatcher.RemoveListener("GameState", OnGameStateChanged, true);
            //MessageDispatcher.RemoveListener("CurrentAmmo", OnCurrentAmmoUpdated, true);
        }

        /// <summary>
        /// Unpause the game if the game is paused and the Escape key is pressed
        /// </summary>
        protected virtual void Update()
        {
            //if (UnityEngine.Input.GetKeyDown(KeyCode.Escape) && GameUI.instance.state == GameUIState.Paused)
            //{
            //  Unpause();
            //}
        }

		/// <summary>
		/// Open the pause menu
		/// </summary>
		public void OpenPauseMenu()
		{
            Debug.Log("OpenPauseMenu");
			SetPauseMenuCanvas(true);

            if( GameManager.instance != null )
            {
                //LevelItem level = GameManager.instance.GetLevelForCurrentScene();
                //if (level == null)
                //{
                //    return;
                //}
                //if (titleText != null)
                //{
                //    titleText.text = level.name;
                //}
                //if (descriptionText != null)
                //{
                //    descriptionText.text = level.description;
                //}
            }
            m_State = State.Open;
            Debug.Log("OpenPauseMenu: m_State" + m_State);
        }

        /// <summary>
        /// Close the pause menu
        /// </summary>
        public void ClosePauseMenu()
        {
            Debug.Log("ClosePauseMenu");
            SetPauseMenuCanvas(false);

            levelSelectConfirmButton.gameObject.SetActive(false);
            restartConfirmButton.gameObject.SetActive(false);
            levelSelectButton.interactable = true;
            restartButton.interactable = true;
            topPanel.color = Color.black;

            m_State = State.Closed;
        }

		/// <summary>
		/// Fired when GameUI's State changes
		/// </summary>
		protected void OnGameStateChanged(IMessage rMessage)
		{
            GameState state = (GameState)rMessage.Data;
            Debug.Log("OnGameStateChanged: " + state.Current);
            switch (state.Current) {
                case GameState.State.Paused:    
                    pauseButton.SetActive(false);
                    OpenPauseMenu();
                    break;
                case GameState.State.GameOver:
                    pauseButton.SetActive(false);
                    ClosePauseMenu();
                    break;
                case GameState.State.Normal:
                    pauseButton.SetActive(true);
                    ClosePauseMenu();
                    break;
            }
		}

		/// <summary>
		/// Level select button pressed, display/hide confirmation button
		/// </summary>
		public void LevelSelectPressed()
		{
            Debug.Log("[LevelSelectPressed]" + (m_State));
			bool open = m_State == State.Open;
            Debug.Log("open:" + open);
			restartButton.interactable = !open;
            topPanel.color = open ? topPanelDisabledColor : Color.black;
			levelSelectConfirmButton.gameObject.SetActive(open);
			m_State = open ? State.LevelSelectPressed : State.Open;
		}

		/// <summary>
		/// Restart button pressed, display/hide confirmation button
		/// </summary>
		public void RestartPressed()
		{
			bool open = m_State == State.Open;
			levelSelectButton.interactable = !open;
            topPanel.color = open ? topPanelDisabledColor : Color.black;
			restartConfirmButton.gameObject.SetActive(open);
			m_State = open ? State.RestartPressed : State.Open;
		}

		/// <summary>
		/// Show/Hide the pause menu canvas group
		/// </summary>
		protected void SetPauseMenuCanvas(bool enable)
		{
			pauseMenuCanvas.enabled = enable;
		}

	}
}