from __future__ import annotations

from functools import lru_cache
from pathlib import Path

from pydantic_settings import BaseSettings, SettingsConfigDict

PROJECT_ROOT = Path(__file__).resolve().parent.parent


def resolve_path(value: str) -> Path:
    path = Path(value).expanduser()
    return path if path.is_absolute() else (PROJECT_ROOT / path)


class Settings(BaseSettings):
    model_config = SettingsConfigDict(
        env_file=str(PROJECT_ROOT / ".env"),
        env_file_encoding="utf-8",
        case_sensitive=False,
        extra="ignore",
    )

    used_model: str = "random_forest"

    random_forest_path: str = "models/sany3y_hybrid_model.joblib"
    xgboost_path: str = "models/hybrid_xgboost_model.joblib"

    database_path: str = "data/predictions.db"
    log_level: str = "INFO"

    @property
    def random_forest_artifact_path(self) -> Path:
        return resolve_path(self.random_forest_path)

    @property
    def xgboost_artifact_path(self) -> Path:
        return resolve_path(self.xgboost_path)

    @property
    def db_file(self) -> Path:
        return resolve_path(self.database_path)


@lru_cache
def get_settings() -> Settings:
    return Settings()