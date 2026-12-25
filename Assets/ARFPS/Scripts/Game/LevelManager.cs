using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using com.ootii.Messages;
using ARZombieShooter;
using UnityEngine.XR.ARFoundation;
using UnityEngine.Events;
using SIS;
using DeadWave;

namespace ARFPS
{
    public enum LevelState
    {
        None = 0,
        Intro,
        Start,
        SpawningEnemies,
        AllEnemiesSpawned,
        Stop,
        Lose,
        Win
    }

    public enum LevelMessage {
        Start = 1,
        Pause,
        StopSpawn, // Pause 후에 Main Menu로 이동 시 spawner 멈춤
        End,
        Continue,
        Complete,
        Failed
    }

    public class LevelManager : Singleton<LevelManager>
    {
        // publish (outbound)
        public static event UnityAction<LevelMessage>   LevelMessageListener;
        public static event UnityAction<float, int>     OnScoreChanged; //(float score, int killed)

        public string                   LevelName = "Level";
        public LevelState               _levelState;

        public string                   spawnerName;
        public SpawnManager             spawnManager;

        private bool                    _isAR;
        private DayAndNightControl      _timeController;
        private LevelState              oldState;
        private int                     _currentLevel;
        private int                     _levelScore;
        private float                   _levelTime;
        private int                     _levelCoins;
        private int                     _levelKilled;
        private int _creditedScore, _creditedKills;
        internal int Headshots { get; private set; }
        internal int BestChain { get; private set; }
        int headChain;
        internal ZombieHandler PriorityTarget { get; private set; }
        internal float RescueTime { get; private set; }
        internal string FieldResult { get; private set; }
        internal const int FieldBonus = 50;
        private float                   startTime;
        private float                   endTime;
        private bool                    _debug_quickStart = false;

        private IAgentManager           agentManager;
        private GameManager             _gameManager;
        private PlayerHandler           _playerHandler;
        private List<Agent>             _agents = new List<Agent>();

        public int                      _NumberOfEnemies;
        internal bool FastRetry { get; private set; }
        internal DeadWave.HuntOverlay Guidance { get; private set; }

        public static DayAndNightControl TimeController
        {
            get { return instance._timeController; }
        }

        public int NumberOfEnemies { 
            get { return _NumberOfEnemies; }
            set { _NumberOfEnemies = value; }
        }

        public int CurrentLevel
        {
            get { return _currentLevel; }
        }

        internal bool Holding => GameManager.PlayMode == GamePlayMode.Story && DayRules.Objective(_currentLevel) == Mission.Hold;
        internal int ClockValue => Holding
            ? Mathf.CeilToInt((1 - _timeController.currentTime) * _timeController.SecondsInAFullDay)
            : _levelKilled;

        internal string ClockText
        {
            get
            {
                if (GameManager.PlayMode == GamePlayMode.Survival) return _timeController.timeOfDay;
                if (Holding) return ClockValue + "s";
                return _levelKilled + "/" + DayRules.Target(_currentLevel);
            }
        }

        internal string GetLevelDate()
        {
            return $"Day {_timeController.currentDay}  {(int)_levelTime / 60:00}:{(int)_levelTime % 60:00}";
        }

        public int LevelScore
        {
            get { return _levelScore; }
        }

        public float LevelTime
        {
            get { return _levelTime; }
        }

        public int LevelCoins
        {
            get { return _levelCoins; }
        }

        public int LevelKilled
        {
            get { return _levelKilled; }
        }

        public int ContinueFunds
        {
            get { return _gameManager._gameConfig.ContinueFunds;  }
        }

        #region Monobehavior
        protected override void Awake()
        {
            base.Awake();

            Store.Set<LevelManager>(Store.LevelManager, this);
            agentManager = Binder<IAgentManager>.Bind();

            _timeController = GetComponent<DayAndNightControl>();
        }

        // Scope deferred transform updates to the AR gameplay scene. Unity syncs
        // before simulation. Queries that need the current animated pose sync explicitly.
        private bool _restoreAutoSync;

