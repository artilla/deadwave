using System;
using System.Collections.Generic;

namespace ARZombieShooter
{
    public sealed class GameDataStore
	{
        public float                masterVolume    = 1;
        public float                sfxVolume       = 1;
        public float                musicVolume     = 1;

        public int                  level           = 0;
        public List<LevelSaveData>  completedLevels = new List<LevelSaveData>();

		public PlayerData           playerData = new PlayerData();
	}

	[Serializable]
	public class LevelSaveData
	{
		public int index;
		public int score;
		public float time;
		public int killed;

        public LevelSaveData() { } // Easy Save creates records before populating their fields.

		public LevelSaveData(int index, int score, float time, int killed)
		{
			this.index = index;
			this.score = score;
			this.time = time;
			this.killed = killed;
		}
	}
}