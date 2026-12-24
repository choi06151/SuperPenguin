-- 이미 01~11을 실행한 Supabase에 반영한다. SQL Editor에서 실행한다(여러 번 실행해도 된다).
-- 1) 점프대는 모양만 남긴다. 어떤 칸이든 값이 같고, 속력은 길의 높이와 가파름에서 나온다(drop_power, drop_depth, climb_loss, ramp_drag).
--    조각마다 붙던 보너스와 콤보는 없앤다. 칸은 끝없이 이을 수 있고, ramp_late_from칸부터 값이 더 가파르게 오른다.
--    낙타등·골짜기·수직 낙하·큰 루프·회오리를 더한다.
-- 2) 얼음 터널과 대포는 점프대 조각에서 파츠로 옮긴다(part_tunnel, part_cannon).
-- 3) 저장된 점프대의 터널은 평지로, 대포는 급상승으로 바꾸고, 예전 점프대는 조각이 작았으므로 8칸을 넘는 조각과 거기 붙은 파츠는 처음 실행할 때 한 번만 지운다.
-- 이 파일을 처음 실행할 때만(아직 drop_power가 없다) 자른다. 다시 실행해도 새로 이은 긴 점프대는 그대로다.
update player_state p set upgrades = (
  select coalesce(jsonb_object_agg(e.key, e.value), '{}'::jsonb) from jsonb_each(p.upgrades) e
  where e.key !~ '^(ramp:|part:r)([89]|[0-9]{2,}):')
where not exists (select 1 from upgrades where id = 'drop_power');
delete from upgrades where id in ('bonus_ramp_down', 'bonus_ramp_up_low', 'bonus_ramp_up_mid', 'bonus_ramp_flat', 'combo_bonus', 'ramp_tunnel', 'ramp_cannon', 'bonus_ramp_gap', 'bonus_ramp_tunnel', 'bonus_ramp_cannon');
insert into upgrades (id, category, name, base_cost, cost_growth, max_level, effect_per_level, unlock_intel) values
  ('spring', 'part_spring', '스프링', 100, 4, 5, 0.3, 0),
  ('ice_ramp', 'part_distance', '가속 고리', 400, 4, 5, 0.5, 0),
  ('spin_gate', 'part_spin', '회전 문', 150, 4, 5, 0.2, 0),
  ('ramp_drop', 'shape_piece', '급강하', 20, 15, 1, -70, 0),
  ('ramp_down', 'shape_piece', '내리막', 20, 15, 1, -35, 0),
  ('ramp_flat', 'shape_piece', '평지', 20, 15, 1, 0, 0),
  ('ramp_up_low', 'shape_piece', '오르막', 20, 15, 1, 35, 0),
  ('ramp_up_mid', 'shape_piece', '급상승', 20, 15, 1, 65, 0),
  ('ramp_loop', 'shape_piece', '360도 루프', 20, 15, 1, 360, 0),
  ('ramp_gap', 'shape_gap', '끊어진 다리', 20, 15, 1, 0, 200),
  ('ramp_hump', 'shape_hump', '낙타등', 20, 15, 1, 0, 500),
  ('ramp_bowl', 'shape_bowl', '골짜기', 20, 15, 1, 0, 1000),
  ('ramp_cliff', 'shape_cliff', '수직 낙하', 20, 15, 1, -88, 100000),
  ('ramp_bigloop', 'shape_bigloop', '큰 루프', 20, 15, 1, 0, 1000000),
  ('ramp_twist', 'shape_twist', '회오리', 20, 15, 1, 2, 100000000),
  ('ramp_late_from', 'rule', '이 칸 수를 넘기면 칸 값이 더 가팔라진다', 0, 1, 0, 8, 0),
  ('ramp_late_growth', 'rule', '그때부터 n번째 칸 값에 이 값의 n제곱을 더 곱한다', 0, 1, 0, 4, 0),
  ('drop_power', 'rule', '점프대에서 1유닛 떨어질 때 빨라지는 정도(수직일 때)', 0, 1, 0, 0.55, 0),
  ('drop_depth', 'rule', '한 번에 떨어진 높이 1유닛마다 더 빨라지는 비율', 0, 1, 0, 0.03, 0),
  ('drop_depth_max', 'rule', '한 번에 떨어진 높이의 덤이 커지는 한계(유닛)', 0, 1, 0, 12, 0),
  ('climb_loss', 'rule', '점프대에서 1유닛 올라갈 때 느려지는 정도', 0, 1, 0, 0.1, 0),
  ('ramp_drag', 'rule', '점프대 길 1유닛마다 느려지는 정도', 0, 1, 0, 0.02, 0),
  ('loop_bonus', 'rule', '루프 1번당 추가 돈 비율', 0, 1, 0, 0.3, 0),
  ('gap_bonus', 'rule', '끊어진 다리 1번당 추가 돈 비율', 0, 1, 0, 0.2, 0),
  ('hump_bonus', 'rule', '낙타등 1번당 추가 돈 비율', 0, 1, 0, 0.15, 0),
  ('bigloop_bonus', 'rule', '큰 루프 1번당 추가 돈 비율', 0, 1, 0, 0.7, 0),
  ('twist_bonus', 'rule', '회오리 1번당 추가 돈 비율', 0, 1, 0, 0.5, 0),
  ('cliff_length', 'rule', '수직 낙하 조각이 기본 조각의 몇 배로 긴가', 0, 1, 0, 1.5, 0),
  ('tunnel', 'part_tunnel', '얼음 터널', 300, 4, 5, 0.9, 3000),
  ('cannon', 'part_cannon', '대포', 500, 4, 5, 0.9, 100000),
  ('cloud', 'part_cloud', '구름 도약대', 600, 4, 5, 0.35, 1000),
  ('magnet', 'part_magnet', '자석', 300, 4, 5, 0.6, 500),
  ('balloon', 'part_balloon', '풍선', 400, 4, 5, 0.2, 10000),
  ('booster', 'part_booster', '확성기', 500, 4, 5, 0.25, 1000000)
on conflict (id) do update set category = excluded.category, name = excluded.name, base_cost = excluded.base_cost,
  cost_growth = excluded.cost_growth, max_level = excluded.max_level, effect_per_level = excluded.effect_per_level, unlock_intel = excluded.unlock_intel;

update player_state p set upgrades = (
  select coalesce(jsonb_object_agg(
    regexp_replace(regexp_replace(e.key,
      '^(ramp:[0-9]+:)ramp_tunnel$', '\1ramp_flat'),
      '^(ramp:[0-9]+:)ramp_cannon$', '\1ramp_up_mid'), e.value), '{}'::jsonb)
  from jsonb_each(p.upgrades) e)
where exists (select 1 from jsonb_object_keys(p.upgrades) k where k ~ '^ramp:[0-9]+:ramp_(tunnel|cannon)$');
