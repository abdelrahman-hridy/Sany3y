from __future__ import annotations

import sqlite3
from contextlib import closing
from pathlib import Path

SCHEMA = """
CREATE TABLE IF NOT EXISTS predictions (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    created_at TEXT NOT NULL,
    service_category TEXT NOT NULL,
    sub_category TEXT NOT NULL,
    zone_class TEXT NOT NULL,
    distance_km REAL NOT NULL,
    is_peak_hour INTEGER NOT NULL,
    is_weekend INTEGER NOT NULL,
    base_price REAL NOT NULL,
    distance_fee REAL NOT NULL,
    final_price REAL NOT NULL,
    currency TEXT NOT NULL,
    model_name TEXT NOT NULL,
    model_version TEXT NOT NULL
);
"""


class Database:
    def __init__(self, db_path: Path) -> None:
        self._db_path = Path(db_path)

    @property
    def path(self) -> Path:
        return self._db_path

    def connect(self) -> sqlite3.Connection:
        self._db_path.parent.mkdir(parents=True, exist_ok=True)
        connection = sqlite3.connect(self._db_path)
        connection.row_factory = sqlite3.Row
        return connection

    def create_schema(self) -> None:
        with closing(self.connect()) as connection:
            connection.executescript(SCHEMA)
            connection.commit()