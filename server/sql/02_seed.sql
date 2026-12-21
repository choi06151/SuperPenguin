-- 초기 밸런스 값. 플레이하며 Table Editor에서 고친다.
-- upgrades: rule 행은 기본 수치(effect_per_level), target 행은 부술 대상(base_cost=보상, effect_per_level=필요 속도).
-- universities: 높이(m) 목표 지점.
insert into drop_items values
 ('apple','사과',50,5,100,0,'none'),
 ('golden_apple','황금 사과',500,50,5,1,'none'),
 ('wrench','렌치',150,150,25,2,'stun'),
 ('megaphone','메가폰',600,300,15,3,'magnet'),
 ('chair','의자',2500,1500,5,4,'big_head');
insert into upgrades values
   ('length', 'slide', '슬라이드 연장', 20, 2.57, 40, 0.3),
  ('water', 'slide', '물살 강화', 20, 2.57, 40, 0.26),
  ('ramp', 'slide', '점프대 개조', 20, 2.57, 40, 0.28),
  ('body', 'penguin', '펭귄 개조', 20, 2.57, 40, 0.24),
  ('base_distance', 'rule', '기본 비행 거리', 0, 1, 0, 8),
  ('money_per_meter', 'rule', '이동 1m당 돈', 0, 1, 0, 5);
insert into helpers values
 ('squirrel','다람쥐',400,1.15,2,3),
 ('monk','스님',2000,1.15,2,150),
 ('mom','엄마',20000,1.5,30,3);
insert into talisman_levels values
 (0,1000,1,1.0),
 (1,1000,1,1.5),
 (2,3000,0.95,2),
 (3,8000,0.9,3),
 (4,20000,0.8,4),
 (5,50000,0.7,6),
 (6,120000,0.6,8),
 (7,300000,0.5,12),
 (8,800000,0.4,20),
 (9,2000000,0.3,35),
 (10,5000000,0.2,80);
insert into universities values
   ('beach', '워터파크', 0),
  ('sky', '하늘', 100),
  ('cloud', '구름 위', 1000),
  ('stratosphere', '성층권', 30000),
  ('space', '우주', 100000),
  ('moon', '달', 384000000),
  ('solar', '태양계 밖', 15000000000000),
  ('galaxy', '은하계 탈출', 1000000000000000);
insert into game_config values
 ('exam_at','2026-12-24T18:00:00+09:00'),
 ('max_intel_per_sec','100000000000000000'),
 ('max_money_per_sec','100000000000000000');
