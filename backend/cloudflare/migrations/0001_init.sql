-- No addresses, accounts or e-mails: "device" and "key_hash" are SHA-256 hashes of
-- random values made on the player's own device. Neither can be turned back.

-- One best row per player, board, class and period.
CREATE TABLE entries (
  board      TEXT    NOT NULL,
  hero_class TEXT    NOT NULL DEFAULT '',
  period     INTEGER NOT NULL,
  device     TEXT    NOT NULL,
  house      TEXT    NOT NULL,
  score      INTEGER NOT NULL,
  floor      INTEGER NOT NULL,
  blight     INTEGER NOT NULL,
  escaped    INTEGER NOT NULL,
  updated_at INTEGER NOT NULL,
  PRIMARY KEY (board, hero_class, period, device)
) WITHOUT ROWID;
CREATE INDEX entries_rank ON entries (board, hero_class, period, score DESC, escaped DESC, floor DESC, updated_at);

-- Cloud saves: a house's backup code under the hash of its house key.
CREATE TABLE saves (
  key_hash   TEXT    PRIMARY KEY,
  code       TEXT    NOT NULL,
  rev        INTEGER NOT NULL,
  updated_at INTEGER NOT NULL
) WITHOUT ROWID;
