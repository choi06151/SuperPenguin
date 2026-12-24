-- 이미 01~12를 실행한 Supabase에 반영한다. SQL Editor에서 실행한다(여러 번 실행해도 된다).
-- 놀러 가서 볼 다른 펭귄의 모습. 별명과 거리, 겉모습을 정하는 강화·점프대·파츠만 준다. 돈과 계정 정보는 주지 않는다.
-- 남이 저장한 값을 다른 사람의 화면에 그리는 것이므로, 기획 데이터에 있는 것만 정해진 범위 안에서 내보낸다.
create or replace function get_visit(p_nickname text) returns jsonb language sql stable as $$
  select coalesce((
    select jsonb_build_object('nickname', p.nickname, 'distance', s.intel, 'upgrades', coalesce((
      select jsonb_object_agg(e.key, least(greatest((e.value #>> '{}')::numeric, 0), 9999)::int)
      from jsonb_each(s.upgrades) e
      where jsonb_typeof(e.value) = 'number' and exists (
        select 1 from upgrades u where (u.category = 'upgrade' and u.id = e.key)
          or (starts_with(u.category, 'shape_') and e.key ~ '^ramp:[0-9]{1,3}:' and u.id = split_part(e.key, ':', 3))
          or (starts_with(u.category, 'part_') and e.key ~ '^part:[sr][0-9]{1,3}:' and u.id = split_part(e.key, ':', 3)))
    ), '{}'::jsonb))
    from player_state s join profiles p using (user_id)
    where p.nickname = p_nickname and s.intel > 0
  ), '{"error": "NO_PLAYER"}'::jsonb)
$$;

revoke execute on function get_visit from public, anon, authenticated;
grant execute on function get_visit to service_role;
notify pgrst, 'reload schema';  -- API가 새 함수를 바로 알게 한다
