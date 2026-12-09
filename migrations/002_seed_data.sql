INSERT INTO clubs (name, country, budget, wage_cap) VALUES
('FC Barcelona', 'Spain', 120000000.00, 3500000.00),
('Borussia Dortmund', 'Germany', 85000000.00, 2200000.00),
('ACF Fiorentina', 'Italy', 55000000.00, 1400000.00),
('Dynamo Kyiv', 'Ukraine', 25000000.00, 600000.00);

INSERT INTO players (full_name, birth_date, position, market_value) VALUES
('Lamine Yamal', '2007-07-13', 'FWD', 150000000.00),
('Pedri Gonzalez', '2002-11-25', 'MID', 90000000.00),
('Gregor Kobel', '1997-12-06', 'GK', 40000000.00),
('Nico Schlotterbeck', '1999-12-01', 'DEF', 45000000.00),
('Moise Kean', '2000-02-28', 'FWD', 30000000.00),
('Dante Morales', '2007-08-12', 'MID', 65000000.00),
('Vladyslav Vanat', '2002-01-04', 'FWD', 12000000.00),
('Mykola Shaparenko', '1998-10-04', 'MID', 10000000.00);

INSERT INTO contracts (player_id, club_id, weekly_wage, start_date, end_date, is_active) VALUES
(1, 1, 180000.00, '2024-07-01', '2029-06-30', TRUE),
(2, 1, 210000.00, '2023-07-01', '2028-06-30', TRUE),
(3, 2, 130000.00, '2023-07-01', '2028-06-30', TRUE),
(4, 2, 110000.00, '2022-07-01', '2027-06-30', TRUE),
(5, 3, 85000.00, '2024-07-01', '2028-06-30', TRUE),
(6, 2, 140000.00, '2025-07-01', '2029-06-30', TRUE),
(7, 4, 25000.00, '2023-01-01', '2027-12-31', TRUE),
(8, 4, 30000.00, '2022-07-01', '2027-06-30', TRUE);

INSERT INTO transfers (player_id, from_club_id, to_club_id, fee, transfer_date, status) VALUES
(6, 3, 2, 48000000.00, '2025-07-10', 'completed'),
(5, 1, 3, 18000000.00, '2024-07-15', 'completed'),
(7, 4, 3, 14000000.00, '2026-12-01', 'pending');

INSERT INTO matches (home_club_id, away_club_id, home_goals, away_goals, match_date) VALUES
(1, 2, 3, 2, '2026-10-15'),
(2, 3, 2, 1, '2026-10-22'),
(3, 4, 1, 1, '2026-11-05');

INSERT INTO player_match_stats (match_id, player_id, minutes_played, goals, assists, rating) VALUES
(1, 1, 90, 1, 2, 9.2),
(1, 2, 85, 1, 0, 8.4),
(1, 6, 90, 2, 0, 9.0),
(2, 6, 90, 1, 1, 8.7),
(2, 3, 90, 0, 0, 7.9),
(2, 5, 78, 1, 0, 7.6),
(3, 5, 90, 1, 0, 7.8),
(3, 7, 82, 1, 0, 7.7),
(3, 8, 90, 0, 1, 7.5);

INSERT INTO scouting_reports (player_id, scout_name, potential_rating, notes, status) VALUES
(6, 'Marco Rossi', 94, 'Exceptional vision and dribbling in tight spaces', 'approved'),
(1, 'Carlos Puyol', 97, 'Generational right winger, top decision making', 'approved'),
(7, 'Oleg Luzhnyi', 83, 'Clinical finisher, needs physical conditioning', 'draft');