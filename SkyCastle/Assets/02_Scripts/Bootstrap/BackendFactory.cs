using SkyCastle.Infrastructure;
using SkyCastle.UseCases;

namespace SkyCastle.Bootstrap
{
    internal static class BackendFactory
    {
        private const string ServerUrl = "https://skycastle-api.onrender.com";

        public static Backend Online()
        {
            var saved = new SavedSession();
            var client = new ApiClient(ServerUrl, saved);
            return new Backend(new HttpAuthGateway(client, saved), new HttpCatalogRepository(client),
                new HttpPlayerRepository(client),
                new HttpLeaderboardRepository(client));
        }

        /// <summary>바로 시작 버튼이 쓰는 곳. 에디터에서 시험할 때마다 서버에 계정이 쌓이지 않게, 에디터에서는 서버 없이 시작한다.</summary>
        public static Backend Quick() => UnityEngine.Application.isEditor ? Offline() : Online();

        public static Backend Offline()
        {
            var offline = new OfflineGateway();
            var client = new ApiClient(ServerUrl);
            return new Backend(offline, OfflineCatalog(client), offline, OfflineLeaderboard(client, offline));
        }

        /// <summary>에디터에서는 배포 전의 기획 데이터를 저장소에서 바로 읽는다. 빌드에서는 늘 서버에서 받는다.</summary>
        private static ICatalogRepository OfflineCatalog(ApiClient client)
        {
#if UNITY_EDITOR
            if (LocalCatalogRepository.Exists)
            {
                return new LocalCatalogRepository();
            }
#endif
            return new HttpCatalogRepository(client);
        }

        /// <summary>에디터에서는 지어 둔 기록과 겨룬다. 빌드에서는 늘 서버의 실제 순위를 받는다.</summary>
        private static ILeaderboardRepository OfflineLeaderboard(ApiClient client, OfflineGateway offline)
        {
#if UNITY_EDITOR
            if (LocalLeaderboardRepository.Exists)
            {
                return new LocalLeaderboardRepository(offline);
            }
#endif
            return new HttpLeaderboardRepository(client);
        }
    }
}
