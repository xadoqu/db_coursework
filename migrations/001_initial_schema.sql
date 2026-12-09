CREATE TABLE clubs (
    club_id SERIAL PRIMARY KEY,
    name VARCHAR(100) UNIQUE NOT NULL,
    country VARCHAR(50) NOT NULL,
    budget NUMERIC(15, 2) NOT NULL CHECK (budget >= 0),
    wage_cap NUMERIC(15, 2) NOT NULL CHECK (wage_cap > 0),
    version INT NOT NULL DEFAULT 1
);

CREATE TABLE players (
    player_id SERIAL PRIMARY KEY,
    full_name VARCHAR(120) NOT NULL,
    birth_date DATE NOT NULL,
    position VARCHAR(10) NOT NULL CHECK (position IN ('GK', 'DEF', 'MID', 'FWD')),
    market_value NUMERIC(15, 2) NOT NULL CHECK (market_value >= 0),
    is_retired BOOLEAN NOT NULL DEFAULT FALSE,
    deleted_at TIMESTAMP NULL
);

CREATE TABLE contracts (
    contract_id SERIAL PRIMARY KEY,
    player_id INT NOT NULL REFERENCES players(player_id) ON DELETE RESTRICT,
    club_id INT NOT NULL REFERENCES clubs(club_id) ON DELETE RESTRICT,
    weekly_wage NUMERIC(12, 2) NOT NULL CHECK (weekly_wage > 0),
    start_date DATE NOT NULL,
    end_date DATE NOT NULL CHECK (end_date > start_date),
    is_active BOOLEAN NOT NULL DEFAULT TRUE
);

CREATE TABLE transfers (
    transfer_id SERIAL PRIMARY KEY,
    player_id INT NOT NULL REFERENCES players(player_id) ON DELETE RESTRICT,
    from_club_id INT NULL REFERENCES clubs(club_id) ON DELETE SET NULL,
    to_club_id INT NOT NULL REFERENCES clubs(club_id) ON DELETE RESTRICT,
    fee NUMERIC(15, 2) NOT NULL CHECK (fee >= 0),
    transfer_date DATE NOT NULL DEFAULT CURRENT_DATE,
    status VARCHAR(20) NOT NULL CHECK (status IN ('pending', 'completed', 'cancelled'))
);

CREATE TABLE matches (
    match_id SERIAL PRIMARY KEY,
    home_club_id INT NOT NULL REFERENCES clubs(club_id) ON DELETE RESTRICT,
    away_club_id INT NOT NULL REFERENCES clubs(club_id) ON DELETE RESTRICT,
    home_goals INT NOT NULL CHECK (home_goals >= 0),
    away_goals INT NOT NULL CHECK (away_goals >= 0),
    match_date DATE NOT NULL,
    CONSTRAINT chk_different_clubs CHECK (home_club_id <> away_club_id)
);

CREATE TABLE player_match_stats (
    stat_id SERIAL PRIMARY KEY,
    match_id INT NOT NULL REFERENCES matches(match_id) ON DELETE CASCADE,
    player_id INT NOT NULL REFERENCES players(player_id) ON DELETE RESTRICT,
    minutes_played INT NOT NULL CHECK (minutes_played BETWEEN 0 AND 120),
    goals INT NOT NULL DEFAULT 0 CHECK (goals >= 0),
    assists INT NOT NULL DEFAULT 0 CHECK (assists >= 0),
    rating NUMERIC(3, 1) NOT NULL CHECK (rating BETWEEN 1.0 AND 10.0),
    UNIQUE (match_id, player_id)
);

CREATE TABLE scouting_reports (
    report_id SERIAL PRIMARY KEY,
    player_id INT NOT NULL REFERENCES players(player_id) ON DELETE CASCADE,
    scout_name VARCHAR(100) NOT NULL,
    potential_rating INT NOT NULL CHECK (potential_rating BETWEEN 1 AND 100),
    notes TEXT,
    status VARCHAR(20) NOT NULL DEFAULT 'draft' CHECK (status IN ('draft', 'approved')),
    created_at TIMESTAMP NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_players_position_value ON players(position, market_value DESC);
CREATE INDEX idx_contracts_active_club ON contracts(club_id, is_active);
CREATE INDEX idx_match_stats_player ON player_match_stats(player_id, rating);