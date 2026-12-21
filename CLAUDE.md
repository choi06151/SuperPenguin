# 스카이캐슬

3일 게임잼(2026-12-22~24, 마감 24일 15:00)용 인크리멘탈 게임. 나무를 쳐서 떨어진 물건이 학생 머리에 맞으면 지능, 땅에 떨어지면 돈.

기획·DB·API·작업 순서의 기준 문서는 `docs/세부계획서.md`. 구조나 API를 바꾸면 문서도 함께 고친다.

## 구성

- `SkyCastle/`: Unity 6000.3.22f1, URP 2D, 빌드 대상 Web
- `server/`: FastAPI (Render 배포), Supabase (Auth + Postgres)

## Unity 규칙

- 코드는 `SkyCastle/Assets/_Project/Scripts/` 아래에 둔다. 의존 방향은 InGame·OutGame → Domain → Data.
- Domain은 MonoBehaviour를 쓰지 않는다.
- 게임 코드는 `IGameBackend`로만 서버에 접근한다.
- 밸런스 수치는 코드에 상수로 넣지 않고 기획 데이터에서 읽는다.
- WebGL: `Task.Run`, `System.Threading` 금지. 비동기는 `Awaitable`.
- 반복 생성 오브젝트는 `ObjectPool`을 쓴다.
- private 필드는 `_camelCase`, 인스펙터 노출은 `[SerializeField] private`.
- `.meta` 파일을 직접 만들거나 고치지 않는다.
- 코드 수정 후 Unity 컴파일 오류를 확인한다.

## 서버 규칙

- 비밀 키는 `server/.env`와 Render 환경 변수에만 둔다. 클라이언트와 git에 넣지 않는다.
- 돈 차감, 확률 판정, 마감 검사는 서버에서 한다. 시각은 서버 시간 기준.
- 차감과 저장이 함께 일어나는 처리는 DB 함수 하나로 묶는다.
- 모든 테이블에 RLS를 켠다.

## 기록

설계 결정과 문제 해결 과정은 `docs/devlog.md`에 날짜별로 남긴다 (문제, 원인, 선택한 방법과 이유, 검증 방법). 포트폴리오와 면접 자료로 쓴다.
