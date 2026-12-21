using SkyCastle.Domain;
using SkyCastle.UseCases;
using UnityEngine;

namespace SkyCastle.Bootstrap
{
    /// <summary>로그인 씬에서 게임 씬으로 넘기는 값.</summary>
    internal static class SessionContext
    {
        public static Backend Backend { get; private set; }
        public static GameState State { get; private set; }

        public static void Set(Backend backend, GameState state)
        {
            Backend = backend;
            State = state;
        }

        // 도메인 리로드를 꺼도 이전 플레이의 값이 남지 않게 한다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear() => Set(null, null);
    }
}
