using System;
using UnityEngine;

namespace SkyCastle.Presentation
{
    /// <summary>내 돈과 최고 거리 칸.</summary>
    public interface IWalletView
    {
        void Show(string money, string best);

        /// <summary>돈이 from에서 to까지 올라가는 연출. 끝날 때까지 기다린다.</summary>
        Awaitable CountAsync(double from, double to, string best, Func<double, string> format);
    }
}
