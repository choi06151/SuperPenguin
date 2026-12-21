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
  ('length', 'slide', '슬라이드 높이기', 20, 2.57, 40, 0.3, 0),
  ('water', 'slide', '물살 강화', 20, 2.57, 40, 0.26, 0),
  ('ramp', 'slide', '점프대 개조', 20, 2.57, 40, 0.28, 0),
  ('body', 'penguin', '펭귄 개조', 20, 2.57, 40, 0.24, 0),
  ('tailwind', 'slide', '순풍 타기', 500, 2.57, 40, 0.3, 100),
  ('wing', 'penguin', '날개 달기', 500, 2.57, 40, 0.26, 100),
  ('cloud_ramp', 'slide', '구름 도약대', 5000, 2.57, 40, 0.3, 1000),
  ('jet', 'penguin', '제트 팩', 5000, 2.57, 40, 0.26, 1000),
  ('boost_pad', 'part_distance', '부스터 패드', 100, 1.6, 1, 0.2, 0),
  ('ice_ramp', 'part_distance', '얼음 점프대', 400, 1.8, 1, 0.5, 0),
  ('coin_gate', 'part_money', '황금 코인 문', 150, 1.6, 1, 0.25, 0),
  ('cheer_flag', 'part_money', '응원 깃발', 600, 1.8, 1, 0.6, 0),
  ('part_remove_ratio', 'rule', '파츠 해체 비용 비율', 0, 1, 0, 0.5, 0),
  ('ramp_flat', 'shape_piece', '평평한 판', 80, 1.35, 1, 0, 0),
  ('ramp_down', 'shape_piece', '내리막 판', 120, 1.35, 1, -25, 0),
  ('ramp_up_low', 'shape_piece', '완만한 오르막', 150, 1.4, 1, 20, 0),
  ('ramp_up_mid', 'shape_piece', '가파른 오르막', 250, 1.45, 1, 40, 0),
  ('ramp_down_steep', 'shape_piece', '급내리막', 160, 1.4, 1, -40, 0),
  ('ramp_down_slight', 'shape_piece', '살짝 내리막', 100, 1.35, 1, -10, 0),
  ('ramp_up_slight', 'shape_piece', '살짝 오르막', 110, 1.35, 1, 10, 0),
  ('ramp_up_steep', 'shape_piece', '급경사 오르막', 400, 1.5, 1, 60, 0),
  ('ramp_max_pieces', 'rule', '점프대 조각 최대 개수', 0, 1, 0, 5, 0),
  ('base_distance', 'rule', '기본 비행 거리', 0, 1, 0, 8, 0),
  ('money_per_meter', 'rule', '이동 1m당 돈', 0, 1, 0, 5, 0);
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
