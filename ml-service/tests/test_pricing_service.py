"""Tests for the pricing service: schemas, repository, model service and API.

Run with:  python -m pytest -q
"""

from __future__ import annotations

from pathlib import Path

import pytest
from fastapi.testclient import TestClient
from pydantic import ValidationError

from app.api.controller import get_model_service, get_repository
from app.db.database import Database
from app.main import create_app
from app.repo.base import PredictionRecord
from app.repo.sqlite_repo import SqlitePredictionRepository
from app.schemas import PredictRequest
from app.services.base import ModelService, PredictionRequest, PredictionResult
from app.services.hybrid_bundle import HybridBundleService

ARTIFACT = Path("models/sany3y_hybrid_model.joblib")


# --------------------------------------------------------------------------- #
# helpers
# --------------------------------------------------------------------------- #
class FakeModel(ModelService):
    """Same interface as the real service, but no artifact needed."""

    name = "fake"
    version = "0.0.1"
    description = "Fake model used by the tests."

    def load(self) -> None:
        self._ready = True

    def predict(self, request: PredictionRequest) -> PredictionResult:
        base_price = 100.0
        distance_fee = max(0.0, request.distance_km - 1.5) * 5.0
        return PredictionResult(
            base_price=base_price,
            distance_fee=distance_fee,
            final_price=base_price + distance_fee,
        )


def make_record(**overrides) -> PredictionRecord:
    values = {
        "id": None,
        "created_at": "2026-12-09T00:00:00+00:00",
        "service_category": "Plumbing",
        "sub_category": "Fix_Faucet",
        "zone_class": "Class_C",
        "distance_km": 5.0,
        "is_peak_hour": 0,
        "is_weekend": 0,
        "base_price": 100.0,
        "distance_fee": 0.0,
        "final_price": 100.0,
        "currency": "EGP",
        "model_name": "fake",
        "model_version": "0.0.1",
    }
    values.update(overrides)
    return PredictionRecord(**values)


@pytest.fixture()
def repository(tmp_path: Path) -> SqlitePredictionRepository:
    database = Database(tmp_path / "test.db")
    database.create_schema()
    return SqlitePredictionRepository(database)


@pytest.fixture()
def client(tmp_path: Path) -> TestClient:
    database = Database(tmp_path / "api.db")
    database.create_schema()
    application = create_app()
    application.state.database = database
    application.dependency_overrides[get_model_service] = lambda: FakeModel()
    application.dependency_overrides[get_repository] = lambda: SqlitePredictionRepository(database)
    # No `with` block on purpose: the lifespan would load the real artifact.
    return TestClient(application)


# --------------------------------------------------------------------------- #
# 1. schemas
# --------------------------------------------------------------------------- #
class TestSchemas:
    def test_valid_request_is_accepted(self) -> None:
        request = PredictRequest(
            service_category="Plumbing",
            sub_category="Fix_Faucet",
            zone_class="Class_C",
            distance_km=5.0,
            is_peak_hour=False,
            is_weekend=False,
        )
        assert request.distance_km == 5.0

    def test_negative_distance_is_rejected(self) -> None:
        with pytest.raises(ValidationError):
            PredictRequest(
                service_category="Plumbing",
                sub_category="Fix_Faucet",
                zone_class="Class_C",
                distance_km=-1,
            )

    def test_distance_over_the_limit_is_rejected(self) -> None:
        with pytest.raises(ValidationError):
            PredictRequest(
                service_category="Plumbing",
                sub_category="Fix_Faucet",
                zone_class="Class_C",
                distance_km=600,
            )

    def test_unknown_field_is_rejected(self) -> None:
        with pytest.raises(ValidationError):
            PredictRequest(
                service_category="Plumbing",
                sub_category="Fix_Faucet",
                zone_class="Class_C",
                distance_km=5.0,
                typo_field=1,
            )


# --------------------------------------------------------------------------- #
# 2. repository
# --------------------------------------------------------------------------- #
class TestRepository:
    def test_save_assigns_an_id(self, repository: SqlitePredictionRepository) -> None:
        saved = repository.save(make_record())
        assert saved.id is not None

    def test_get_returns_the_saved_row(self, repository: SqlitePredictionRepository) -> None:
        saved = repository.save(make_record())
        found = repository.get(saved.id)
        assert found is not None
        assert found.service_category == "Plumbing"
        assert found.final_price == 100.0

    def test_get_missing_row_returns_none(self, repository: SqlitePredictionRepository) -> None:
        assert repository.get(999_999) is None

    def test_list_recent_returns_saved_rows(self, repository: SqlitePredictionRepository) -> None:
        repository.save(make_record())
        repository.save(make_record(sub_category="Clean_Sofa"))
        assert len(repository.list_recent(10)) == 2


# --------------------------------------------------------------------------- #
# 3. model service
# --------------------------------------------------------------------------- #
@pytest.mark.skipif(not ARTIFACT.exists(), reason=f"{ARTIFACT} is not on this machine")
class TestHybridService:
    def test_predict_returns_the_three_numbers(self) -> None:
        service = HybridBundleService(ARTIFACT)
        service.load()
        result = service.predict(
            PredictionRequest(
                service_category="Plumbing",
                sub_category="Fix_Faucet",
                zone_class="Class_C",
                distance_km=5.0,
            )
        )
        assert result.base_price > 0
        assert result.distance_fee == pytest.approx(max(0.0, 5.0 - 1.5) * 5.0)
        assert result.final_price == pytest.approx(result.base_price + result.distance_fee)


# --------------------------------------------------------------------------- #
# 4. API
# --------------------------------------------------------------------------- #
PAYLOAD = {
    "service_category": "Plumbing",
    "sub_category": "Fix_Faucet",
    "zone_class": "Class_C",
    "distance_km": 5.0,
    "is_peak_hour": False,
    "is_weekend": False,
}


class TestApi:
    def test_predict_returns_the_contract(self, client: TestClient) -> None:
        response = client.post("/v1/predict", json=PAYLOAD)
        assert response.status_code == 201
        assert set(response.json()) == {"prediction_id", "suggested_price", "model_version"}

    def test_predict_rejects_a_negative_distance(self, client: TestClient) -> None:
        response = client.post("/v1/predict", json={**PAYLOAD, "distance_km": -3})
        assert response.status_code == 422

    def test_predict_rejects_an_unknown_field(self, client: TestClient) -> None:
        response = client.post("/v1/predict", json={**PAYLOAD, "typo": 1})
        assert response.status_code == 422

    def test_unknown_prediction_returns_404(self, client: TestClient) -> None:
        assert client.get("/v1/predictions/999999").status_code == 404

    def test_model_endpoint_reports_the_active_model(self, client: TestClient) -> None:
        response = client.get("/v1/model")
        assert response.status_code == 200
        assert response.json()["name"] == "fake"

    def test_health_endpoint_answers(self, client: TestClient) -> None:
        response = client.get("/v1/health")
        assert response.status_code == 200
