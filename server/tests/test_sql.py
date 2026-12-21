"""01_schema.sql, 02_seed.sql을 로컬 Postgres에서 검증한다.
실행: uv run --with pgserver --with psycopg[binary] python tests/test_sql.py
"""
import json
import tempfile
import uuid
from pathlib import Path

import pgserver
import psycopg

SQL = Path(__file__).parent.parent / "sql"

with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as directory:
    server = pgserver.get_server(directory, cleanup_mode="stop")
    with psycopg.connect(server.get_uri(), autocommit=True) as db:
        # Supabase에 있는 역할과 auth.users 흉내
        db.execute("create role anon; create role authenticated; create role service_role;"
                   "create schema auth; create table auth.users(id uuid primary key);")
        for name in ("01_schema.sql", "02_seed.sql"):
            db.execute((SQL / name).read_text(encoding="utf-8"))

        def call(query, *args):
            return db.execute(query, args).fetchone()[0]

        def save(version, money, intel):
            return call("select save_progress(%s,%s,%s,%s,%s,%s)",
                        user, version, money, intel, json.dumps({}), json.dumps({}))

        user = uuid.uuid4()
        db.execute("insert into auth.users values (%s)", (user,))
        db.execute("select init_player(%s,'tester')", (user,))

        assert save(0, 5000, 6000)["version"] == 1
        assert save(0, 5000, 6000)["error"] == "VERSION_CONFLICT"
        assert save(1, 5000, 10)["error"] == "INVALID_PROGRESS"          # 지능 감소
        assert save(1, 5000, 10**18)["error"] == "INVALID_PROGRESS"      # 과도한 증가

        bought = call("select enhance_talisman(%s,1)", user)
        assert (bought["success"], bought["talisman_level"], bought["money"]) == (True, 0, 4000)
        assert call("select enhance_talisman(%s,1)", user)["error"] == "VERSION_CONFLICT"

        ranking = call("select get_ranking(%s)", user)
        assert ranking["me"]["university"] == "구름 위" and len(ranking["top"]) == 1

        db.execute("update game_config set value='2000-01-01T00:00:00Z' where key='exam_at'")
        assert save(2, 4000, 7000)["intel"] == 7000                       # 재수 모드: 저장은 됨
        assert call("select get_ranking(%s)", user)["me"]["intel"] == 6000  # 성적은 고정

        assert not call("select has_function_privilege('anon','save_progress(uuid,int,bigint,bigint,jsonb,jsonb)','execute')")
        print("SQL OK")
    server.cleanup()
