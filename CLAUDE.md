# 슈퍼 펭귄

3일 게임잼(2026-12-22~24, 마감 24일 15:00)용 2D 인크리멘탈 게임. 펭귄이 워터 슬라이드를 타고 날아간 거리만큼 돈을 벌어 슬라이드와 펭귄을 강화한다. 목표는 은하계 탈출. (폴더·저장소 이름은 SkyCastle 그대로)

기획·DB·API·작업 순서의 기준 문서는 `docs/세부계획서.md`. 구조나 API를 바꾸면 문서도 함께 고친다.

## 구성

- `SkyCastle/`: Unity 6000.3.22f1, URP 2D, 빌드 대상 Web
- `server/`: FastAPI (Render 배포), Supabase (Auth + Postgres)
- 배포 주소: https://skycastle-api.onrender.com (main에 푸시하면 자동 배포)

## Unity 규칙

- 코드는 `SkyCastle/Assets/02_Scripts/` 아래에 둔다. 구조는 `docs/세부계획서.md` 5장.
- OutGame은 도메인 기반(Domain ← Application ← Infrastructure·Presentation), InGame은 컴포넌트 기반.
- InGame은 Domain에 정의한 인터페이스로만 게임 상태를 읽고 바꾼다.
- Domain은 UnityEngine을 참조하지 않는다. 구체 타입 생성은 Bootstrap에서 한다.
- MS C# 컨벤션: 파일당 타입 하나, 접근 제한자 명시, private 필드 `_camelCase`, 비동기 메서드는 `Async` 접미사, 중괄호 생략 금지.
- 서버 접근은 Application의 포트 인터페이스로만 한다.
- 밸런스 수치는 코드에 상수로 넣지 않고 기획 데이터에서 읽는다.
- WebGL: `Task.Run`, `System.Threading` 금지. 비동기는 `Awaitable`.
- 반복 생성 오브젝트는 `ObjectPool`을 쓴다.
- UI와 무대 오브젝트는 코드로 만들지 않는다. 씬·프리팹에 배치하고 `[SerializeField]`로 연결한다. 사용자가 조정한 씬을 덮어쓰지 않는다.
- 화면은 세로 1080×1920 기준이다. 그림은 낙서풍(순검정 손그림 선 + 평면색)으로 통일한다. 펭귄은 Nine Pines 에셋, 나머지는 `docs/draw_art.py`로 만든다.
- `.meta` 파일을 직접 만들거나 고치지 않는다. 파일을 옮길 때는 `.meta`와 함께 옮긴다.
- 코드 수정 후 Unity 컴파일 오류를 확인한다.

## 서버 규칙

- 비밀 키는 `server/.env`와 Render 환경 변수에만 둔다. 클라이언트와 git에 넣지 않는다.
- 돈 차감, 확률 판정, 마감 검사는 서버에서 한다. 시각은 서버 시간 기준.
- 차감과 저장이 함께 일어나는 처리는 DB 함수 하나로 묶는다.
- 모든 테이블에 RLS를 켠다.

## 기록

설계 결정과 문제 해결 과정은 `docs/devlog.md`에 날짜별로 남긴다 (문제, 원인, 선택한 방법과 이유, 검증 방법). 포트폴리오와 면접 자료로 쓴다.
