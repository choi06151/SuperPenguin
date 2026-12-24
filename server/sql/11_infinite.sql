-- 이미 01~10을 실행한 Supabase에 끝없는 성장과 실시간 순위표를 반영한다. SQL Editor에서 실행한다(여러 번 실행해도 된다).
-- 주의: 새 구간의 숫자가 정수 범위를 넘으므로, 이 파일을 실행하면 예전 웹 빌드는 기획 데이터를 읽지 못한다. 서버와 웹 빌드를 함께 올린다.
-- 1) 돈·거리·높이·해금 거리를 double precision으로 바꾼다(최대 약 1e300).
-- 2) 기록을 세운 시각을 남기고, 저장 검사를 "시작한 뒤 흐른 시간에 비해 자릿수가 지나친가"로 바꾼다. 저장된 진행은 그대로다.
-- 3) 순위표를 player_state에서 바로 계산한다(거리·높이 상위 20명과 나).
-- 4) 은하수 너머 새 세상 8개(높이·거리 구간, 실제 우주 크기에 맞춤), 칭호, 하늘에서 만나는 것 8개, 비용 곡선 규칙을 넣고 강화 레벨 제한을 푼다.
alter table player_state
  alter column money type double precision, alter column intel type double precision, alter column best_height type double precision,
  add column if not exists started_at timestamptz not null default now(),
  add column if not exists intel_at timestamptz not null default now(),
  add column if not exists height_at timestamptz not null default now();
alter table upgrades alter column unlock_intel type double precision;
alter table universities alter column min_intel type double precision;
alter table universities drop constraint if exists universities_axis_check;
alter table universities add constraint universities_axis_check check (axis in ('height', 'distance', 'title'));

update upgrades set max_level = 9999 where category = 'upgrade';
insert into upgrades (id, category, name, base_cost, cost_growth, max_level, effect_per_level, unlock_intel) values
  ('cost_late_from', 'rule', '이 레벨부터 강화 비용이 더 가팔라진다', 0, 1, 0, 5, 0),
  ('cost_late_growth', 'rule', '그때부터 레벨마다 비용에 더 곱하는 값', 0, 1, 0, 1.55, 0),
  ('cost_knee', 'rule', '그때부터 이 레벨 수만큼 지날 때마다 비용 추가 배율이 한 배씩 는다', 0, 1, 0, 10, 0),
  ('cost_power', 'rule', '비용 추가 배율의 거듭제곱', 0, 1, 0, 5, 0),
  ('jet_max', 'rule', '제트 팩 최대 분사 횟수', 0, 1, 0, 5, 0),
  ('world_loop', 'rule', '마지막 구간을 넘으면 되풀이하는 세상 수', 0, 1, 0, 8, 0),
  ('sky_donut', 'sky_money', '도넛', 0, 1, 0, 0.25, 2.365e22),
  ('sky_duck', 'sky_up', '고무 오리', 0, 1, 0, 9, 5.109e23),
  ('sky_puffer', 'sky_bad', '복어', 0, 1, 0, 0.3, 4.92e24),
  ('sky_ptero', 'sky_forward', '익룡', 0, 1, 0, 11, 9.461e25),
  ('sky_paper', 'sky_forward', '종이비행기', 0, 1, 0, 12, 4.4e26),
  ('sky_sheep', 'sky_up', '양', 0, 1, 0, 10, 1e30),
  ('sky_ghost', 'sky_bad', '유령', 0, 1, 0, 0.35, 1e35),
  ('sky_pixel', 'sky_money', '도트 동전', 0, 1, 0, 0.3, 1e41)
on conflict (id) do update set category = excluded.category, name = excluded.name, base_cost = excluded.base_cost,
  cost_growth = excluded.cost_growth, max_level = excluded.max_level, effect_per_level = excluded.effect_per_level, unlock_intel = excluded.unlock_intel;

insert into universities (id, name, min_intel, axis) values
  ('h_galaxy','은하수',3.973e16,'height'),
  ('d_prairie','지구 반대편 초원',20000000,'distance'),
  ('d_desert','화성 사막',225000000000,'distance'),
  ('d_jungle','정글 행성',3.973e16,'distance'),
  ('d_antipode','황금 행성',2.46e20,'distance'),
  ('h_candy','사탕 은하',2.365e22,'height'),
  ('h_toy','장난감 은하단',5.109e23,'height'),
  ('h_sea','바다 초은하단',4.92e24,'height'),
  ('h_dino','공룡 은하장성',9.461e25,'height'),
  ('h_note','우주의 끝',4.4e26,'height'),
  ('h_dream','꿈나라 우주',1e30,'height'),
  ('h_ghost','유령 우주',1e35,'height'),
  ('h_pixel','도트 우주',1e41,'height'),
  ('d_candy','사탕 행성',2.365e22,'distance'),
  ('d_toy','블록 행성',5e28,'distance'),
  ('d_sea','산호 행성',1e30,'distance'),
  ('d_dino','화산 행성',1e32,'distance'),
  ('d_note','낙서 행성',1e34,'distance'),
  ('d_dream','베개 행성',1e38,'distance'),
  ('d_ghost','묘지 행성',1e44,'distance'),
  ('d_pixel','도트 행성',1e52,'distance'),
  ('t_plain','일반 펭귄',0,'title'),
  ('t_swift','날렵 펭귄',1000,'title'),
  ('t_zoom','쌩쌩 펭귄',1000000,'title'),
  ('t_rocket','로켓 펭귄',1e10,'title'),
  ('t_space','우주 펭귄',1e16,'title'),
  ('t_galaxy','은하 펭귄',1e24,'title'),
  ('t_dimension','차원 펭귄',1e34,'title'),
  ('t_legend','전설의 펭귄',1e46,'title'),
  ('t_myth','신화 펭귄',1e60,'title'),
  ('t_infinite','무한 펭귄',1e75,'title')
on conflict (id) do update set name = excluded.name, min_intel = excluded.min_intel, axis = excluded.axis;

delete from game_config where key in ('max_intel_per_sec', 'max_money_per_sec');
insert into game_config values ('record_base_digits', '20'), ('record_digits_per_min', '8')
on conflict (key) do update set value = excluded.value;

drop function if exists save_progress(uuid, int, bigint, bigint, bigint, jsonb, jsonb);
drop function if exists save_progress(uuid, int, double precision, double precision, double precision, jsonb, jsonb);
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

-- 실시간 순위. 최고 거리로 매기고, 같은 기록이면 먼저 세운 사람이 앞선다. p_user가 null이면(로그인 안 함) me도 null이다.
create or replace function get_ranking(p_user uuid) returns jsonb language sql stable as $$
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

revoke execute on function save_progress, get_ranking from public, anon, authenticated;
grant execute on function save_progress, get_ranking to service_role;
notify pgrst, 'reload schema';  -- API가 바뀐 함수를 바로 알게 한다
