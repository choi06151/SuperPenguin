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

        /// <summary>방금 바로 시작으로 이름을 지어 받았다. 이름과 바꾸는 곳을 알려 준다.</summary>
        public static bool IsNamedForMe { get; private set; }

        /// <summary>로그인 화면의 배경음악이 멈춘 자리(초). 게임 화면에서 이어 튼다.</summary>
        public static float MusicTime { get; private set; }

        public static void Set(Backend backend, GameState state, bool isNamedForMe, float musicTime)
        {
            MusicTime = musicTime;
            IsNamedForMe = isNamedForMe;
            Backend = backend;
            State = state;
        }

        // 도메인 리로드를 꺼도 이전 플레이의 값이 남지 않게 한다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear() => Set(null, null, false, 0);
    }
}
