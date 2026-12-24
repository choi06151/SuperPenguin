-- Supabase SQL Editor에서 01 → 02 순서로 실행한다.
create table upgrades (
  id text primary key, category text not null, name text not null,
  base_cost bigint not null, cost_growth double precision not null,
  max_level int not null, effect_per_level double precision not null,
  unlock_intel double precision not null default 0);

create table drop_items (
  id text primary key, name text not null, money bigint not null, intel bigint not null,
  weight int not null, unlock_level int not null, effect text not null default '');

create table helpers (
  id text primary key, name text not null, unlock_cost bigint not null,
  cost_growth double precision not null, interval_sec double precision not null, power double precision not null);

create table talisman_levels (
  level int primary key, cost bigint not null, success_rate double precision not null,
  multiplier double precision not null);

create table universities (id text primary key, name text not null, min_intel double precision not null,
  axis text not null default 'distance' check (axis in ('height', 'distance', 'title')));  -- height: 높이 구간, distance: 거리(지역) 구간, title: 최고 거리로 받는 칭호

create table game_config (key text primary key, value text not null);

create table profiles (
  user_id uuid primary key references auth.users on delete cascade,
  nickname text not null unique check (char_length(nickname) between 2 and 12));

create table player_state (
  user_id uuid primary key references profiles on delete cascade,
  money double precision not null default 0 check (money >= 0),
  intel double precision not null default 0 check (intel >= 0),  -- 최고 거리(m)
  best_height double precision not null default 0 check (best_height >= 0),  -- 최고 높이(m)
  upgrades jsonb not null default '{}', helpers jsonb not null default '{}',
  talisman_level int not null default -1,
  version int not null default 0,
  saved_at timestamptz not null default now(),
  started_at timestamptz not null default now(),  -- 시작한 시각(기록 검사 기준)
  intel_at timestamptz not null default now(),    -- 최고 거리를 세운 시각
  height_at timestamptz not null default now());  -- 최고 높이를 세운 시각

-- 예전 게임(수능)의 성적. 이제 쓰지 않는다.
create table exam_results (
  user_id uuid primary key references profiles on delete cascade,
  intel bigint not null, university_id text references universities,
  taken_at timestamptz not null default now());

create function init_player(p_user uuid, p_nickname text) returns void language plpgsql as $$
begin
  insert into profiles(user_id, nickname) values (p_user, p_nickname);
  insert into player_state(user_id, money)
    values (p_user, coalesce((select value::double precision from game_config where key = 'start_money'), 0));  -- 시드머니
end $$;

-- 저장: 검증과 진행 상황 갱신을 한 트랜잭션으로 한다. 최고 기록을 넘긴 시각도 남겨 순위 동점을 가른다.
-- 성장에 끝이 없어 초당 최대 증가량으로는 거를 수 없다. 대신 기록과 돈의 자릿수가 시작한 뒤 흐른 시간에 비해 지나치게 크면 거절한다.
create function save_progress(p_user uuid, p_version int, p_money double precision, p_intel double precision,
                              p_height double precision, p_upgrades jsonb, p_helpers jsonb) returns jsonb language plpgsql as $$
declare s player_state; digits double precision;
begin
  select * into s from player_state where user_id = p_user for update;
  if not found then return jsonb_build_object('error', 'NO_PLAYER'); end if;
  if s.version <> p_version then return jsonb_build_object('error', 'VERSION_CONFLICT'); end if;

  digits := (select value::double precision from game_config where key = 'record_base_digits')
    + (select value::double precision from game_config where key = 'record_digits_per_min')
      * extract(epoch from now() - s.started_at) / 60;
  if p_intel < s.intel or p_height < s.best_height
     or log(greatest(1, p_intel, p_height)) > digits
     or log(greatest(1, p_money)) > digits * 1.5 then  -- 돈은 복주머니 배율만큼 거리보다 자릿수가 많다
    return jsonb_build_object('error', 'INVALID_PROGRESS');
  end if;

  update player_state set money = p_money, intel = p_intel, best_height = p_height, upgrades = p_upgrades,
    helpers = p_helpers, version = s.version + 1, saved_at = now(),
    intel_at = case when p_intel > s.intel then now() else s.intel_at end,
    height_at = case when p_height > s.best_height then now() else s.height_at end
  where user_id = p_user returning * into s;
  return to_jsonb(s);
