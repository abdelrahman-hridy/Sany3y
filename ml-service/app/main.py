from __future__ import annotations

import logging
from contextlib import asynccontextmanager

from fastapi import FastAPI

from app import __version__
from app.api.controller import router
from app.config import Settings, get_settings
from app.db.database import Database
from app.repo.sqlite_repo import SqlitePredictionRepository
from app.services.factory import build_model_service


def configure_logging(level: str) -> None:
    logging.basicConfig(
        level=level.upper(),
        format="%(asctime)s %(levelname)s %(name)s %(message)s",
    )


@asynccontextmanager
async def lifespan(app: FastAPI):
    logger = logging.getLogger("app.main")
    settings: Settings = app.state.settings

    model_service = build_model_service(settings)
    model_service.load()
    model_info = model_service.info()
    logger.info("model loaded: %s %s", model_info.name, model_info.version)

    database = Database(settings.db_file)
    database.create_schema()
    logger.info("database ready: %s", database.path)

    app.state.model_service = model_service
    app.state.database = database
    app.state.prediction_repo = SqlitePredictionRepository(database)
    yield


def create_app(settings: Settings | None = None) -> FastAPI:
    settings = settings or get_settings()
    configure_logging(settings.log_level)

    app = FastAPI(title="SANY3Y Pricing Service", version=__version__, lifespan=lifespan)
    app.state.settings = settings
    app.include_router(router)
    return app


app = create_app()