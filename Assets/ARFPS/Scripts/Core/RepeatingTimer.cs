using System;

namespace ARFPS
{
	/// <summary>
	/// A Timer that repeats until it is stopped - the callback is fired at the end of every repetition
	/// </summary>
	public class RepeatingTimer : Timer
	{
		/// <summary>
		/// Constructor
		/// </summary>
		/// <param name="time">The time of one cycle</param>
		/// <param name="onElapsed">The event fired at the end of each cycle</param>
		public RepeatingTimer(float time, Action onElapsed = null, bool immediately = false)
            : base(time, onElapsed, immediately)
		{
		}

		/// <summary>
		/// Ticks and does not turn off on elapse
		/// </summary>
		/// <param name="deltaTime">The change in time since last tick</param>
		/// <returns>false always to ensure that the timer is not automatically removed</returns>
		public override bool Tick(float deltaTime)
		{
			if (AssessTime(deltaTime))
			{
				Reset();
			}

			return false;
		}
	}
}