        private void BeginPhysicsBatching()
        {
            if (!Physics.autoSyncTransforms) return;
            _restoreAutoSync = true;
            Physics.autoSyncTransforms = false;
        }

        private void EndPhysicsBatching()
        {
            if (!_restoreAutoSync) return;
            Physics.SyncTransforms();
            Physics.autoSyncTransforms = true;
            _restoreAutoSync = false;
        }

        internal static void SyncBeforeQuery()
        {
            if (!Physics.autoSyncTransforms) Physics.SyncTransforms();
        }

        private void OnEnable()
        {
            if (instance == this && gameObject.scene.name == "LevelAR")
                BeginPhysicsBatching();
            // 불특정 Component에게 보낼 때는 Message가 좋다
            MessageDispatcher.AddListener(spawnerName, "OnSpawnStarted", OnSpawnStart, true);
            MessageDispatcher.AddListener(spawnerName, "OnSpawnCompleted", OnSpawnComplete, true);
        }

        private void OnDisable()
        {
            EndPhysicsBatching();
            MessageDispatcher.RemoveListener(spawnerName, "OnSpawnStarted", OnSpawnStart, true);
            MessageDispatcher.RemoveListener(spawnerName, "OnSpawnCompleted", OnSpawnComplete, true);
        }

        void Start()
        {
            //Debug.Log("[Level] [GameManger]Start PlayMode: " + GameManager.PlayMode + ",  ID: " + GameManager.instance.GetInstanceID());
            // consumer
            _gameManager = Store.Get<GameManager>(Store.GameManager);
            _playerHandler = _gameManager.player?.GetComponent<PlayerHandler>();
            _isAR = GameManager.IsAR;
           
            agentManager.OnCreated += IncrementNumberOfEnemies;
            agentManager.OnDestroyed += DecrementNumberOfEnemies;

            // set dynamic spawn data
            if (spawnManager)
            {
                if( GameManager.PlayMode == GamePlayMode.Story )
                {
                    spawnManager.IsDynamic = true;
                    spawnManager.GenerateSpawnData(_gameManager.CurrentLevel, GameManager.GameConfig.ZombieCollection);
                    spawnManager.InstantiateSpawnSystem();
                } else
                {
                    spawnManager.InstantiateInfiniteSpawn();
                }
            }

            Guidance = DeadWave.HuntOverlay.ForCombat(this);
            StartLevel();
        }

        protected override void OnDestroy()
        {
            //Debug.Log("[Level] OnDestroy agentManager: " + agentManager);
            if (agentManager != null)
            {
                agentManager.OnCreated -= IncrementNumberOfEnemies;
                agentManager.OnDestroyed -= DecrementNumberOfEnemies;
                Binder<IAgentManager>.Unbind();
            }
            base.OnDestroy();
        }
        #endregion

        #region MessageDispatcher

        void OnSpawnStart(IMessage rMessage)
        {
            ChangeLevelState(LevelState.SpawningEnemies);
        }

        void OnSpawnComplete(IMessage rMessage)
        {
            ChangeLevelState(LevelState.AllEnemiesSpawned);
        }

        void OnSpawnUpdated(IMessage rMessage)
        {
        }

        #endregion

        /// <summary>
        /// 
        /// Entry Point
        /// Start the day chosen by GameManager.
        /// 
        /// </summary>
        public void StartLevel() => BeginLevel(false);

