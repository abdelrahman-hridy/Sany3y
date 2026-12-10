from __future__ import annotations

import sqlite3
from contextlib import closing
from dataclasses import replace

from app.db.database import Database
from app.repo.base import PredictionRecord, PredictionRepository

INSERT_SQL = """
INSERT INTO predictions (
    created_at, service_category, sub_category, zone_class, distance_km,
    is_peak_hour, is_weekend, base_price, distance_fee, final_price,
    currency, model_name, model_version
) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)
"""


class SqlitePredictionRepository(PredictionRepository):
    def __init__(self, database: Database) -> None:
        self._database = database

    def save(self, record: PredictionRecord) -> PredictionRecord:
        with closing(self._database.connect()) as connection:
            cursor = connection.execute(
                INSERT_SQL,
                (
                    record.created_at,
                    record.service_category,
                    record.sub_category,
                    record.zone_class,
                    record.distance_km,
                    record.is_peak_hour,
                    record.is_weekend,
                    record.base_price,
                    record.distance_fee,
                    record.final_price,
                    record.currency,
                    record.model_name,
                    record.model_version,
                ),
            )
            connection.commit()
            return replace(record, id=int(cursor.lastrowid))

    def get(self, prediction_id: int) -> PredictionRecord | None:
        with closing(self._database.connect()) as connection:
            row = connection.execute(
                "SELECT * FROM predictions WHERE id = ?", (prediction_id,)
            ).fetchone()
        return None if row is None else _row_to_record(row)

    def list_recent(self, limit: int = 20) -> list[PredictionRecord]:
        with closing(self._database.connect()) as connection:
            rows = connection.execute(
                "SELECT * FROM predictions ORDER BY id DESC LIMIT ?", (limit,)
            ).fetchall()
        return [_row_to_record(row) for row in rows]


def _row_to_record(row: sqlite3.Row) -> PredictionRecord:
    return PredictionRecord(
        id=int(row["id"]),
        created_at=row["created_at"],
        service_category=row["service_category"],
        sub_category=row["sub_category"],
        zone_class=row["zone_class"],
        distance_km=float(row["distance_km"]),
        is_peak_hour=int(row["is_peak_hour"]),
        is_weekend=int(row["is_weekend"]),
        base_price=float(row["base_price"]),
        distance_fee=float(row["distance_fee"]),
        final_price=float(row["final_price"]),
        currency=row["currency"],
        model_name=row["model_name"],
        model_version=row["model_version"],
    )