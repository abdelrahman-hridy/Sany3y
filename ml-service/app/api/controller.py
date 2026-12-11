from __future__ import annotations

from datetime import datetime, timezone

from fastapi import APIRouter, Depends, HTTPException, Query, Request, status

from app.repo.base import PredictionRecord, PredictionRepository
from app.schemas import (
    HealthResponse,
    ModelInfoResponse,
    PredictRequest,
    PredictResponse,
)
from app.services.base import (
    InvalidRequestError,
    ModelNotReadyError,
    ModelService,
    PredictionRequest,
)

router = APIRouter(prefix="/v1", tags=["pricing"])


def get_model_service(request: Request) -> ModelService:
    return request.app.state.model_service


def get_repository(request: Request) -> PredictionRepository:
    return request.app.state.prediction_repo


def _to_response(record: PredictionRecord) -> PredictResponse:
    """The three fields the backend gets: id, the price to show, the model version."""
    return PredictResponse(
        prediction_id=int(record.id),
        suggested_price=record.final_price,
        model_version=record.model_version,
    )


@router.post("/predict", response_model=PredictResponse, status_code=status.HTTP_201_CREATED)
def create_prediction(
    payload: PredictRequest,
    model: ModelService = Depends(get_model_service),
    repository: PredictionRepository = Depends(get_repository),
) -> PredictResponse:
    model_request = PredictionRequest(
        service_category=payload.service_category,
        sub_category=payload.sub_category,
        zone_class=payload.zone_class,
        distance_km=payload.distance_km,
        is_peak_hour=int(payload.is_peak_hour),
        is_weekend=int(payload.is_weekend),
    )
    try:
        result = model.predict(model_request)
    except InvalidRequestError as error:
        raise HTTPException(status_code=422, detail=str(error)) from error
    except ModelNotReadyError as error:
        raise HTTPException(status_code=503, detail=str(error)) from error

    info = model.info()
    record = PredictionRecord(
        id=None,
        created_at=datetime.now(timezone.utc).isoformat(timespec="seconds"),
        service_category=model_request.service_category,
        sub_category=model_request.sub_category,
        zone_class=model_request.zone_class,
        distance_km=model_request.distance_km,
        is_peak_hour=model_request.is_peak_hour,
        is_weekend=model_request.is_weekend,
        base_price=result.base_price,
        distance_fee=result.distance_fee,
        final_price=result.final_price,
        currency=result.currency,
        model_name=info.name,
        model_version=info.version,
    )
    return _to_response(repository.save(record))


@router.get("/predictions", response_model=list[PredictResponse])
def list_predictions(
    limit: int = Query(default=20, ge=1, le=100),
    repository: PredictionRepository = Depends(get_repository),
) -> list[PredictResponse]:
    return [_to_response(record) for record in repository.list_recent(limit)]


@router.get("/predictions/{prediction_id}", response_model=PredictResponse)
def get_prediction(
    prediction_id: int,
    repository: PredictionRepository = Depends(get_repository),
) -> PredictResponse:
    record = repository.get(prediction_id)
    if record is None:
        raise HTTPException(status_code=404, detail=f"prediction {prediction_id} not found")
    return _to_response(record)


@router.get("/model", response_model=ModelInfoResponse)
def get_model_info(model: ModelService = Depends(get_model_service)) -> ModelInfoResponse:
    info = model.info()
    return ModelInfoResponse(
        name=info.name,
        version=info.version,
        description=info.description,
        metadata=info.metadata,
    )


@router.get("/health", response_model=HealthResponse)
def health(request: Request, model: ModelService = Depends(get_model_service)) -> HealthResponse:
    database = request.app.state.database
    return HealthResponse(
        status="ok" if model.is_ready else "degraded",
        model_ready=model.is_ready,
        model=model.info().name,
        database=str(database.path),
    )