        private void BeginLevel(bool fastRetry)
        {
            FastRetry = fastRetry;
            usedAdContinue = false;
            _currentLevel = Mathf.Max(1, _gameManager.CurrentLevel);
            Headshots = BestChain = headChain = 0;
            PriorityTarget = null;
            RescueTime = 0;
            FieldResult = null;
            DualPistolTrial.SetForDay(GameManager.PlayMode == GamePlayMode.Story && _currentLevel == 2);
            DeadWave.PlayMetrics.Begin(GameManager.PlayMode, _currentLevel, fastRetry);
            Guidance.ResetAttempt();
            _creditedScore = _creditedKills = 0;
            _levelScore = 0;
            _levelCoins = GameManager.PlayMode == GamePlayMode.Story ? DayRules.StoryCoins(_currentLevel) : 0;
            _levelKilled = 0;
            _levelTime = 0;

            //Debug.Log("[Level] [StartLevel] _currentLevel: " + _currentLevel + ", PlayMode: " + GameManager.PlayMode);

            if (_timeController)
            {
                _timeController.currentTime = 0f;
                if(GameManager.PlayMode == GamePlayMode.Story ) {
                    _timeController.currentDay = _currentLevel;
                    if (Holding) _timeController.SecondsInAFullDay = DayRules.HoldSeconds(_currentLevel);
                } else {
                    _timeController.currentDay = 1;
                }
            }
            //KillAllEnemy()
            foreach (Agent agent in _agents.ToArray()) {
                agent.KillSelf();
            }
            _agents.Clear();
            NumberOfEnemies = 0;
            ChangeLevelState(LevelState.Intro);
        }

        // Hold ends at the deadline. Survival starts another day.
        public void OnDayPassed(int currentDay)
        {
            //Debug.Log("[Level] [OnDayPassed] currentDay: " + currentDay + ", PlayMode: " + GameManager.PlayMode);
            if (_levelState != LevelState.SpawningEnemies || currentDay != _timeController.currentDay) return;
            if (Holding)
            {
                LevelMessageListener?.Invoke(LevelMessage.StopSpawn);
                ChangeLevelState(LevelState.Win);
                return;
            }
            if (GameManager.PlayMode == GamePlayMode.Survival)
            {
                if (_timeController)
                {
                    int earned = DayRules.SurvivalCoins(currentDay);
                    DBManager.IncreaseFunds("coins", earned);
                    _levelCoins += earned;
                    _timeController.currentDay++;
                    foreach (var agent in _agents)
                        if (agent) SetAgentByLevel(agent);
                    GameManager.PlayerData.survivalDay = Mathf.Max(GameManager.PlayerData.survivalDay, _timeController.currentDay);
                    GameManager.PlayerData.survivalKilled = Mathf.Max(GameManager.PlayerData.survivalKilled, _levelKilled);
                    GameManager.SavePlayerData();
                    _timeController.StartDay();
                }
            }
        }

        public void OnPlayerDeath()
        {
            if (_levelState == LevelState.Win || _levelState == LevelState.Lose) return;
            ChangeLevelState(LevelState.Lose);
        }

        // Use an existing spawn, so the side objective never increases the swarm cap.
        internal void WeeklySpawn(ZombieHandler enemy,int index)
        {
            if (!enemy || !DeadWave.WeeklySurvival.Playing) return;
            if (DeadWave.WeeklySurvival.Mode == 3 && index % 3 == 0) enemy.EquipArmor();
            if (DeadWave.WeeklySurvival.Mode != 5 || index % 5 != 0 || PriorityTarget) return;
            PriorityTarget = enemy;
            RescueTime = 10;
            Guidance?.FieldMessage(GameText.Get("Eliminate the target in 10s for ammo"));
        }

        internal void MarkThreat(ZombieHandler enemy)
        {
            if (!enemy || PriorityTarget || FieldResult != null || GameManager.PlayMode != GamePlayMode.Story ||
                DayRules.SideMission(_currentLevel) == Threat.None) return;
            PriorityTarget = enemy;
            bool intercept = DayRules.SideMission(_currentLevel) == Threat.Intercept;
            if (DayRules.Timed(_currentLevel))
            {
                RescueTime = DayRules.Deadline(_currentLevel);
                DeadWave.PlayMetrics.Event(intercept ? "intercept_start" : "rescue_start", Mathf.CeilToInt(RescueTime));
                Guidance?.FieldMessage(intercept ? "Intercept  /  Headshot bypasses armor" : "Save the caller  /  Kill the marked zombie");
            }
            if (intercept || !DayRules.Timed(_currentLevel))
            {
                enemy.EquipArmor();
                if (!intercept) DeadWave.PlayMetrics.Event("brute_start", enemy.Plates);
            }
        }

