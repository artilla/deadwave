using System.Collections;
using ARZombieShooter;
using UnityEngine;
using DarkTonic.PoolBoss;

namespace ARFPS {
    
    [System.Serializable]
    public class SwarmInstruction
    {
        public int count = 5;
        public GameObject prefab;
        public ZombieCollection zombieCollection;
    }

    public class SwarmSpawner : Spawner
    {
        public int delayToStart         = 3;
        public int delayToSpawn         = 3;
        public int maxSpawn             = 10;
        public int minSpawn             = 3;
        public SwarmInstruction         swarmInstruction;
        public GameObject               target;

        private bool                    _stopSpawn = true;
        
        public override void StartSpawn()
        {
            base.StartSpawn();
            _stopSpawn  = false;
            isPaused    = false;
            StartCoroutine(StartSwarm());
        }

        public override void StopSpawn()
        {
            isPaused = false;
            _stopSpawn = true;
            StopAllCoroutines();
        }

        public override void SetSpawnCount(int count, int delay)
        {
            swarmInstruction.count = count;
            if( delay > 0 )
            {
                delayToSpawn = delay;
            }
        }

        internal static Camera PlayerCamera()
        {
            // LevelAR also tags the background AR camera MainCamera. Use the weapon's view.
            var player = GameManager.instanceExists ? GameManager.Player : null;
            var shooter = player ? player.GetComponentInChildren<raycastfire>() : null;
            return shooter ? shooter.GetComponent<Camera>() : null;
        }

        const float ChestHeight = 1.2f;

        internal static Vector3 OpeningPosition(Camera view, int index, float floorY)
        {
            // Ease the player into aiming left and right. Viewport fractions adapt to aspect ratio.
            float offset = index <= 2 ? 0.16f : 0.25f;
            float x = index == 0 ? 0.5f : 0.5f + (index % 2 == 1 ? -offset : offset);
            Vector3 direction = view.ViewportPointToRay(new Vector3(x, 0.5f, 0)).direction;
            Vector3 horizontal = Vector3.ProjectOnPlane(direction, Vector3.up);
            if (horizontal.sqrMagnitude < 0.0001f)
                horizontal = Vector3.Cross(view.transform.right, Vector3.up);

            // Aim at chest height while keeping feet on the authored spawn plane.
            // Steep device tilts must never put the zombie within melee range or in the air.
            Vector3 eye = view.transform.position;
            // Give the fourth contact less travel time. The final contact changes sides
            // and uses the collection's non-repeating model selection.
            float distance = index == 3 ? 5f : 7f;
            float chestDelta = floorY + ChestHeight - eye.y;
            if (Mathf.Abs(direction.y) > 0.01f && direction.y * chestDelta > 0)
                distance = Mathf.Clamp(chestDelta * horizontal.magnitude / direction.y, 4f, index == 3 ? 5f : 8f);
            Vector3 position = eye + horizontal.normalized * distance;
            position.y = floorY;
            return position;
        }

        IEnumerator WaitForOpeningWave(float interval, int day)
        {
            // Follow actual kills rather than sampling the enemy count only at spawn time.
            // Day 1 is a duel. On Days 2–3 allow one survivor before the next solo or pair.
            int limit = day == 1 ? 1 : 2;
            while (interval > 0 || LevelManager.instance.NumberOfEnemies >= limit)
            {
                yield return null;
                if (isPaused || Time.timeScale == 0) continue;
                if (LevelManager.instance.NumberOfEnemies == 0)
                {
                    yield return new WaitForSeconds(Mathf.Clamp(interval, 0.6f, 1.25f));
                    yield break;
                }
                interval -= Time.deltaTime;
            }
        }

        IEnumerator StartSwarm()
        {
            int day = LevelManager.TimeController.currentDay;
            bool opening = day >= 1 && day <= 3;
            yield return new WaitForSeconds(LevelManager.instance.FastRetry ? 0.5f : opening ? 1f : delayToStart);
            int markedSpawn = GameManager.PlayMode == GamePlayMode.Story ? DayRules.MarkedSpawn(day) : -1;
            Camera view = opening || markedSpawn >= 0 || LevelManager.instance.FastRetry ? PlayerCamera() : null;
            Vector3 secondInPair = default;
            bool hold = DayRules.Objective(day) == Mission.Hold;
            int pack = DayRules.Pack(day);
            for (int i = 0; (hold || i < swarmInstruction.count) && !_stopSpawn;)
            {
                if( !isPaused && LevelManager.instance.NumberOfEnemies < maxSpawn)
                {
                    GameObject prefab = swarmInstruction.prefab ? swarmInstruction.prefab : swarmInstruction.zombieCollection.GetRandom();
                    Vector3 position = GetSpawnPosition();
                    bool marked = i == markedSpawn;
                    bool first = i == 0 && (opening || LevelManager.instance.FastRetry);
                    if (view && (first || marked || day == 1))
                    {
                        position = OpeningPosition(view, i, position.y);
                        // Allow a brief adjustment if the phone is still pointed at the floor.
                        float alignUntil = Time.time + 1.5f;
                        while (i == 0 && Time.time < alignUntil)
                        {
                            var chest = view.WorldToViewportPoint(position + Vector3.up * ChestHeight);
                            if (chest.z > 0 && chest.x >= 0.1f && chest.x <= 0.9f
                                && chest.y >= 0.1f && chest.y <= 0.9f) break;
                            LevelManager.instance.Guidance.AimLevel();
                            yield return new WaitForSeconds(0.1f);
                            position = OpeningPosition(view, i, position.y);
                        }
                        if (isPaused) continue;
                        if (day == 3)
                        {
                            // The first two enemies should be close enough for one grenade.
                            var side = Vector3.ProjectOnPlane(view.transform.right, Vector3.up).normalized;
                            secondInPair = position - side * 1.35f;
                        }
                    }
                    else if (view && day == 3 && i == 1) position = secondInPair;
                    var rotation = (first || marked) && view
                        ? Quaternion.LookRotation(Vector3.ProjectOnPlane(view.transform.position - position, Vector3.up))
                        : GetRandomRotation(position);
                    Transform go = PoolBoss.SpawnOutsidePool(prefab.transform, position, rotation);
                    if (go)
                    {
                        var agent = go.GetComponent<Agent>(); // poolable.GetComponent<Agent>();
                        if (first || marked) go.GetComponent<DeadWave.AIStateMachine>()?.StartStanding();
                        agent.Initialize();
                        if (marked && agent is ZombieHandler zombie) LevelManager.instance.MarkThreat(zombie);
                        i++;
                        if (i == 1)
                        {
                            DeadWave.PlayMetrics.FirstSpawn(go);
                            if (day == 1 && GameManager.PlayMode == GamePlayMode.Story)
                                LevelManager.instance.Guidance?.GuideFirstTarget(view, go, ChestHeight);
                        }
                    }
                    if (!hold && i == swarmInstruction.count) break;
                    float interval = day > 3 && LevelManager.instance.NumberOfEnemies < minSpawn
                        ? Mathf.Min(2, delayToSpawn) : delayToSpawn;
                    if (pack > 1) interval = i % pack == 0 ? interval * 1.5f : 0.55f;
                    if (opening && i % pack == 0) yield return WaitForOpeningWave(interval, day);
                    else yield return new WaitForSeconds(interval);
                }
                else yield return new WaitForSeconds(0.5f);
            }
            if ( !_stopSpawn ) {
                EndSpawn();
            }
        }
    }    
}

