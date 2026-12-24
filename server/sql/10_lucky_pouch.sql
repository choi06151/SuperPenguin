-- 이미 01~09를 실행한 Supabase에 반영한다. SQL Editor에서 실행한다(여러 번 실행해도 된다).
-- 버는 돈을 늘리는 강화의 이름을 바꾼다. 펭귄 목에 거는 복주머니다. 값과 저장된 레벨은 그대로다.
update upgrades set name = '복주머니' where id = 'gold';
