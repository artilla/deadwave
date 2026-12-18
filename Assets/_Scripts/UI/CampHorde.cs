using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace DeadWave
{
    // The camp uses animation only. No combat AI, audio events or root travel.
    internal sealed class CampHorde : MonoBehaviour
    {
        // Same order as MainMenuManager.gestures in ARMainMenu.
        enum Move { Scream, Attack, Punch, Bite, Headbutt, Roar, Swipe, Pound, Stagger, Flinch, Snarl, LookLeft, LookRight }

        // Different repertoires keep the flanks watchful while the lead actor threatens the player.
        static readonly Move[][] Parts =
        {
            new[] { Move.Swipe, Move.Punch, Move.Stagger, Move.LookLeft, Move.Attack },
            new[] { Move.LookRight, Move.LookLeft, Move.Snarl, Move.Bite, Move.Flinch },
            new[] { Move.Headbutt, Move.Pound, Move.Bite, Move.Scream, Move.Stagger },
            new[] { Move.Scream, Move.Attack, Move.Roar, Move.Headbutt, Move.Punch },
            new[] { Move.Pound, Move.Flinch, Move.Swipe, Move.LookLeft, Move.Punch },
            new[] { Move.Stagger, Move.Bite, Move.LookRight, Move.Snarl, Move.Headbutt },
            new[] { Move.Snarl, Move.LookRight, Move.Attack, Move.Roar, Move.Swipe }
        };

        sealed class Actor
        {
            public AnimationMixerPlayable mixer;
            public AnimationClipPlayable gesture;
            public float next, duration;
            public int slot;
            public Move[] moves;
        }

        PlayableGraph graph;
        Actor[] actors;
        AnimationClip[] gestures;
        readonly System.Random random = new System.Random();
        float gap;
        int performing;

        internal void Populate(GameObject[] cast, AnimationClip[] idles, AnimationClip[] actions)
        {
            gestures = actions;
            graph = PlayableGraph.Create("AR camp");
            actors = new Actor[cast.Length];
            int opening = random.Next(3);
            for (int i = 0; i < cast.Length; ++i)
            {
                int lane = i - cast.Length / 2;
                var model = Instantiate(cast[i], transform, false);
                // The center lane is deeper so the lead zombie has space to lunge behind the pair.
                float setback = lane == 0 ? 3.45f : 2.28f + (i % 2) * .82f;
                model.transform.localPosition = new Vector3(lane * 1.34f, 0, MenuCamp.BarricadeZ + setback);
                model.transform.localRotation = Quaternion.Euler(0, 180 + lane * 6, 0);
                model.transform.localScale = Vector3.one * (lane == 0 ? 1.66f : 1.33f + (i % 3) * .05f);
                var animator = model.GetComponent<Animator>();
                animator.runtimeAnimatorController = null;
                animator.applyRootMotion = false;
                animator.fireEvents = false;
                animator.enabled = true;
                model.SetActive(true);
                var mixer = AnimationMixerPlayable.Create(graph, 2);
                var output = AnimationPlayableOutput.Create(graph, model.name, animator);
                output.SetSourcePlayable(mixer);
                var clip = idles[i % idles.Length];
                var idle = AnimationClipPlayable.Create(graph, clip);
                idle.SetTime(random.NextDouble() * clip.length);
                idle.SetSpeed(.82 + random.NextDouble() * .32);
                mixer.ConnectInput(0, idle, 0, 1);
                // Each column gives the seven actors a different opening move.
                var moves = (Move[])Parts[i % Parts.Length].Clone();
                (moves[0], moves[opening]) = (moves[opening], moves[0]);
                actors[i] = new Actor
                {
                    mixer = mixer, moves = moves,
                    next = .22f + ((i + 4) * 3 % 7) * .69f + .18f * (float)random.NextDouble()
                };
            }
            graph.Play();
        }

        void Begin(Actor actor)
        {
            // Shuffle the remaining moves without repeating at the boundary between rounds.
            var moves = actor.moves;
            if (actor.slot == moves.Length)
            {
                actor.slot = 0;
                int first = random.Next(moves.Length - 1);
                (moves[0], moves[first]) = (moves[first], moves[0]);
            }
            int slot = actor.slot++;
            if (slot > 0)
            {
                int pick = random.Next(slot, moves.Length);
                (moves[slot], moves[pick]) = (moves[pick], moves[slot]);
            }
            var clip = gestures[(int)moves[slot]];
            actor.gesture = AnimationClipPlayable.Create(graph, clip);
            actor.gesture.SetSpeed(.9 + .25 * random.NextDouble());
            actor.duration = clip.length;
            actor.mixer.ConnectInput(1, actor.gesture, 0, 0);
            performing++;
            gap = .52f + .36f * (float)random.NextDouble();
        }

        void Update()
        {
            gap -= Time.deltaTime;
            Actor waiting = null;
            foreach (var actor in actors)
            {
                if (!actor.gesture.IsValid())
                {
                    actor.next -= Time.deltaTime;
                    if (actor.next <= 0 && (waiting == null || actor.next < waiting.next))
                        waiting = actor;
                    continue;
                }
                float t = (float)actor.gesture.GetTime();
                float mix = Mathf.SmoothStep(0, 1, Mathf.Min(t, actor.duration - t) / .34f);
                actor.mixer.SetInputWeight(0, 1 - mix);
                actor.mixer.SetInputWeight(1, mix);
                if (t < actor.duration) continue;
                actor.mixer.DisconnectInput(1);
                graph.DestroyPlayable(actor.gesture);
                performing--;
                actor.next = 1.6f + 3.7f * (float)random.NextDouble();
            }
            if (waiting != null && gap <= 0 && performing < 3) Begin(waiting);
        }

        void OnDisable() { if (graph.IsValid()) graph.Stop(); }
        void OnEnable() { if (graph.IsValid()) graph.Play(); }
        void OnDestroy() { if (graph.IsValid()) graph.Destroy(); }
    }
}
