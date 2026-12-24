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

        def columns():
            return db.execute("select table_name, column_name, data_type from information_schema.columns "
                              "where table_schema = 'public' order by 1, 2").fetchall()

        def zones():
            return db.execute("select * from universities order by id").fetchall()

        def call(query, *args):
            return db.execute(query, args).fetchone()[0]

        def save(version, money, intel, height=0):
            result = call("select save_progress(%s,%s,%s,%s,%s,%s,%s)",
                          user, version, money, intel, height, json.dumps({}), json.dumps({}))
            return {key: float(value) if key == "intel" else value for key, value in result.items()}  # jsonb는 큰 수를 정수로 적는다

        def upgrades():
            return db.execute("select * from upgrades order by id").fetchall()

        seeded = upgrades(), zones(), columns()
        user = uuid.uuid4()
        db.execute("insert into auth.users values (%s)", (user,))
        db.execute("select init_player(%s,'tester')", (user,))

        SEED = 100000  # 새 펭귄은 시드머니를 갖고 시작한다
        assert call("select money from player_state where user_id = %s", user) == SEED
        assert save(0, 5000, 6000, 900)["version"] == 1
        assert save(0, 5000, 6000)["error"] == "VERSION_CONFLICT"
        assert save(1, 5000, 10)["error"] == "INVALID_PROGRESS"          # 지능 감소
        assert save(1, 5000, 1e40)["error"] == "INVALID_PROGRESS"        # 시작하자마자 말이 안 되는 기록
        assert save(1, 5000, 6000, 1e40)["error"] == "INVALID_PROGRESS"  # 높이도
        assert save(1, 1e60, 6000, 900)["error"] == "INVALID_PROGRESS"   # 돈도
        assert call("select best_height from player_state where user_id = %s", user) == 900  # 높이도 저장
        assert save(1, 5000, 6000, 10)["error"] == "INVALID_PROGRESS"    # 높이 감소

        bought = call("select enhance_talisman(%s,1)", user)
        assert (bought["success"], bought["talisman_level"], bought["money"]) == (True, 0, 4000)
        assert call("select enhance_talisman(%s,1)", user)["error"] == "VERSION_CONFLICT"

        # 순위: 거리와 높이를 따로 매기고, 동점이면 먼저 세운 사람이 앞서며, 한 번도 안 난 사람은 빠진다
        others = {}
        for name in ("rival", "copycat", "newbie"):
            others[name] = uuid.uuid4()
            db.execute("insert into auth.users values (%s)", (others[name],))
            db.execute("select init_player(%s,%s)", (others[name], name))

        def save_as(name, version, intel, height):
            return call("select save_progress(%s,%s,0,%s,%s,'{}','{}')", others[name], version, intel, height)

        save_as("rival", 0, 1e18, 10)
        save_as("copycat", 0, 6000, 5000)
        board = call("select get_ranking(%s)", user)
        assert [(x["nickname"], x["rank"]) for x in board["distance"]] == [("rival", 1), ("tester", 2), ("copycat", 3)]
        assert "height" not in board  # 순위는 거리 하나로만 매긴다
        assert (board["me"]["nickname"], board["me"]["rank"], board["total"]) == ("tester", 2, 3)
        assert "user_id" not in json.dumps(board)
        assert call("select get_ranking(null)")["me"] is None
        # 오래 한 사람은 정수 범위를 한참 넘는 기록도 저장되고 1등이 된다
        db.execute("update player_state set started_at = now() - interval '30 minutes' where user_id = %s", (user,))
        assert save(2, 6.6e147, 1.4e131, 1.4e105)["intel"] == 1.4e131
        assert call("select get_ranking(%s)", user)["me"]["rank"] == 1
        assert call("select (enhance_talisman(%s,3))->>'version'", user) == "4"  # 돈 형이 바뀌어도 부적은 그대로 된다

        SAVE = "save_progress(uuid,int,double precision,double precision,double precision,jsonb,jsonb)"
        assert not call("select has_function_privilege('anon',%s,'execute')", SAVE)
        assert not call("select has_function_privilege('anon','get_ranking(uuid)','execute')")
        # 07: 예전 격자 배치 키만 지우고 나머지는 남긴다
        keys = {"punch": 3, "part:4:2:boost_pad": 1, "part:s2:cheer_flag": 1, "part:s1:ice_ramp": 1, "ramp:0:ramp_flat": 1}
        db.execute("delete from upgrades where id in ('flap', 'ramp_loop', 'landing_bonus',"
                   " 'ramp_drop', 'tunnel', 'cannon', 'ramp_late_from', 'ramp_late_growth', 'drop_power', 'drop_depth', 'drop_depth_max', 'climb_loss', 'gap_bonus', 'ramp_drag',"
                   " 'ramp_hump', 'ramp_bowl', 'ramp_cliff', 'ramp_bigloop', 'ramp_twist', 'hump_bonus', 'bigloop_bonus', 'twist_bonus', 'cliff_length')")  # 뒤의 것들은 12에서 생긴다
        db.execute("update player_state set upgrades = %s where user_id = %s", (json.dumps(keys), user))
        for _ in range(2):
            db.execute((SQL / "07_track_parts.sql").read_text(encoding="utf-8"))
        del keys["part:4:2:boost_pad"], keys["part:s2:cheer_flag"]
        assert call("select upgrades from player_state where user_id = %s", user) == keys
        assert call("select string_agg(id, ',' order by id) from upgrades where starts_with(category, 'part_')") == "balloon,booster,cloud,ice_ramp,magnet,spin_gate,spring"
        assert call("select count(*) from upgrades where id in ('flap', 'ramp_loop', 'landing_bonus', 'loop_bonus', 'loop_loss', 'spin_bonus')") == 6
        assert call("select name from upgrades where id = 'body'") == "밥 먹이기"
        assert call("select count(*) from upgrades where starts_with(category, 'sky_')") == 18
        assert call("select count(*) from upgrades where category = 'shape_piece' and cost_growth = 1.7") == 5
        # 08: 없어진 경사판은 비슷한 판으로 바뀌고, 결과가 처음부터 새로 만든 표와 같다
        old = {"punch": 3, "part:s1:spring": 2, "ramp:0:ramp_down_steep": 1, "ramp:1:ramp_up_steep": 1, "ramp:2:ramp_up_slight": 1, "ramp:10:ramp_loop": 1}
        db.execute("update player_state set upgrades = %s where user_id = %s", (json.dumps(old), user))
        for _ in range(2):
            db.execute((SQL / "08_ramp_parts.sql").read_text(encoding="utf-8"))
        assert call("select upgrades from player_state where user_id = %s", user) == {
            "punch": 3, "part:s1:spring": 2, "ramp:0:ramp_down": 1, "ramp:1:ramp_up_mid": 1, "ramp:2:ramp_up_low": 1, "ramp:10:ramp_loop": 1}
        # 09: 구름 도약대 강화는 파츠로 바뀌고 저장된 레벨은 지워진다
        db.execute("insert into upgrades values ('cloud_ramp', 'upgrade', '구름 도약대', 5000, 2.57, 40, 0.3, 1000)")
        db.execute("update player_state set upgrades = %s where user_id = %s", (json.dumps({"punch": 3, "cloud_ramp": 2}), user))
        db.execute("delete from upgrades where id in ('gold', 'cloud', 'jet_levels', 'wind_power', 'jet_power')")
        db.execute("insert into upgrades values ('jet_accel', 'rule', '제트 팩 기본 가속도(m/s²)', 0, 1, 0, 5, 0)")
        db.execute("update upgrades set effect_per_level = 0.26 where id = 'jet'")
        for _ in range(2):
            db.execute((SQL / "09_upgrade_feel.sql").read_text(encoding="utf-8"))
        assert call("select upgrades from player_state where user_id = %s", user) == {"punch": 3}
        # 10: 황금 저금통의 이름만 복주머니로 바뀐다
        for _ in range(2):
            db.execute((SQL / "10_lucky_pouch.sql").read_text(encoding="utf-8"))
        # 11: 01~10까지만 실행한 DB(정수 열, 예전 검사)에서 올려도 처음부터 새로 만든 표와 같고, 저장된 기록은 남는다
        db.execute("""delete from universities where axis = 'title' or min_intel > 1e16;
                      update universities set name = '은하계 탈출' where id = 'h_galaxy';
                      delete from upgrades where unlock_intel > 1e16 or starts_with(id, 'cost_') or id in ('jet_max', 'world_loop');
                      update player_state set intel = 5e17, money = 7000, best_height = 900;
                      alter table player_state alter column money type bigint, alter column intel type bigint, alter column best_height type bigint,
                        drop column started_at, drop column intel_at, drop column height_at;
                      alter table upgrades alter column unlock_intel type bigint;
                      alter table universities alter column min_intel type bigint, drop constraint universities_axis_check,
                        add constraint universities_axis_check check (axis in ('height', 'distance'));
                      drop function save_progress(uuid,int,double precision,double precision,double precision,jsonb,jsonb);
                      create function save_progress(p_user uuid, p_version int, p_money bigint, p_intel bigint, p_height bigint,
                        p_upgrades jsonb, p_helpers jsonb) returns jsonb language sql as 'select null::jsonb';""")
        for _ in range(2):
            db.execute((SQL / "11_infinite.sql").read_text(encoding="utf-8"))
        # 12: 터널과 대포는 파츠로 옮기고, 저장된 점프대는 가장 비슷한 모양으로 바뀐다. 표는 처음부터 새로 만든 것과 같다
        old = {"punch": 3, "part:r2:spring": 2, "part:r9:magnet": 1, "ramp:0:ramp_tunnel": 1, "ramp:1:ramp_cannon": 1, "ramp:7:ramp_loop": 1, "ramp:8:ramp_flat": 1, "ramp:12:ramp_flat": 1}
        db.execute("update player_state set upgrades = %s where user_id = %s", (json.dumps(old), user))
        for _ in range(2):
            db.execute((SQL / "12_ramp_shape.sql").read_text(encoding="utf-8"))
        assert call("select upgrades from player_state where user_id = %s", user) == {
            "punch": 3, "part:r2:spring": 2, "ramp:0:ramp_flat": 1, "ramp:1:ramp_up_mid": 1, "ramp:7:ramp_loop": 1}
        # 다시 실행해도 새 규칙에서 길게 이은 점프대는 잘리지 않는다
        long = {f"ramp:{i}:ramp_flat": 1 for i in range(30)} | {"part:r25:spring": 1}
        db.execute("update player_state set upgrades = %s where user_id = %s", (json.dumps(long), user))
        db.execute((SQL / "12_ramp_shape.sql").read_text(encoding="utf-8"))
        assert call("select upgrades from player_state where user_id = %s", user) == long
        assert call("select string_agg(id, ',' order by id) from upgrades where starts_with(category, 'part_')") == "balloon,booster,cannon,cloud,ice_ramp,magnet,spin_gate,spring,tunnel"
        assert (upgrades(), zones(), columns()) == seeded
        assert call("select intel from player_state where user_id = %s", user) == 5e17
        version = call("select version from player_state where user_id = %s", user)
        assert save(version, 8000, 6e17, 1000)["intel"] == 6e17
        assert not call("select has_function_privilege('anon',%s,'execute')", SAVE)
        # 13: 다른 펭귄의 겉모습만 보여 준다. 기획 데이터에 없는 것은 빼고 레벨은 범위 안으로 자른다
        looks = {"punch": 3, "body": 10**12, "wing": -4, "part:s1:spring": 2, "part:r0:tunnel": 1, "ramp:0:ramp_flat": 1}
        junk = {"nope": 1, "drop_power": 7, "gold": "x", "ramp:1:punch": 1, "ramp:99999:ramp_flat": 1, "part:s2:ramp_flat": 1, "part:4:2:spring": 1}
        db.execute("update player_state set upgrades = %s where user_id = %s", (json.dumps(looks | junk), user))
        for source in (None, "13_visit.sql", "13_visit.sql"):  # 처음부터 새로 만든 표와 이어서 실행한 표가 같다
            if source:
                db.execute((SQL / source).read_text(encoding="utf-8"))
            seen = call("select get_visit('tester')")
            assert set(seen) == {"nickname", "distance", "upgrades"} and seen["nickname"] == "tester" and seen["distance"] == 6e17
            assert seen["upgrades"] == looks | {"body": 9999, "wing": 0}
        assert call("select get_visit('nobody')") == {"error": "NO_PLAYER"}
        db.execute("update player_state set intel = 0 where user_id = %s", (others["newbie"],))
        assert call("select get_visit('newbie')") == {"error": "NO_PLAYER"}  # 한 번도 안 난 펭귄은 순위에도 없다
        assert not call("select has_function_privilege('anon','get_visit(text)','execute')")
        # 14: 예전 init_player에서 올려도 새 계정은 시드머니를 받고, 이미 플레이한 계정의 돈은 그대로다
        db.execute("""delete from game_config where key = 'start_money';
                      create or replace function init_player(p_user uuid, p_nickname text) returns void language plpgsql as $$
                      begin insert into profiles values (p_user, p_nickname); insert into player_state(user_id) values (p_user); end $$""")

        def join(name):
            others[name] = uuid.uuid4()
            db.execute("insert into auth.users values (%s)", (others[name],))
            db.execute("select init_player(%s,%s)", (others[name], name))
            return others[name]

        def money(player):
            return call("select money from player_state where user_id = %s", player)

        waiting, broke = join("waiting"), join("broke")
        db.execute("update player_state set version = 3 where user_id = %s", (broke,))  # 플레이하다 다 쓴 사람
        before = money(user)
        assert money(waiting) == 0
        for _ in range(2):
            db.execute((SQL / "14_start_money.sql").read_text(encoding="utf-8"))
        assert (money(waiting), money(broke), money(user), money(join("late"))) == (SEED, 0, before, SEED)
        assert not call("select has_function_privilege('anon','init_player(uuid,text)','execute')")
        print("SQL OK")
    server.cleanup()
