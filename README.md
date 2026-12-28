# 슈퍼 펭귄

펭귄이 워터 슬라이드를 타고 날아간 거리만큼 돈을 벌고, 그 돈으로 슬라이드와 펭귄을 키우는 2D 인크리멘탈 게임입니다. 북극 해안에서 시작해 은하 너머까지 날아가며 실시간 순위 1등, 슈퍼 펭귄 자리를 겨룹니다.

![게임 화면](docs/images/hero.png)

| 비행 | 점프대 만들기 |
| :---: | :---: |
| <img src="docs/images/flight.gif" width="300" alt="비행 화면"> | <img src="docs/images/ramp.gif" width="300" alt="점프대 만들기 화면"> |

## 게임 진행

1. 발사를 누르면 펀치 기계가 펭귄을 쳐서 슬라이드로 밀어냅니다.
2. 나는 동안 화면을 누르면 날갯짓을 합니다. 할수록 지쳐서 힘이 약해집니다.
3. 착지하면 거리와 높이에 따라 돈을 받습니다.
4. 펀치, 날개, 제트 팩 등을 강화하고 점프대 조각과 파츠를 붙여 더 멀리 날아갑니다.
5. 순위표에서 다른 펭귄의 마을로 놀러 가 그 펭귄의 슬라이드를 구경합니다.

![다른 펭귄 마을 놀러 가기](docs/images/visit.gif)

## 기술

| 구분 | 사용한 것 |
| --- | --- |
| 클라이언트 | Unity 6000.3.22f1, URP 2D, C#, WebGL |
| 서버 | Python, FastAPI, Render |
| 데이터베이스·인증 | Supabase (Postgres, Auth) |

## 구조

```text
Unity WebGL  →  FastAPI (Render)  →  Supabase
```

클라이언트 코드는 여섯 어셈블리로 나누고, asmdef로 의존 방향을 컴파일할 때 검사합니다.

| 어셈블리 | 역할 | 참조하는 어셈블리 |
| --- | --- | --- |
| Domain | 게임 규칙과 계산. UnityEngine을 쓰지 않음 | 없음 |
| Application | 로그인, 저장 등 기능의 흐름과 포트 인터페이스 | Domain |
| Infrastructure | 서버 통신 | Domain, Application |
| Presentation | 화면(UI) | Domain, Application |
| InGame | 슬라이드, 비행, 연출 | Domain |
| Bootstrap | 객체를 만들고 연결 | 모두 |

InGame은 Domain의 인터페이스로만 게임 상태를 읽습니다. 그래서 놀러 가기는 다른 유저의 데이터로 같은 규칙을 하나 더 만들어, 무대 코드를 그대로 다시 씁니다.

밸런스 수치는 코드가 아니라 `server/sql/csv`의 기획 데이터에 있습니다.

## 폴더

```text
SkyCastle/    Unity 프로젝트 (개발 초기 이름을 그대로 사용)
server/       FastAPI 서버, SQL, 테스트
docs/         세부계획서, 개발 기록, 그림·소리 생성 스크립트
```

## 실행

### 클라이언트

1. Unity 6000.3.22f1로 `SkyCastle` 폴더를 엽니다.
2. `Assets/01_Scenes/Game.unity`를 실행합니다. 에디터에서는 서버 없이 플레이할 수 있고, 이때는 저장되지 않습니다.

### 서버

Supabase 프로젝트를 만들고 `server/sql`의 SQL을 번호 순서대로 실행한 뒤, `server/.env.example`을 `server/.env`로 복사해 값을 채웁니다.

```bash
cd server
pip install -r requirements.txt
uvicorn app.main:app --reload
```

### 서버 테스트

[uv](https://docs.astral.sh/uv/)가 필요합니다. Supabase 없이 실행됩니다.

```bash
cd server
uv run --with-requirements requirements.txt python tests/test_api.py
uv run --with-requirements requirements.txt python tests/test_auth.py
uv run --python 3.12 --with pgserver --with "psycopg[binary]" python tests/test_sql.py
```

## 문서

- [세부계획서](docs/세부계획서.md): 게임 규칙, DB, API, 코드 구조
- [개발 기록](docs/devlog.md): 문제, 원인, 선택한 방법과 이유, 검증

## 외부 자료

- 배경음악: Cyberwave Orchestra
- 효과음 일부(`sfx_*.ogg`): [ElevenLabs](https://elevenlabs.io)로 생성
- 글꼴: [Jua](SkyCastle/Assets/05_Fonts/Jua-OFL.txt) (SIL Open Font License 1.1)
- 펭귄 그림은 Nine Pines Animation의 펭귄 에셋을 참고해 새로 그렸습니다. 원본 에셋은 저장소에 없습니다.

배경음악과 효과음은 이 저장소에서 가져가 다시 쓸 수 없습니다. 각 출처의 이용 조건을 따릅니다.
