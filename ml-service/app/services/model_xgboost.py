from __future__ import annotations

from app.services.hybrid_bundle import HybridBundleService


class XGBoostModelService(HybridBundleService):
    name = "xgboost"
    version = "0.0.1"
    description = "XGBoost base price plus a distance fee."