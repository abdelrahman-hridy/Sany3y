from __future__ import annotations

from abc import ABC, abstractmethod
from dataclasses import dataclass


@dataclass(frozen=True)
class PredictionRecord:
    id: int | None
    created_at: str
    service_category: str
    sub_category: str
    zone_class: str
    distance_km: float
    is_peak_hour: int
    is_weekend: int
    base_price: float
    distance_fee: float
    final_price: float
    currency: str
    model_name: str
    model_version: str


class PredictionRepository(ABC):
    @abstractmethod
    def save(self, record: PredictionRecord) -> PredictionRecord:
        """Insert a row and return it with the id the database gave it."""

    @abstractmethod
    def get(self, prediction_id: int) -> PredictionRecord | None:
        """One row by id, or None."""

    @abstractmethod
    def list_recent(self, limit: int = 20) -> list[PredictionRecord]:
        """Newest predictions first."""