-- 이미 01·02를 실행한 Supabase에 상품 해금 거리와 이름 변경을 반영한다. SQL Editor에서 한 번만 실행한다.
-- unlock_intel: 최고 거리(m)가 이 값에 닿아야 상점에 열린다. 같은 카테고리 안에서 차례로 열리게 값을 정한다.
alter table upgrades add column if not exists unlock_intel bigint not null default 0;
insert into upgrades (id, category, name, base_cost, cost_growth, max_level, effect_per_level, unlock_intel) values
  ('tailwind', 'slide', '순풍 타기', 500, 2.57, 40, 0.3, 100),
  ('wing', 'penguin', '날개 달기', 500, 2.57, 40, 0.26, 100),
  ('cloud_ramp', 'slide', '구름 도약대', 5000, 2.57, 40, 0.3, 1000),
  ('jet', 'penguin', '제트 팩', 5000, 2.57, 40, 0.26, 1000)
on conflict (id) do update set unlock_intel = excluded.unlock_intel;
-- 슬라이드 연장 → 슬라이드 높이기 (id는 저장 데이터 때문에 length 그대로 둔다)
update upgrades set name = '슬라이드 높이기' where id = 'length';

-- 슬라이드 파츠(붙이고 떼는 부품). category가 part_로 시작하는 행이 파츠다.
-- part_distance: 붙인 파츠마다 비행 거리 ×(1+effect), part_money: 돈 ×(1+effect).
-- base_cost: 붙이는 값(같은 파츠를 또 붙일수록 cost_growth배), part_remove_ratio: 뗄 때 드는 값의 비율.
insert into upgrades (id, category, name, base_cost, cost_growth, max_level, effect_per_level, unlock_intel) values
  ('boost_pad', 'part_distance', '부스터 패드', 100, 1.6, 1, 0.2, 0),
  ('ice_ramp', 'part_distance', '얼음 점프대', 400, 1.8, 1, 0.5, 0),
  ('coin_gate', 'part_money', '황금 코인 문', 150, 1.6, 1, 0.25, 0),
  ('cheer_flag', 'part_money', '응원 깃발', 600, 1.8, 1, 0.6, 0),
  ('part_remove_ratio', 'rule', '파츠 해체 비용 비율', 0, 1, 0, 0.5, 0)
on conflict (id) do nothing;

-- 점프대 모양 조각: 슬라이드 끝에서부터 이어 붙인다. category = shape_piece, effect_per_level = 경사각(도, 위쪽이 +).
-- base_cost: 붙이는 값(같은 조각을 또 붙일수록 cost_growth배), ramp_max_pieces: 한 번에 이을 수 있는 조각 수.
insert into upgrades (id, category, name, base_cost, cost_growth, max_level, effect_per_level, unlock_intel) values
  ('ramp_flat', 'shape_piece', '평평한 판', 80, 1.35, 1, 0, 0),
  ('ramp_down', 'shape_piece', '내리막 판', 120, 1.35, 1, -25, 0),
  ('ramp_up_low', 'shape_piece', '완만한 오르막', 150, 1.4, 1, 20, 0),
  ('ramp_up_mid', 'shape_piece', '가파른 오르막', 250, 1.45, 1, 40, 0),
  ('ramp_down_steep', 'shape_piece', '급내리막', 160, 1.4, 1, -40, 0),
  ('ramp_down_slight', 'shape_piece', '살짝 내리막', 100, 1.35, 1, -10, 0),
  ('ramp_up_slight', 'shape_piece', '살짝 오르막', 110, 1.35, 1, 10, 0),
  ('ramp_up_steep', 'shape_piece', '급경사 오르막', 400, 1.5, 1, 60, 0),
  ('ramp_max_pieces', 'rule', '점프대 조각 최대 개수', 0, 1, 0, 5, 0)
on conflict (id) do nothing;
