CREATE TABLE wallets (
  id              INTEGER PRIMARY KEY,
  name            TEXT NOT NULL UNIQUE COLLATE NOCASE,
  kind            TEXT NOT NULL
                  CHECK (kind IN ('cash', 'bank', 'ewallet')),
  opening_balance INTEGER NOT NULL DEFAULT 0
) STRICT;

CREATE TABLE categories (
  id        INTEGER PRIMARY KEY,
  name      TEXT NOT NULL COLLATE NOCASE,
  type      TEXT NOT NULL CHECK (type IN ('income', 'expense')),
  is_system INTEGER NOT NULL DEFAULT 0 CHECK (is_system IN (0, 1)),
  archived  INTEGER NOT NULL DEFAULT 0 CHECK (archived IN (0, 1)),
  UNIQUE (name, type),
  UNIQUE (id, type)
) STRICT;

CREATE TABLE transactions (
  id           INTEGER PRIMARY KEY,
  date         TEXT NOT NULL
               CHECK (date IS strftime('%Y-%m-%d', date)),
  type         TEXT NOT NULL
               CHECK (type IN ('income', 'expense', 'transfer')),
  amount       INTEGER NOT NULL CHECK (amount > 0),
  wallet_id    INTEGER NOT NULL REFERENCES wallets (id),
  to_wallet_id INTEGER REFERENCES wallets (id),
  category_id  INTEGER,
  note         TEXT NOT NULL DEFAULT '',
  fee_of       INTEGER REFERENCES transactions (id) ON DELETE CASCADE,
  deleted_at   TEXT,
  FOREIGN KEY (category_id, type) REFERENCES categories (id, type),
  CHECK ((type = 'transfer') = (to_wallet_id IS NOT NULL)),
  CHECK ((type = 'transfer') = (category_id IS NULL)),
  CHECK (to_wallet_id <> wallet_id),
  CHECK (fee_of IS NULL OR type = 'expense')
) STRICT;

CREATE INDEX ix_transactions_date
  ON transactions (date, id) WHERE deleted_at IS NULL;
CREATE INDEX ix_transactions_category
  ON transactions (category_id, date) WHERE deleted_at IS NULL;
CREATE INDEX ix_transactions_fee
  ON transactions (fee_of) WHERE fee_of IS NOT NULL;

CREATE TABLE balance_checks (
  id             INTEGER PRIMARY KEY,
  wallet_id      INTEGER NOT NULL REFERENCES wallets (id),
  checked_on     TEXT NOT NULL,
  actual_balance INTEGER NOT NULL,
  transaction_id INTEGER REFERENCES transactions (id)
                 ON DELETE SET NULL
) STRICT;

CREATE TABLE settings (
  key   TEXT PRIMARY KEY,
  value TEXT NOT NULL
) STRICT, WITHOUT ROWID;

CREATE VIEW wallet_balances AS
SELECT w.id, w.name,
       w.opening_balance + COALESCE(SUM(m.change), 0) AS balance
FROM wallets w
LEFT JOIN (
  SELECT wallet_id,
         CASE type WHEN 'income' THEN amount ELSE -amount END AS change
  FROM transactions
  WHERE deleted_at IS NULL
  UNION ALL
  SELECT to_wallet_id, amount
  FROM transactions
  WHERE type = 'transfer' AND deleted_at IS NULL
) m ON m.wallet_id = w.id
GROUP BY w.id;
