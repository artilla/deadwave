using System;
using System.Collections.Generic;
using Core.Data;
using UnityEngine;

namespace ARZombieShooter
{
    /// <summary>
    /// The data store for TD
    /// </summary>
    public sealed class GameDataStore : IDataStore
	{
        public float masterVolume = 1;

        public float sfxVolume = 1;

        public float musicVolume = 1;

        public int level = 0;

        public List<LevelSaveData> completedLevels = new List<LevelSaveData>();

		public PlayerData playerData = new PlayerData();

        /// <summary>
        /// Outputs to debug
        /// </summary>
        public void PreSave()
        {
            Debug.Log("[GAME] Saving Game");
        }

        /// <summary>
        /// Outputs to debug
        /// </summary>
        public void PostLoad()
        {
            Debug.Log("[GAME] Loaded Game");
        }

		/// <summary>
		/// Marks a level complete
		/// </summary>
		/// <param name="levelId">The levelId to mark as complete</param>
		/// <param name="starsEarned">Stars earned</param>
		public void CompleteLevel(string levelId, int starsEarned)
		{
			//foreach (LevelSaveData level in completedLevels)
			//{
			//	if (level.id == levelId)
			//	{
			//		level.numberOfStars = Mathf.Max(level.numberOfStars, starsEarned);
			//		return;
			//	}
			//}
			//completedLevels.Add(new LevelSaveData(levelId, starsEarned));
		}

		/// <summary>
		/// Determines if a specific level is completed
		/// </summary>
		/// <param name="levelId">The level ID to check</param>
		/// <returns>true if the level is completed</returns>
		public bool IsLevelCompleted(string levelId)
		{
			//foreach (LevelSaveData level in completedLevels)
			//{
			//	if (level.id == levelId)
			//	{
			//		return true;
			//	}
			//}
			return false;
		}

		/// <summary>
		/// Retrieves the star count for a given level
		/// </summary>
		public int GetNumberOfStarForLevel(string levelId)
		{
			//foreach (LevelSaveData level in completedLevels)
			//{
			//	if (level.id == levelId)
			//	{
			//		return level.numberOfStars;
			//	}
			//}
			return 0;
		}
	}

	[Serializable]
	public class LevelSaveData
	{
		public int index;
		public int score;
		public float time;
		public int killed;

		public LevelSaveData(int index, int score, float time, int killed)
		{
			this.index = index;
			this.score = score;
			this.time = time;
			this.killed = killed;
		}
	}
}