using SkyCastle.Infrastructure;
using SkyCastle.UseCases;

namespace SkyCastle.Bootstrap
{
    internal static class BackendFactory
    {
        private const string ServerUrl = "https://skycastle-api.onrender.com";

        public static Backend Online()
        {
            var client = new ApiClient(ServerUrl);
            return new Backend(new HttpAuthGateway(client), new HttpCatalogRepository(client),
                new HttpPlayerRepository(client), new HttpTalismanGateway(client),
                new HttpLeaderboardRepository(client));
        }

        public static Backend Offline()
        {
            var offline = new OfflineGateway();
            var catalog = new HttpCatalogRepository(new ApiClient(ServerUrl));
            return new Backend(offline, catalog, offline, offline, offline);
        }
    }
}