        // A loss is resumable. Resolve an unfinished objective only when the attempt ends.
        void CloseThreat(bool won)
        {
            if (!PriorityTarget) return;
            if (DayRules.Timed(_currentLevel))
                DeadWave.PlayMetrics.Event(DayRules.SideMission(_currentLevel) == Threat.Intercept ? "intercept_abandoned" : "rescue_abandoned", Mathf.CeilToInt(RescueTime));
            else
                DeadWave.PlayMetrics.Event(won ? "brute_survived" : "brute_abandoned", PriorityTarget.Plates);
            PriorityTarget = null;
            RescueTime = 0;
        }

        void Update()
        {
            if (RescueTime <= 0 || !PriorityTarget) return;
            if ((_levelState == LevelState.SpawningEnemies || _levelState == LevelState.AllEnemiesSpawned)
                && GameUIManager.instance && GameUIManager.instance.stateMain == Core.GameState.State.Normal)
                AdvanceRescue(Time.deltaTime);
        }

        internal void AdvanceRescue(float seconds)
        {
            if (RescueTime <= 0) return;
            RescueTime = Mathf.Max(0, RescueTime - seconds);
            if (RescueTime > 0) return;
            PriorityTarget = null;
            if (DeadWave.WeeklySurvival.Playing)
            {
                Guidance?.FieldMessage(GameText.Get("SIGNAL LOST"));
                return;
            }
            bool intercept = DayRules.SideMission(_currentLevel) == Threat.Intercept;
            FieldResult = intercept ? "TARGET MISSED" : "SIGNAL LOST";
            DeadWave.PlayMetrics.Event(intercept ? "intercept_timeout" : "rescue_timeout");
            Guidance?.FieldMessage(GameText.Pair(FieldResult, "Clear the remaining zombies"));
        }

        public void HandlePlayerScore(int score, ZombieHandler enemy = null, bool head = false, string weapon = null)
        {
            if (_levelState == LevelState.Win || _levelState == LevelState.Lose) return;
            int mastery = 0;
            if (head)
            {
                Headshots++;
                BestChain = Mathf.Max(BestChain, ++headChain);
                mastery = GameManager.PlayerData.RecordHeadshot(weapon);
                DeadWave.PlayMetrics.Mastery(weapon, mastery);
            }
            else headChain = 0;
            bool weekly = DeadWave.WeeklySurvival.Playing;
            bool completed = enemy && enemy == PriorityTarget;
            if (completed && weekly)
            {
                PriorityTarget = null;
                RescueTime = 0;
                GameManager.PlayerHandler.IncreaseCurrentAmmo();
                Guidance?.FieldMessage(GameText.Get("RESCUED   /   +100 ROUNDS"));
                completed = false;
            }
            if (completed)
            {
                if (DayRules.Timed(_currentLevel))
                    DeadWave.PlayMetrics.Event(DayRules.SideMission(_currentLevel) == Threat.Intercept ? "intercept_down" : "rescue_saved", Mathf.CeilToInt(RescueTime));
                else DeadWave.PlayMetrics.Event("brute_down", FieldBonus);
                PriorityTarget = null;
                RescueTime = 0;
                FieldResult = DayRules.SideMission(_currentLevel) switch {
                    Threat.Rescue => "SURVIVOR SAFE",
                    Threat.Intercept => "INTERCEPTED",
                    _ => "BRUTE DOWN"
                };
                _levelCoins += DayRules.Bonus(_currentLevel); // Awarded only on campaign victory.
                score += FieldBonus;
            }
            if (weekly) score = DeadWave.WeeklySurvival.RecordKill(head,Time.time-startTime);
            _levelScore += score;
            _levelKilled++;
            if (completed) Guidance?.FieldMessage(GameText.Pair(FieldResult, GameText.Format("+{0} POINTS", FieldBonus)));
            Guidance?.ConfirmKill(score, headChain, mastery, weapon);
            if (_levelKilled == 1) DeadWave.PlayMetrics.Event("first_kill");
            OnScoreChanged?.Invoke(_levelScore, _levelKilled); // if need to update ui
            //MessageDispatcher.SendMessage("LevelManager", "OnScoreChanged", levelBinder.LevelScore, 0);
        }

