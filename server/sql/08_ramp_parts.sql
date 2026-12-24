-- 이미 01~07을 실행한 Supabase에 반영한다. SQL Editor에서 실행한다(여러 번 실행해도 된다).
-- 1) 점프대 경사판을 9종에서 4종으로 줄이고, 하는 일이 다른 조각 셋을 넣는다(category가 종류를 정한다).
--    shape_gap: 건너면 점프력, shape_tunnel: 앞 조각의 장점 × bonus, shape_cannon: 앞 조각 종류마다 속력 +bonus(effect는 쏘는 각도).
-- 2) 파츠 셋을 넣는다. part_magnet: 끌어당기는 세기, part_balloon: 중력을 1/(1+effect)로, part_booster: 바로 앞뒤 자리 파츠 효과 +effect.
--    파츠의 max_level은 한 자리에서 합칠 수 있는 최고 레벨이고, 합칠 때마다 효과가 merge_bonus만큼 커진다.
-- 3) 떼기는 무료이고 refund_ratio만큼 돌려준다(part_remove_ratio는 없앤다).
-- 4) 저장된 점프대에서 없어진 경사판을 가장 비슷한 판으로 바꾼다.
delete from upgrades where id in ('part_remove_ratio',
  'ramp_down_steep', 'ramp_down_slight', 'ramp_up_slight', 'ramp_up_steep',
  'bonus_ramp_down_steep', 'bonus_ramp_down_slight', 'bonus_ramp_up_slight', 'bonus_ramp_up_steep');
insert into upgrades (id, category, name, base_cost, cost_growth, max_level, effect_per_level, unlock_intel) values
  ('ice_ramp', 'part_distance', '가속 고리', 400, 1.8, 5, 0.5, 0),
  ('spring', 'part_spring', '스프링', 100, 1.6, 5, 0.3, 0),
  ('spin_gate', 'part_spin', '회전 문', 150, 1.6, 5, 0.2, 0),
  ('magnet', 'part_magnet', '자석', 300, 1.6, 5, 0.6, 500),
  ('balloon', 'part_balloon', '풍선', 400, 1.8, 5, 0.2, 10000),
  ('booster', 'part_booster', '확성기', 500, 1.8, 5, 0.25, 1000000),
  ('ramp_gap', 'shape_gap', '끊어진 다리', 200, 1.7, 1, 0, 200),
  ('ramp_tunnel', 'shape_tunnel', '얼음 터널', 300, 1.7, 1, 0, 3000),
  ('ramp_cannon', 'shape_cannon', '대포', 500, 1.7, 1, 45, 100000),
  ('bonus_ramp_gap', 'rule', '끊어진 다리 점프력', 0, 1, 0, 0.2, 0),
  ('bonus_ramp_tunnel', 'rule', '얼음 터널이 되풀이하는 비율', 0, 1, 0, 1, 0),
  ('bonus_ramp_cannon', 'rule', '대포의 앞 조각 종류당 속력', 0, 1, 0, 0.05, 0),
  ('merge_bonus', 'rule', '파츠를 합칠 때마다 커지는 비율', 0, 1, 0, 0.5, 0),
  ('refund_ratio', 'rule', '떼면 돌려받는 비율', 0, 1, 0, 1, 0)
on conflict (id) do update set category = excluded.category, name = excluded.name, base_cost = excluded.base_cost,
  cost_growth = excluded.cost_growth, max_level = excluded.max_level, effect_per_level = excluded.effect_per_level, unlock_intel = excluded.unlock_intel;

update player_state p set upgrades = (
  select jsonb_object_agg(
    regexp_replace(regexp_replace(regexp_replace(e.key,
      '^(ramp:[0-9]+:)ramp_down_(steep|slight)$', '\1ramp_down'),
      '^(ramp:[0-9]+:)ramp_up_slight$', '\1ramp_up_low'),
      '^(ramp:[0-9]+:)ramp_up_steep$', '\1ramp_up_mid'), e.value)
  from jsonb_each(p.upgrades) e)
where exists (select 1 from jsonb_object_keys(p.upgrades) k
              where k ~ '^ramp:[0-9]+:(ramp_down_steep|ramp_down_slight|ramp_up_slight|ramp_up_steep)$');
