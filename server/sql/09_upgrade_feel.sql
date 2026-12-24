-- 이미 01~08을 실행한 Supabase에 반영한다. SQL Editor에서 실행한다(여러 번 실행해도 된다).
-- 1) 버는 돈을 늘리는 강화(황금 저금통)를 넣는다: 정산한 돈 × (1+효과)^레벨.
-- 2) 구름 도약대를 강화에서 빼고 파츠로 옮긴다: 땅에 닿는 순간 떨어진 속력의 효과 배로 한 번 더 튕긴다.
-- 3) 날개는 떨어질 때 중력을 (1 + wing_glide × 레벨)로 더 나눠 활공하고, 제트 팩은 떨어지기 시작할 때 불을 뿜으며 jet_levels레벨마다 한 번 더 뿜는다.
--    순풍과 제트의 힘은 고정된 값이 아니라 발사 속력의 wind_power, jet_power × ((1+효과)^레벨 − 1)배다. 후반에도 펀치·밥·슬라이드 강화가 묻히지 않는다.
-- 4) 저장된 진행에서 없어진 강화(cloud_ramp)를 지운다.
delete from upgrades where id in ('cloud_ramp', 'cloud_boost', 'tailwind_accel', 'jet_accel', 'jet_seconds');
insert into upgrades (id, category, name, base_cost, cost_growth, max_level, effect_per_level, unlock_intel) values
  ('gold', 'upgrade', '황금 저금통', 20, 2.57, 40, 0.2, 0),
  ('jet', 'upgrade', '제트 팩', 5000, 2.57, 40, 0.13, 1000),
  ('cloud', 'part_cloud', '구름 도약대', 600, 1.8, 5, 0.35, 1000),
  ('wind_power', 'rule', '순풍 세기(발사 속력 대비)', 0, 1, 0, 1, 0),
  ('jet_power', 'rule', '제트 팩 한 번 분사 세기(발사 속력 대비)', 0, 1, 0, 3, 0),
  ('wing_glide', 'rule', '날개 레벨마다 떨어질 때 중력을 더 나누는 양', 0, 1, 0, 0.3, 0),
  ('jet_levels', 'rule', '제트 팩 분사가 한 번 느는 레벨 간격', 0, 1, 0, 10, 0)
on conflict (id) do update set category = excluded.category, name = excluded.name, base_cost = excluded.base_cost,
  cost_growth = excluded.cost_growth, max_level = excluded.max_level, effect_per_level = excluded.effect_per_level, unlock_intel = excluded.unlock_intel;

update player_state set upgrades = upgrades - 'cloud_ramp' where upgrades ? 'cloud_ramp';
