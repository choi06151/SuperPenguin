-- 이미 01~06을 실행한 Supabase에 반영한다. SQL Editor에서 실행한다(여러 번 실행해도 된다).
-- 1) 효과가 겹치던 파츠를 빼고 스프링(위로 뜨는 힘)과 회전 문(돈 바퀴 수만큼 돈)을 넣는다. ice_ramp는 이름만 가속 고리로 바꾼다.
--    part_spring의 effect: 발사 속력에 곱해 위로 더하는 비율, part_spin의 effect: 지나가는 속력 1m/s당 초당 바퀴 수.
-- 2) 날갯짓 연습, 360도 루프, 묘기·기물 착지 보너스를 넣고 펭귄 개조를 밥 먹이기로 바꾼다(id는 body 그대로라 산 레벨이 유지된다).
--    flap_power: 날갯짓 1번의 힘(원래 비행 속력에 대한 비율), flap_fatigue: 할수록 약해지는 정도, 나머지 bonus는 기본 돈에 대한 비율.
-- 3) 점프대 조각마다 장점(bonus_조각id)과 콤보, 하늘에서 만나는 것(category sky_*, unlock_intel은 나타나는 높이 m)을 넣는다.
-- 4) 저장 데이터에서 예전 격자 배치 키(part:x:y:id)와 없어진 파츠의 키를 지운다.
delete from upgrades where id in ('boost_pad', 'coin_gate', 'cheer_flag');
insert into upgrades (id, category, name, base_cost, cost_growth, max_level, effect_per_level, unlock_intel) values
  ('ice_ramp', 'part_distance', '가속 고리', 400, 1.8, 1, 0.5, 0),
  ('spring', 'part_spring', '스프링', 100, 1.6, 1, 0.3, 0),
  ('spin_gate', 'part_spin', '회전 문', 150, 1.6, 1, 0.2, 0),
  ('money_per_turn', 'rule', '회전 1바퀴당 돈', 0, 1, 0, 10, 0),
  ('flap', 'upgrade', '날갯짓 연습', 20, 2.57, 40, 0.08, 0),
  ('ramp_loop', 'shape_piece', '360도 루프', 600, 1.7, 1, 360, 0),
  ('flap_power', 'rule', '날갯짓 기본 세기', 0, 1, 0, 0.05, 0),
  ('flap_fatigue', 'rule', '날갯짓 지치는 정도', 0, 1, 0, 0.06, 0),
  ('loop_loss', 'rule', '루프 1번에 잃는 에너지 비율', 0, 1, 0, 0.03, 0),
  ('loop_bonus', 'rule', '루프 1번당 추가 돈 비율', 0, 1, 0, 0.1, 0),
  ('spin_bonus', 'rule', '회전 자릿수당 추가 돈 비율', 0, 1, 0, 0.1, 0),
  ('bonus_ramp_down_slight', 'rule', '살짝 내리막 속력', 0, 1, 0, 0.04, 0),
  ('bonus_ramp_down', 'rule', '내리막 속력', 0, 1, 0, 0.07, 0),
  ('bonus_ramp_down_steep', 'rule', '급내리막 속력', 0, 1, 0, 0.1, 0),
  ('bonus_ramp_up_slight', 'rule', '살짝 오르막 점프력', 0, 1, 0, 0.05, 0),
  ('bonus_ramp_up_low', 'rule', '완만한 오르막 점프력', 0, 1, 0, 0.08, 0),
  ('bonus_ramp_up_mid', 'rule', '가파른 오르막 점프력', 0, 1, 0, 0.12, 0),
  ('bonus_ramp_up_steep', 'rule', '급경사 오르막 점프력', 0, 1, 0, 0.18, 0),
  ('bonus_ramp_flat', 'rule', '평평한 판의 파츠 효과', 0, 1, 0, 0.5, 0),
  ('combo_bonus', 'rule', '점프대 콤보로 커지는 비율', 0, 1, 0, 1, 0),
  ('sky_variety', 'rule', '한 높이에서 만나는 종류 수', 0, 1, 0, 4, 0),
  ('sky_bird', 'sky_up', '갈매기', 0, 1, 0, 6, 0),
  ('sky_storm', 'sky_bad', '먹구름', 0, 1, 0, 0.25, 30),
  ('sky_gift', 'sky_money', '선물 상자', 0, 1, 0, 0.1, 60),
  ('sky_plane', 'sky_forward', '비행기', 0, 1, 0, 8, 1000),
  ('sky_satellite', 'sky_money', '인공위성', 0, 1, 0, 0.15, 30000),
  ('sky_meteor', 'sky_bad', '운석', 0, 1, 0, 0.25, 100000),
  ('sky_ufo', 'sky_up', '유에프오', 0, 1, 0, 8, 100000),
  ('sky_comet', 'sky_forward', '혜성', 0, 1, 0, 10, 384000000),
  ('sky_star', 'sky_money', '별', 0, 1, 0, 0.2, 384000000),
  ('sky_hole', 'sky_bad', '블랙홀', 0, 1, 0, 0.35, 15000000000000),
  ('landing_bonus', 'rule', '기물 착지 추가 돈 비율', 0, 1, 0, 0.5, 0)
on conflict (id) do update set category = excluded.category, name = excluded.name, base_cost = excluded.base_cost,
  cost_growth = excluded.cost_growth, max_level = excluded.max_level, effect_per_level = excluded.effect_per_level, unlock_intel = excluded.unlock_intel;
update upgrades set name = '밥 먹이기' where id = 'body';
update upgrades set cost_growth = 1.7 where category = 'shape_piece'; -- 조각 값은 이제 종류와 상관없이 이은 개수만큼 오른다

update player_state p set upgrades = coalesce(
  (select jsonb_object_agg(e.key, e.value) from jsonb_each(p.upgrades) e
   where e.key !~ '^part:([0-9]+:|.*:(boost_pad|coin_gate|cheer_flag)$)'), '{}'::jsonb)
where exists (select 1 from jsonb_object_keys(p.upgrades) k
              where k ~ '^part:([0-9]+:|.*:(boost_pad|coin_gate|cheer_flag)$)');
