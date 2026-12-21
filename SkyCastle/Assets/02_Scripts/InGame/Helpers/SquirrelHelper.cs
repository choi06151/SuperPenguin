using System;
using SkyCastle.Domain;
using UnityEngine;

namespace SkyCastle.InGame
{
    public sealed class SquirrelHelper : HelperBehaviour
    {
        [SerializeField] private GameObject[] _squirrels;
        [SerializeField] private int _levelsPerSquirrel = 3;

        private DropSpawner _spawner;

        public void Initialize(IStageStats stats, DropSpawner spawner)
        {
            Setup(stats, HelperIds.Squirrel);
            _spawner = spawner;
        }

        protected override void Act(int level, HelperDefinition definition) =>
            _spawner.Spawn(Math.Max(1, (int)(level * definition.Power)), false);

        protected override void OnFrame(int level, float timer)
        {
            for (var i = 0; i < _squirrels.Length; i++)
            {
                _squirrels[i].SetActive(level > i * _levelsPerSquirrel);
            }
        }
    }
}