        /**********************************************************************/
        #region Game UI Event Handler
        /*********************************************************************/

        public void OnMainMenu()
        {
            if (DeadWave.WeeklySurvival.Playing)
                DeadWave.WeeklySurvival.End(_levelKilled,Headshots,BestChain,Time.time-startTime);
            DeadWave.WeeklySurvival.Leave();
            CloseThreat(false);
            DeadWave.PlayMetrics.Leave();
            DualPistolTrial.SetForDay(false);
            //Debug.Log("[Level] [OnMainMenu]");
            LevelMessageListener?.Invoke(LevelMessage.StopSpawn);
        }

        public void OnRestartLevel()
        {
            CloseThreat(false);
            bool fast = _levelState == LevelState.Lose && GameManager.PlayMode == GamePlayMode.Story;
            DeadWave.PlayMetrics.Event("restart", _levelKilled);
            //Debug.Log("[Level] [OnRestartLevel]");
            LevelMessageListener?.Invoke(LevelMessage.StopSpawn);
            _playerHandler.Restart();
            BeginLevel(fast);
        }

        bool usedAdContinue;
        internal bool CanContinueWithAd => !usedAdContinue && !DeadWave.WeeklySurvival.Playing && GameManager.PlayMode == GamePlayMode.Survival
            && _levelState == LevelState.Lose;

        internal void ContinueWithAd()
        {
            if (!CanContinueWithAd) return;
            usedAdContinue = true;
            OnContinueLevel();
        }

        public void OnContinueLevel()
        {
            headChain = 0;
            DeadWave.PlayMetrics.Continue();
            Guidance.ResetAttempt();
            //Debug.Log("[Level] [OnContinueLevel] oldState: " + oldState);
            //Debug.Log("[Level] [OnContinueLevel] _agents.Count: " + _agents.Count);
            Vector3 position = _playerHandler.transform.position;

            int reaminCount = 5;
            if ((Holding || GameManager.PlayMode == GamePlayMode.Survival) && _agents.Count > reaminCount)
            {
                // Keep the marked brute alive across a continue, even after the swarm grows.
                if (PriorityTarget && _agents.Remove(PriorityTarget)) _agents.Insert(0, PriorityTarget);
                var temp = _agents.GetRange(reaminCount, _agents.Count - reaminCount);
                foreach (var agent in temp)
                {
                    agent.KillSelf();
                    _agents.Remove(agent);
                }
                _NumberOfEnemies = _agents.Count;
            }

            for (int i = _agents.Count - 1; i >= 0; i--)
            {
                Agent agent = _agents[i];
                float distance = Vector3.Distance(agent.gameObject.transform.position, position);
                if (distance < 5 || (!Holding && GameManager.PlayMode == GamePlayMode.Story))
                {
                    agent.Reset();
                }
            }
            //Debug.Log("[Level] [OnContinueLevel] _agents.Count: " + _agents.Count + ", _NumberOfEnemies: " + _NumberOfEnemies);
            _playerHandler.Restart();
            if (Holding || GameManager.PlayMode == GamePlayMode.Survival) _timeController.StartDay();
            LevelMessageListener?.Invoke(LevelMessage.Continue);
            ChangeLevelState(oldState);
        }

        public void OnNextLevel()
        {
            _levelState = LevelState.None;
            StartLevel();
        }

        #endregion

        #region State Handler

