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
            Intro,

			Normal,

			Paused,

			GameOver,

            Insert,
		}

        public enum SubState
        {
            Complete,
            Fail,
            Pause,
            Popup,
            Shop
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
