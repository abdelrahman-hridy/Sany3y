"""Request and response shapes (pydantic).

This file is only about the SHAPE of the data that goes in and comes out of
the API. It holds no pricing logic: FastAPI reads these classes to validate
every request before your code runs, and to build /docs.
"""

from __future__ import annotations

from typing import Any

from pydantic import BaseModel, ConfigDict, Field


class PredictRequest(BaseModel):
    """Body of POST /v1/predict: what the backend sends us."""

    model_config = ConfigDict(extra="forbid")

    service_category: str = Field(min_length=1, max_length=64)
    sub_category: str = Field(min_length=1, max_length=64)
    zone_class: str = Field(min_length=1, max_length=32)
    distance_km: float = Field(ge=0, le=50)
    is_peak_hour: bool = False
    is_weekend: bool = False


class PredictResponse(BaseModel):
    """Body we return to the backend. Exactly the three agreed fields."""

    prediction_id: int
    suggested_price: float
    model_version: str


class ModelInfoResponse(BaseModel):
    """Body of GET /v1/model: which model is loaded. Ops only, not the contract."""

    name: str
    version: str
    description: str
    metadata: dict[str, Any] = Field(default_factory=dict)


class HealthResponse(BaseModel):
    """Body of GET /v1/health. Ops only, not the contract."""

    status: str
    model_ready: bool
    model: str
    database: str