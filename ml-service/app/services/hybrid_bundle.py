from __future__ import annotations

from pathlib import Path
from typing import Any

import joblib
import pandas as pd

from app.services.base import (
    InvalidRequestError,
    ModelNotReadyError,
    ModelService,
    PredictionRequest,
    PredictionResult,
)

REQUIRED_BUNDLE_KEYS = ("base_pipeline", "context_features", "free_km", "rate_per_km")

# The API speaks snake_case (the contract with Khaled); the artifact speaks the
# dataset's column names. This dict is the single place the two are tied
# together, so the API never has to know what the training data was called.
FIELD_BY_COLUMN = {
    "Service_Category": "service_category",
    "Sub_Category": "sub_category",
    "Zone_Class": "zone_class",
    "Distance_KM": "distance_km",
    "Is_Peak_Hour": "is_peak_hour",
    "Is_Weekend": "is_weekend",
}


class HybridBundleService(ModelService):
    name = "hybrid_bundle"
    version = "0.0.0"
    description = "Base price model plus a distance fee."

    def __init__(self, artifact_path: Path) -> None:
        super().__init__()
        self._artifact_path = Path(artifact_path)
        self._pipeline: Any | None = None
        self._feature_order: list[str] = []
        self._categories: dict[str, tuple[str, ...]] = {}
        self._free_km = 0.0
        self._rate_per_km = 0.0

    def load(self) -> None:
        if not self._artifact_path.exists():
            raise FileNotFoundError(f"model artifact not found: {self._artifact_path}")

        bundle = joblib.load(self._artifact_path)
        if not isinstance(bundle, dict):
            raise ValueError(
                f"artifact should be a dict, got {type(bundle).__name__}: {self._artifact_path}"
            )

        missing = [key for key in REQUIRED_BUNDLE_KEYS if key not in bundle]
        if missing:
            raise ValueError(f"artifact is missing {missing}; it holds {sorted(bundle)}")

        self._pipeline = bundle["base_pipeline"]
        self._feature_order = list(bundle["context_features"])
        self._free_km = float(bundle["free_km"])
        self._rate_per_km = float(bundle["rate_per_km"])
        self._categories = self._read_categories(self._pipeline)
        self._ready = True

    @staticmethod
    def _read_categories(pipeline: Any) -> dict[str, tuple[str, ...]]:
        """Read the accepted values of every encoded column from the fitted artifact."""
        categories: dict[str, tuple[str, ...]] = {}
        for step in getattr(pipeline, "named_steps", {}).values():
            for _name, transformer, columns in getattr(step, "transformers_", []):
                if not hasattr(transformer, "categories_"):
                    continue
                for column, values in zip(columns, transformer.categories_):
                    categories[str(column)] = tuple(str(value) for value in values)
        return categories

    def predict(self, request: PredictionRequest) -> PredictionResult:
        if not self.is_ready:
            raise ModelNotReadyError("load() must run before predict()")

        row = self._build_row(request)
        base_price = float(self._pipeline.predict(pd.DataFrame([row]))[0])
        distance_fee = max(0.0, request.distance_km - self._free_km) * self._rate_per_km
        final_price = base_price + distance_fee

        return PredictionResult(
            base_price=round(base_price, 2),
            distance_fee=round(distance_fee, 2),
            final_price=round(final_price, 2),
            currency="EGP",
            details={
                "features": row,
                "free_km": self._free_km,
                "rate_per_km": self._rate_per_km,
            },
        )

    def _build_row(self, request: PredictionRequest) -> dict[str, Any]:
        """Translate the request into the exact frame the artifact was trained on."""
        values = {
            column: getattr(request, field)
            for column, field in FIELD_BY_COLUMN.items()
        }

        missing = [feature for feature in self._feature_order if feature not in values]
        if missing:
            raise InvalidRequestError(
                f"the model needs features the request does not carry: {missing}"
            )

        row: dict[str, Any] = {}
        for feature in self._feature_order:
            value = values[feature]
            # Booleans arrive as true/false from the API and the model wants 0/1.
            row[feature] = int(value) if isinstance(value, bool) else value

        for column, allowed in self._categories.items():
            if column in row and str(row[column]) not in allowed:
                raise InvalidRequestError(f"{column} '{row[column]}' is not in the model catalog")
        return row

    def catalog(self) -> dict[str, tuple[str, ...]]:
        """The values the artifact was trained on, per encoded column."""
        return dict(self._categories)

    def metadata(self) -> dict[str, Any]:
        return {
            "artifact": self._artifact_path.name,
            "features": list(self._feature_order),
            "free_km": self._free_km,
            "rate_per_km": self._rate_per_km,
            "categories": {
                column: len(values) for column, values in self._categories.items()
            },
        }