end $$;

-- 부적: talisman_level -1(없음)이면 구매. 실패하면 -1로 돌아간다.
create function enhance_talisman(p_user uuid, p_version int) returns jsonb language plpgsql as $$
declare s player_state; t talisman_levels; ok boolean;
begin
  select * into s from player_state where user_id = p_user for update;
  if not found then return jsonb_build_object('error', 'NO_PLAYER'); end if;
  if s.version <> p_version then return jsonb_build_object('error', 'VERSION_CONFLICT'); end if;
  select * into t from talisman_levels where level = s.talisman_level + 1;
  if not found then return jsonb_build_object('error', 'MAX_LEVEL'); end if;
  if s.money < t.cost then return jsonb_build_object('error', 'NOT_ENOUGH_MONEY'); end if;

  ok := random() < t.success_rate;
  update player_state set money = s.money - t.cost,
    talisman_level = case when ok then t.level else -1 end, version = s.version + 1
  where user_id = p_user returning * into s;
  return to_jsonb(s) || jsonb_build_object('success', ok);
end $$;

-- 실시간 순위. 최고 거리로 매기고, 같은 기록이면 먼저 세운 사람이 앞선다. p_user가 null이면(로그인 안 함) me도 null이다.
create function get_ranking(p_user uuid) returns jsonb language sql stable as $$
  with r as (
    select s.user_id, p.nickname, s.intel as distance,
           row_number() over (order by s.intel desc, s.intel_at, s.user_id) as rank
    from player_state s join profiles p using (user_id)
    where s.intel > 0)
  select jsonb_build_object(
    'distance', coalesce((select jsonb_agg(to_jsonb(r) - 'user_id' order by r.rank) from r where r.rank <= 20), '[]'::jsonb),
    'me', (select to_jsonb(r) - 'user_id' from r where r.user_id = p_user),
    'total', (select count(*) from r))
$$;

-- 놀러 가서 볼 다른 펭귄의 모습. 별명과 거리, 겉모습을 정하는 강화·점프대·파츠만 준다. 돈과 계정 정보는 주지 않는다.
-- 남이 저장한 값을 다른 사람의 화면에 그리는 것이므로, 기획 데이터에 있는 것만 정해진 범위 안에서 내보낸다.
create function get_visit(p_nickname text) returns jsonb language sql stable as $$
  select coalesce((
    select jsonb_build_object('nickname', p.nickname, 'distance', s.intel, 'upgrades', coalesce((
      select jsonb_object_agg(e.key, least(greatest((e.value #>> '{}')::numeric, 0), 9999)::int)
      from jsonb_each(s.upgrades) e
      where jsonb_typeof(e.value) = 'number' and exists (
        select 1 from upgrades u where (u.category = 'upgrade' and u.id = e.key)
          or (starts_with(u.category, 'shape_') and e.key ~ '^ramp:[0-9]{1,3}:' and u.id = split_part(e.key, ':', 3))
          or (starts_with(u.category, 'part_') and e.key ~ '^part:[sr][0-9]{1,3}:' and u.id = split_part(e.key, ':', 3)))
    ), '{}'::jsonb))
    from player_state s join profiles p using (user_id)
    where p.nickname = p_nickname and s.intel > 0
  ), '{"error": "NO_PLAYER"}'::jsonb)
$$;

-- 접근은 FastAPI(secret key = service_role)만 허용한다.
do $$
declare t text;
begin
  foreach t in array array['upgrades','drop_items','helpers','talisman_levels','universities',
                           'game_config','profiles','player_state','exam_results'] loop
    execute format('alter table %I enable row level security', t);
    execute format('revoke all on %I from anon, authenticated', t);
    execute format('grant all on %I to service_role', t);
  end loop;
end $$;
revoke execute on function init_player, save_progress, enhance_talisman, get_ranking, get_visit from public, anon, authenticated;
grant execute on function init_player, save_progress, enhance_talisman, get_ranking, get_visit to service_role;
