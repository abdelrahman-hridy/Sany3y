"""
The service contract.

Everything above this layer imports from this file only.
It never imports a concrete model, so adding or swapping
a model can never require an API change.
"""

from __future__ import annotations

from abc import ABC, abstractmethod
from dataclasses import dataclass, field
from typing import Any, ClassVar


class ModelNotReadyError(RuntimeError):
    """predict() was called before load()."""


class InvalidRequestError(ValueError):
    """The request is outside what this model was trained on."""


@dataclass(frozen=True)
class PredictionRequest:
    service_category: str
    sub_category: str
    zone_class: str
    distance_km: float
    is_peak_hour: int = 0
    is_weekend: int = 0


@dataclass(frozen=True)
class PredictionResult:
    base_price: float
    distance_fee: float
    final_price: float
    currency: str = "EGP"
    details: dict[str, Any] = field(default_factory=dict)


@dataclass(frozen=True)
class ModelInfo:
    name: str
    version: str
    description: str
    metadata: dict[str, Any] = field(default_factory=dict)


class ModelService(ABC):
    name: ClassVar[str] = ""
    version: ClassVar[str] = "0.0.0"
    description: ClassVar[str] = ""

    def __init__(self) -> None:
        self._ready = False

    @property
    def is_ready(self) -> bool:
        return self._ready

    @abstractmethod
    def load(self) -> None:
        """Load the artifact once, at startup."""

    @abstractmethod
    def predict(self, request: PredictionRequest) -> PredictionResult:
        """Price one request. Must not load anything."""

    def metadata(self) -> dict[str, Any]:
        return {}

    def info(self) -> ModelInfo:
        return ModelInfo(
            name=self.name,
            version=self.version,
            description=self.description,
            metadata=self.metadata(),
        )