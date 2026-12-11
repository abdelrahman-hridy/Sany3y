from __future__ import annotations

from app.services.hybrid_bundle import HybridBundleService


class RandomForestModelService(HybridBundleService):
    name = "random_forest"
    version = "0.0.1"
    description = "Random Forest base price plus a distance fee."