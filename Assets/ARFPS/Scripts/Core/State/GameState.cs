using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Core
{
	public class GameState
	{
		/// <summary>
		/// The states the UI can be in
		/// </summary>
		public enum State
		{
			/// <summary>
			/// The game is in its normal state. Here the player can pan the camera, select units and towers
			/// </summary>
			Normal,

			/// <summary>
			/// The game is Paused. Here, the player can restart the level, or quit to the main menu
			/// </summary>
			Paused,

			/// <summary>
			/// The game is over and the level was failed/completed
			/// </summary>
			GameOver,


            PopuUp
		}

        public enum SubState
        {
            Complete,
            Fail,
            Pause,
            Popup
        }

		public State Old { get { return old; } }
		public State Current { get { return current; } }
        public SubState Sub { get { return sub; } }

        State old;
		State current;
        SubState sub;

		public GameState(State oldState, State newState)
		{
			this.old = oldState;
			this.current = newState;
		}

        public GameState(State oldState, State newState, SubState sub)
        {
            this.old = oldState;
            this.current = newState;
            this.sub = sub;
        }
    }
}
