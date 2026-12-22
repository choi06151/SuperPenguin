-- 이미 01~05를 실행한 Supabase에 높이/거리 구분을 반영한다. SQL Editor에서 한 번만 실행한다.
-- 1) universities에 axis 열(height 높이 구간 / distance 거리 구간)을 더하고 구간 목록을 다시 넣는다.
-- 2) player_state에 최고 높이(best_height)를 더하고, 저장 함수 save_progress가 높이도 검증·저장하게 바꾼다.
alter table universities add column if not exists axis text not null default 'distance'
  check (axis in ('height', 'distance'));
alter table player_state add column if not exists best_height bigint not null default 0 check (best_height >= 0);

update exam_results set university_id = null;
delete from universities;
insert into universities (id, name, min_intel, axis) values
  ('h_ground','지상',0,'height'), ('h_sky','하늘',100,'height'), ('h_cloud','구름 위',1000,'height'),
  ('h_stratosphere','성층권',30000,'height'), ('h_space','우주',100000,'height'), ('h_moon','달',384000000,'height'),
  ('h_solar','태양계 밖',15000000000000,'height'), ('h_galaxy','은하계 탈출',1000000000000000,'height'),
  ('d_coast','북극 해안',0,'distance'), ('d_glacier','빙하 평원',100,'distance'), ('d_tundra','툰드라',10000,'distance'),
  ('d_taiga','타이가 숲',1000000,'distance'), ('d_prairie','대초원',100000000,'distance'),
  ('d_desert','사막',10000000000,'distance'), ('d_jungle','열대 정글',10000000000000,'distance'),
  ('d_antipode','지구 반대편',10000000000000000,'distance');

drop function if exists save_progress(uuid, int, bigint, bigint, jsonb, jsonb);
create function save_progress(p_user uuid, p_version int, p_money bigint, p_intel bigint, p_height bigint,
                              p_upgrades jsonb, p_helpers jsonb) returns jsonb language plpgsql as $$
declare s player_state; elapsed double precision;
begin
  select * into s from player_state where user_id = p_user for update;
  if not found then return jsonb_build_object('error', 'NO_PLAYER'); end if;
  if s.version <> p_version then return jsonb_build_object('error', 'VERSION_CONFLICT'); end if;

  elapsed := extract(epoch from now() - s.saved_at) + 5;  -- 통신 지연 여유
  if p_intel < s.intel or p_height < s.best_height
     or p_height - s.best_height > elapsed * (select value::numeric from game_config where key = 'max_intel_per_sec')
     or p_intel - s.intel > elapsed * (select value::numeric from game_config where key = 'max_intel_per_sec')
     or p_money - s.money > elapsed * (select value::numeric from game_config where key = 'max_money_per_sec') then
    return jsonb_build_object('error', 'INVALID_PROGRESS');
  end if;

  update player_state set money = p_money, intel = p_intel, best_height = p_height, upgrades = p_upgrades,
    helpers = p_helpers, version = s.version + 1, saved_at = now()
  where user_id = p_user returning * into s;

  if now() < (select value::timestamptz from game_config where key = 'exam_at') then
    insert into exam_results(user_id, intel, university_id)
    values (p_user, p_intel,
            (select id from universities where axis = 'distance' and min_intel <= p_intel order by min_intel desc limit 1))
    on conflict (user_id) do update
      set intel = excluded.intel, university_id = excluded.university_id, taken_at = now();
  end if;
  return to_jsonb(s);
end $$;

revoke execute on function save_progress from public, anon, authenticated;
grant execute on function save_progress to service_role;
