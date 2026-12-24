-- 이미 01~13을 실행한 Supabase에 반영한다. SQL Editor에서 실행한다(여러 번 실행해도 된다).
-- 새로 시작하는 펭귄에게 시드머니를 준다. 금액은 game_config의 start_money로 정한다. 서버와 웹 빌드는 바꾸지 않아도 된다.
begin;
insert into game_config values ('start_money', '100000')
on conflict (key) do update set value = excluded.value;

create or replace function init_player(p_user uuid, p_nickname text) returns void language plpgsql as $$
begin
  insert into profiles(user_id, nickname) values (p_user, p_nickname);
  insert into player_state(user_id, money)
    values (p_user, coalesce((select value::double precision from game_config where key = 'start_money'), 0));  -- 시드머니
end $$;

-- 가입만 하고 아직 한 번도 저장하지 않은 계정에도 준다. 이미 플레이한 계정은 건드리지 않는다.
update player_state set money = (select value::double precision from game_config where key = 'start_money')
where version = 0 and money = 0;

revoke execute on function init_player from public, anon, authenticated;
grant execute on function init_player to service_role;
commit;
