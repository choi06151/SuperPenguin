-- Supabase SQL Editor에서 01 → 02 순서로 실행한다.
create table upgrades (
  id text primary key, category text not null, name text not null,
  base_cost bigint not null, cost_growth double precision not null,
  max_level int not null, effect_per_level double precision not null,
  unlock_intel bigint not null default 0);

create table drop_items (
  id text primary key, name text not null, money bigint not null, intel bigint not null,
  weight int not null, unlock_level int not null, effect text not null default '');

create table helpers (
  id text primary key, name text not null, unlock_cost bigint not null,
  cost_growth double precision not null, interval_sec double precision not null, power double precision not null);

create table talisman_levels (
  level int primary key, cost bigint not null, success_rate double precision not null,
  multiplier double precision not null);

create table universities (id text primary key, name text not null, min_intel bigint not null,
  axis text not null default 'distance' check (axis in ('height', 'distance')));  -- height: 높이 구간, distance: 거리(지역) 구간

create table game_config (key text primary key, value text not null);

create table profiles (
  user_id uuid primary key references auth.users on delete cascade,
  nickname text not null unique check (char_length(nickname) between 2 and 12));

create table player_state (
  user_id uuid primary key references profiles on delete cascade,
  money bigint not null default 0 check (money >= 0),
  intel bigint not null default 0 check (intel >= 0),  -- 최고 거리(m)
  best_height bigint not null default 0 check (best_height >= 0),  -- 최고 높이(m)
  upgrades jsonb not null default '{}', helpers jsonb not null default '{}',
  talisman_level int not null default -1,
  version int not null default 0,
  saved_at timestamptz not null default now());

create table exam_results (
  user_id uuid primary key references profiles on delete cascade,
  intel bigint not null, university_id text references universities,
  taken_at timestamptz not null default now());

create function init_player(p_user uuid, p_nickname text) returns void language plpgsql as $$
begin
  insert into profiles(user_id, nickname) values (p_user, p_nickname);
  insert into player_state(user_id) values (p_user);
end $$;

-- 저장: 검증, 진행 상황 갱신, 마감 전이면 수능 성적 갱신까지 한 트랜잭션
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

create function get_ranking(p_user uuid) returns jsonb language sql stable as $$
  with r as (
    select e.user_id, p.nickname, e.intel, u.name as university,
           coalesce(s.talisman_level, -1) as talisman_level,
           rank() over (order by e.intel desc) as rank
    from exam_results e
    join profiles p using (user_id)
    join player_state s using (user_id)
    left join universities u on u.id = e.university_id)
  select jsonb_build_object(
    'top', coalesce((select jsonb_agg(to_jsonb(x) - 'user_id' order by x.rank)
                     from (select * from r order by rank limit 20) x), '[]'::jsonb),
    'me', (select to_jsonb(r) - 'user_id' from r where user_id = p_user))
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
revoke execute on function init_player, save_progress, enhance_talisman, get_ranking from public, anon, authenticated;
grant execute on function init_player, save_progress, enhance_talisman, get_ranking to service_role;