        void HandleIntroState()
        {
            //Debug.Log("[Level] [HandleIntroState]");
            if (FastRetry)
            {
                RoutineLevelStart();
            }
            else if (!_debug_quickStart)
            {
                string title = GameText.Format("Day {0}", _gameManager.CurrentLevel);
                string desc = DayRules.Objective(_currentLevel) switch
                {
                    Mission.Hold => GameText.Format("Hold out for {0}s", DayRules.HoldSeconds(_currentLevel)),
                    Mission.Rush => GameText.Format("Rush! Clear {0} zombies", DayRules.Target(_currentLevel)),
                    _ => GameText.Format("Clear {0} zombies", DayRules.Target(_currentLevel))
                };
                if (DualPistolTrial.Active)
                    desc = GameText.Pair("Dual Pistols trial", GameText.Format("Clear {0} zombies", DayRules.Target(_currentLevel)));
                if (DayRules.SideMission(_currentLevel) != Threat.None) desc = DayRules.Brief(_currentLevel);
                if (GameManager.PlayMode == GamePlayMode.Survival) {
                    title = DeadWave.WeeklySurvival.Playing ? "Weekly Survival" : "Survival!";
                    desc = DeadWave.WeeklySurvival.Playing ? DeadWave.WeeklySurvival.Brief : "Earn coins every 30s";
                }
                GameUIManager.ShowDialog(title, desc, RoutineLevelStart);
            } else {
                RoutineLevelStart();
            }
        }

        // state call this
        void HandleWinState()
        {
            //Debug.Log("[HandleWinState] gameManager.currentLevel: " + _gameManager.currentLevel);
            this.endTime = Time.time;
            _levelTime = this.endTime - this.startTime;
            if (_timeController) {
                _timeController.StopDay();
            }
            RoutineGameOver();
        }

        void HandleLoseState()
        {
            //Debug.Log("[HandleLoseState] gameManager.currentLevel: " + _gameManager.currentLevel);
            this.endTime = Time.time;
            _levelTime = this.endTime - this.startTime;
            if (_timeController) {
                _timeController.StopDay();
            }
            // continue 선택의 경우를 위해서 일단 pause 상태로
            LevelMessageListener?.Invoke(LevelMessage.Pause);
            RoutineGameOver();
        }

        #endregion

        void RoutineLevelStart()
        {
            //Debug.Log("[Level] [RoutineLevelStart]");
            if (_timeController && (Holding || GameManager.PlayMode == GamePlayMode.Survival)) {
                _timeController.StartDay();
            }
            this.startTime = Time.time;
            if (GameManager.PlayMode == GamePlayMode.Story)
            {
                spawnManager.SetSpawnCount(_currentLevel);
            }
            LevelMessageListener?.Invoke(LevelMessage.Start);
            DeadWave.PlayMetrics.Combat();
            Guidance.ShowMission();
        }

        void RoutineGameOver()
        {
            if (_levelState == LevelState.Win) CloseThreat(true);
            Guidance.EndAttempt(_levelState == LevelState.Win);
            DeadWave.PlayMetrics.End(_levelState == LevelState.Win, _levelKilled);
            if (GameManager.PlayMode == GamePlayMode.Survival)
            {
                DeadWave.WeeklySurvival.End(_levelKilled, Headshots, BestChain, _levelTime);
                GameManager.PlayerData.survivalDay = Mathf.Max(GameManager.PlayerData.survivalDay,
                    _timeController.currentDay + _timeController.currentTime);
                GameManager.PlayerData.survivalKilled = Mathf.Max(GameManager.PlayerData.survivalKilled, _levelKilled);
            }
            else
            {
                GameManager.PlayerData.storyDay = Mathf.Max(GameManager.PlayerData.storyDay, _timeController.currentDay);
                GameManager.PlayerData.storyKilled += _levelKilled - _creditedKills;
            }
            GameManager.PlayerData.score += _levelScore - _creditedScore;
            _creditedScore = _levelScore;
            _creditedKills = _levelKilled;
            if (_levelState == LevelState.Win && GameManager.PlayMode == GamePlayMode.Story)
            {
                _gameManager.SaveLevelData(_gameManager.CurrentLevel, _levelScore, _levelTime, _levelKilled);
                DBManager.IncreaseFunds("coins", _levelCoins);
                int bonus = _levelCoins - DayRules.StoryCoins(_currentLevel);
                if (bonus > 0) DeadWave.PlayMetrics.Event("field_bonus", bonus);
                LevelMessageListener?.Invoke(LevelMessage.Complete);
            }
            else
            {

                LevelMessageListener?.Invoke(LevelMessage.Failed); // GameUIManager.OnLevelStateChanged
            }
            GameManager.SavePlayerData();
        }


