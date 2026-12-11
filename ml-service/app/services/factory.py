from __future__ import annotations

from typing import Callable

from app.config import Settings
from app.services.base import ModelService
from app.services.model_random_forest import RandomForestModelService
from app.services.model_xgboost import XGBoostModelService


class UnknownModelError(ValueError):
    """Raised when USED_MODEL names a model that is not registered."""


ModelBuilder = Callable[[Settings], ModelService]

REGISTRY: dict[str, ModelBuilder] = {
    "random_forest": lambda settings: RandomForestModelService(
        settings.random_forest_artifact_path
    ),
    "xgboost": lambda settings: XGBoostModelService(settings.xgboost_artifact_path),
}


def build_model_service(settings: Settings) -> ModelService:
    key = settings.used_model.strip().lower()
    builder = REGISTRY.get(key)
    if builder is None:
        raise UnknownModelError(
            f"USED_MODEL='{settings.used_model}' is not registered. "
            f"available: {available_models()}"
        )
    return builder(settings)


def available_models() -> list[str]:
    return sorted(REGISTRY)