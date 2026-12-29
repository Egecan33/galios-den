-- Gabalio's Den: daily player totals. One row per combination, only ever added to.
-- No id, no IP address, nothing about a single player.
-- day is the date in Istanbul (UTC+3).
CREATE TABLE IF NOT EXISTS counts (
  day     TEXT    NOT NULL,
  event   TEXT    NOT NULL,  -- open | new | ready | fail | player | minutes
  src     TEXT    NOT NULL,  -- where they came from: linkedin, github, direct ...
  device  TEXT    NOT NULL,  -- phone | desktop
  country TEXT    NOT NULL,  -- two letters, XX when unknown
  age     INTEGER NOT NULL,  -- player: days since that browser's first day of play, else 0
  n       INTEGER NOT NULL,
  PRIMARY KEY (day, event, src, device, country, age)
) WITHOUT ROWID;

-- How descents end, as daily totals: which class, how deep, and how it ended. Nothing about who played.
CREATE TABLE IF NOT EXISTS runs (
  day    TEXT    NOT NULL,
  mode   TEXT    NOT NULL,  -- Bloodline | DailyDen | BossRush | Gauntlet | Classic
  class  TEXT    NOT NULL,  -- Knight | Duelist | Brute | Alchemist | Bard
  floor  INTEGER NOT NULL,
  ending TEXT    NOT NULL,  -- fell | escaped | left (abandoned)
  n      INTEGER NOT NULL,
  PRIMARY KEY (day, mode, class, floor, ending)
) WITHOUT ROWID;