        //void RoutineLevelEnd()
        //{
        //    //Debug.Log("[Level] [RoutineLevelEnd]");
        //    EventLevelStateChanged?.Invoke(LevelMessage.End);
        //}

       
        public virtual void IncrementNumberOfEnemies(Agent agent)
        {
            NumberOfEnemies++;
            SetAgentByLevel(agent);
            _agents.Add(agent);
            //Debug.Log("IncrementNumberOfEnemies: " + NumberOfEnemies);
        }

        /// <summary>
        /// Decrements the number of enemies. Called on Agent death
        /// </summary>
        public virtual void DecrementNumberOfEnemies(Agent agent)
        {
            if (agent == PriorityTarget)
            {
                PriorityTarget = null;
                RescueTime = 0;
            }
            //HandleScore(agent.score);
            NumberOfEnemies--;

            _agents.Remove(agent);
            if (NumberOfEnemies < 0)
            {
                Debug.Log("[LEVEL] There should never be a negative number of enemies. Something broke!");
                NumberOfEnemies = 0;
            }
            //Debug.Log("[ai] DecrementNumberOfEnemies: " + NumberOfEnemies);
            if (_levelState == LevelState.AllEnemiesSpawned && NumberOfEnemies == 0) {
                StartCoroutine(WaitForWrapUp());
            }
        }

        IEnumerator WaitForWrapUp()
        {
            // 죽은 좀비들 에니메이션 등....
            yield return new WaitForSeconds(1.5f);
            if (_levelState == LevelState.AllEnemiesSpawned && NumberOfEnemies == 0)
                ChangeLevelState(LevelState.Win);
        }

        private void SetAgentByLevel(Agent agent)
        {
            bool survival = GameManager.PlayMode == GamePlayMode.Survival;
            int day = survival ? _timeController.currentDay : _currentLevel;
            agent.damage = DayRules.Damage(day, survival);
            agent.score = agent.damage;
            //Debug.Log("[ai] score: " + agent.score + ", damage: " + agent.damage + ", _currentLevel: " + _currentLevel);
        }

        protected virtual void ChangeLevelState(LevelState newState)
        {
            // If the state hasn't changed then return
            if (_levelState == newState) {
                return;
            }

            oldState = _levelState;
            _levelState = newState;
            //Debug.Log("[Level] ChangeLevelState: " + newState + ", old: " + oldState);
            switch (newState)
            {
                case LevelState.Intro:
                    HandleIntroState();
                    break;
                case LevelState.SpawningEnemies:
                    break;
                case LevelState.AllEnemiesSpawned:
                    // Win immediately if all enemies are already dead
                    //Debug.Log("[ChangeLevelState] NumberOfEnemies: " + NumberOfEnemies);
                    if (NumberOfEnemies == 0)
                    {
                        ChangeLevelState(LevelState.Win);
                    }
                    break;
                case LevelState.Win:
                    HandleWinState();
                    break;
                case LevelState.Lose:
                    HandleLoseState();
                    break;

            }
            //Debug.Log("levelState: " + LevelState);
        }

#if UNITY_EDITOR
        public void Test()
        {
            ChangeLevelState(LevelState.Win);
        }
#endif
    }
}
