using System;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using SkyCastle.UseCases;
using UnityEngine;
using UnityEngine.Networking;

namespace SkyCastle.Infrastructure
{
    /// <summary>HTTP 전송, 토큰, 오류 변환. 서버 JSON의 snake_case를 여기서만 다룬다.</summary>
    public sealed class ApiClient
    {
        private const int TimeoutSeconds = 90; // 무료 서버가 깨어나는 시간 고려

        private static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            ContractResolver = new DefaultContractResolver { NamingStrategy = new SnakeCaseNamingStrategy() },
        };

        // 이 경로들만 로그인하기 전에 부른다
        private static readonly string[] OpenPaths = { "/auth/signup", "/auth/login", "/auth/quick", "/auth/refresh" };

        private readonly string _baseUrl;
        private readonly SavedSession _saved;
        private Tokens _tokens;

        /// <param name="saved">로그인을 이 기기에 남길 곳. null이면 남기지 않는다.</param>
        public ApiClient(string baseUrl, SavedSession saved = null)
        {
            _baseUrl = baseUrl;
            _saved = saved;
        }

        internal async Awaitable<T> AuthenticateAsync<T>(string path, object body) where T : Tokens
        {
            var tokens = await SendAsync<T>("POST", path, body);
            Adopt(tokens);
            return tokens;
        }

        /// <summary>남겨 둔 갱신 토큰으로 다시 들어간다. 토큰은 한 번 쓰면 새것으로 바뀐다.</summary>
        public async Awaitable ResumeAsync(string refreshToken) =>
            await AuthenticateAsync<Tokens>("/auth/refresh", new { refreshToken });

        internal void Adopt(Tokens tokens)
        {
            _tokens = tokens;
            _saved?.KeepToken(tokens.RefreshToken);
        }

        public Awaitable<T> GetAsync<T>(string path) => SendWithRefreshAsync<T>("GET", path, null);

        public Awaitable<T> PostAsync<T>(string path, object body) => SendWithRefreshAsync<T>("POST", path, body);

        public Awaitable<T> PutAsync<T>(string path, object body) => SendWithRefreshAsync<T>("PUT", path, body);

        private async Awaitable<T> SendWithRefreshAsync<T>(string method, string path, object body)
        {
            try
            {
                return await SendAsync<T>(method, path, body);
            }
            catch (ServiceException exception) when (exception.Code == "UNAUTHORIZED" && _tokens != null)
            {
                await ResumeAsync(_tokens.RefreshToken);
                return await SendAsync<T>(method, path, body);
            }
        }

        private async Awaitable<T> SendAsync<T>(string method, string path, object body)
        {
            using (var request = new UnityWebRequest(_baseUrl + path, method))
            {
                request.downloadHandler = new DownloadHandlerBuffer();
                request.timeout = TimeoutSeconds;
                if (body != null)
                {
                    var json = JsonConvert.SerializeObject(body, Settings);
                    request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                    request.SetRequestHeader("Content-Type", "application/json");
                }

                if (_tokens != null && Array.IndexOf(OpenPaths, path) < 0)
                {
                    request.SetRequestHeader("Authorization", "Bearer " + _tokens.AccessToken);
                }

                await request.SendWebRequest();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    return JsonConvert.DeserializeObject<T>(request.downloadHandler.text, Settings);
                }

                throw ToException(request);
            }
        }

        private static ServiceException ToException(UnityWebRequest request)
        {
            if (request.responseCode == 0)
            {
                return new ServiceException("NETWORK", "서버에 연결할 수 없습니다");
            }

            ErrorBody error = null;
            try
            {
                error = JsonConvert.DeserializeObject<ErrorBody>(request.downloadHandler.text, Settings);
            }
            catch (JsonException)
            {
                // 본문이 JSON이 아니면 기본 메시지를 쓴다.
            }

            return new ServiceException(error?.Code ?? "SERVER_ERROR", error?.Message ?? "서버 오류");
        }
    }
}
