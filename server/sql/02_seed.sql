-- 초기 밸런스 값. 플레이하며 Table Editor에서 고친다.
insert into upgrades values
 ('power','hit','파워',50,1.15,50,1),
 ('speed','hit','속도',80,1.18,20,0.04),
 ('variety','tree','품종',500,4,4,1),
 ('luck','tree','행운',200,1.2,30,0.02),
 ('head','student','대두',60,1.15,30,0.02),
 ('memory','student','암기력',40,1.15,100,0.1);
insert into drop_items values
 ('apple','사과',3,1,100,0,'none'),
 ('golden_apple','황금 사과',10,10,5,1,'none'),
 ('wrench','렌치',5,30,25,2,'stun'),
 ('megaphone','메가폰',20,60,15,3,'magnet'),
 ('chair','의자',80,300,5,4,'big_head');
insert into helpers values
 ('squirrel','다람쥐',120,1.2,3,1),
 ('monk','스님',900,1.25,2,10),
 ('mom','엄마',8000,1.3,30,2);
insert into talisman_levels values
 (0,100,1,1.0),(1,100,1,1.2),(2,200,0.95,1.4),(3,400,0.90,1.7),(4,800,0.80,2.1),(5,1600,0.70,2.7),
 (6,3200,0.60,3.5),(7,6400,0.50,5),(8,12800,0.40,8),(9,25600,0.30,12),(10,51200,0.20,25);
insert into universities values
 ('sleepy','졸려대',0),('seoun','서운대',1000),('national','지방 국립대',10000),('inseoul','인서울',100000),
 ('seoul','서울대',1000000),('harvard','하버드',10000000),('newton','뉴턴대',120000000);
insert into game_config values
 ('exam_at','2026-12-24T18:00:00+09:00'),
 ('max_intel_per_sec','1000000'),
 ('max_money_per_sec','1000000');
