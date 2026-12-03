using System.Collections.Generic;
using UnityEngine;

namespace ChickenShooter
{
    public sealed class ActorPool : MonoBehaviour
    {
        [SerializeField] private Transform poolRoot;
        [SerializeField] private Actor[] registeredPrefabs;
        [SerializeField, Min(0)] private int prewarmPerPrefab = 6;
        readonly Dictionary<Actor, Stack<Actor>> available = new();
        readonly List<Actor> active = new();
        public IReadOnlyList<Actor> Active => active;

        public void Initialize()
        {
            foreach (Actor prefab in registeredPrefabs)
            {
                if (!prefab || available.ContainsKey(prefab)) continue;
                available.Add(prefab, new Stack<Actor>());
                for (int i = 0; i < prewarmPerPrefab; i++) available[prefab].Push(Create(prefab));
            }
        }

        Actor Create(Actor prefab)
        {
            var actor = Instantiate(prefab, poolRoot);
            actor.gameObject.SetActive(false);
            return actor;
        }

        public Actor Rent(Actor prefab, StageDirector stage, Vector2 position, Vector2 velocity, int hp, int damage = 1)
        {
            if (!available.TryGetValue(prefab, out var stack))
                throw new System.InvalidOperationException("Unregistered prefab: " + prefab.name);
            Actor actor = stack.Count == 0 ? Create(prefab) : stack.Pop();
            actor.Prepare(this, stage, prefab, position, velocity, hp, damage);
            active.Add(actor);
            actor.gameObject.SetActive(true);
            return actor;
        }

        public void Return(Actor actor)
        {
            if (!actor.Live) return;
            actor.MarkReturned();
            active.Remove(actor);
            actor.gameObject.SetActive(false);
            available[actor.Template].Push(actor);
        }

        public void Clear()
        {
            for (int i = active.Count - 1; i >= 0; i--) Return(active[i]);
        }
    }
}
