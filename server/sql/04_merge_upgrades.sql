-- 이미 01~03을 실행한 Supabase에 반영한다. SQL Editor에서 한 번만 실행한다.
-- 1) 물살 강화(water)·점프대 개조(ramp) 상품과 쓰지 않는 점프대 조각 최대 개수 규칙을 없앤다.
-- 2) 슬라이드(slide)·펭귄(penguin) 카테고리를 업그레이드(upgrade) 하나로 합친다.
-- 3) 저장된 플레이어 데이터에서 없어진 상품의 레벨 키를 지운다.
delete from upgrades where id in ('water', 'ramp', 'ramp_max_pieces');
update upgrades set category = 'upgrade' where category in ('slide', 'penguin');
update player_state set upgrades = upgrades - 'water' - 'ramp';
