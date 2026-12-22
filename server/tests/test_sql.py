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

        def save(version, money, intel, height=0):
            return call("select save_progress(%s,%s,%s,%s,%s,%s,%s)",
                        user, version, money, intel, height, json.dumps({}), json.dumps({}))

        user = uuid.uuid4()
        db.execute("insert into auth.users values (%s)", (user,))
        db.execute("select init_player(%s,'tester')", (user,))

        assert save(0, 5000, 6000, 900)["version"] == 1
        assert save(0, 5000, 6000)["error"] == "VERSION_CONFLICT"
        assert save(1, 5000, 10)["error"] == "INVALID_PROGRESS"          # 지능 감소
        assert save(1, 5000, 10**18)["error"] == "INVALID_PROGRESS"      # 과도한 증가
        assert save(1, 5000, 6000, 10**18)["error"] == "INVALID_PROGRESS"  # 높이 과도한 증가
        assert call("select best_height from player_state where user_id = %s", user) == 900  # 높이도 저장
        assert save(1, 5000, 6000, 10)["error"] == "INVALID_PROGRESS"    # 높이 감소

        bought = call("select enhance_talisman(%s,1)", user)
        assert (bought["success"], bought["talisman_level"], bought["money"]) == (True, 0, 4000)
        assert call("select enhance_talisman(%s,1)", user)["error"] == "VERSION_CONFLICT"

        ranking = call("select get_ranking(%s)", user)
        assert ranking["me"]["university"] == "빙하 평원" and len(ranking["top"]) == 1

        db.execute("update game_config set value='2000-01-01T00:00:00Z' where key='exam_at'")
        assert save(2, 4000, 7000, 900)["intel"] == 7000                       # 재수 모드: 저장은 됨
        assert call("select get_ranking(%s)", user)["me"]["intel"] == 6000  # 성적은 고정

        assert not call("select has_function_privilege('anon','save_progress(uuid,int,bigint,bigint,bigint,jsonb,jsonb)','execute')")
        # 07: 예전 격자 배치 키만 지우고 나머지는 남긴다
        keys = {"punch": 3, "part:4:2:boost_pad": 1, "part:s2:cheer_flag": 1, "part:s1:ice_ramp": 1, "ramp:0:ramp_flat": 1}
        db.execute("delete from upgrades where id in ('flap', 'ramp_loop', 'landing_bonus')")
        db.execute("update player_state set upgrades = %s where user_id = %s", (json.dumps(keys), user))
        for _ in range(2):
            db.execute((SQL / "07_track_parts.sql").read_text(encoding="utf-8"))
        del keys["part:4:2:boost_pad"], keys["part:s2:cheer_flag"]
        assert call("select upgrades from player_state where user_id = %s", user) == keys
        assert call("select string_agg(id, ',' order by id) from upgrades where starts_with(category, 'part_')") == "ice_ramp,spin_gate,spring"
        assert call("select count(*) from upgrades where id in ('flap', 'ramp_loop', 'landing_bonus', 'loop_bonus', 'loop_loss', 'spin_bonus')") == 6
        assert call("select name from upgrades where id = 'body'") == "밥 먹이기"
        assert call("select count(*) from upgrades where starts_with(category, 'sky_')") == 10
        assert call("select count(*) from upgrades where category = 'shape_piece' and cost_growth = 1.7") == 9
        print("SQL OK")
    server.cleanup()
