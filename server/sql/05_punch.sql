-- 이미 01~04를 실행한 Supabase에 물리 시뮬레이션용 수치를 반영한다. SQL Editor에서 실행한다(여러 번 실행해도 된다).
-- 거리는 이제 공식이 아니라 시뮬레이션 결과다. 업그레이드가 다음 물리 값을 키운다.
--   punch(펀치 강화)·body(펭귄 개조): 펀치 직후 속력 × (1+효과)^레벨
--   wing(날개 달기): 공중 중력 ÷ (1+효과)^레벨
--   tailwind(순풍 타기): 공중 앞쪽 가속도 = tailwind_accel × ((1+효과)^레벨 − 1)
--   jet(제트 팩): 발사 직후 jet_seconds초 동안 진행 방향 가속도 = jet_accel × ((1+효과)^레벨 − 1)
--   cloud_ramp(구름 도약대): 발사 속력 + cloud_boost × ((1+효과)^레벨 − 1)
--   length(슬라이드 높이기): 출발대가 높아져 내려오는 높이가 커진다(그림이 바뀐다)
insert into upgrades (id, category, name, base_cost, cost_growth, max_level, effect_per_level, unlock_intel) values
  ('punch', 'upgrade', '펀치 강화', 20, 2.57, 40, 0.14, 0),
  ('punch_speed', 'rule', '펀치 기본 속력(m/s)', 0, 1, 0, 7, 0),
  ('tailwind_accel', 'rule', '순풍 기본 가속도(m/s²)', 0, 1, 0, 2, 0),
  ('jet_accel', 'rule', '제트 팩 기본 가속도(m/s²)', 0, 1, 0, 5, 0),
  ('jet_seconds', 'rule', '제트 팩 분사 시간(초)', 0, 1, 0, 2.5, 0),
  ('cloud_boost', 'rule', '구름 도약대 기본 추가 속력(m/s)', 0, 1, 0, 1, 0)
on conflict (id) do update set name = excluded.name, effect_per_level = excluded.effect_per_level;
update upgrades set effect_per_level = 0.1 where id = 'body';
delete from upgrades where id in ('base_distance', 'punch_speed_gain');
