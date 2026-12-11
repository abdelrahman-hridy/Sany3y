import numpy as np
import pandas as pd

# ============================================================
# 1. General Configuration
# ============================================================
TOTAL_RECORDS = 15000
RANDOM_SEED = 42
OUTPUT_FILE = "sany3y_synthetic_dataset_v1.csv"

rng = np.random.default_rng(RANDOM_SEED)

# ============================================================
# 2. Service catalog: BASE LABOR PRICES ONLY (EGP)
#    Excludes materials, spare parts, and equipment costs.
# ============================================================
services_config = {
    "Plumbing": {
        
        "Fix_Faucet": 150,
        "Unclog_Sink": 200,
        "Install_Electric_Heater": 300,
        "Remove_Electric_Heater": 250,
        "Install_Washing_Machine": 300,
        "Remove_Washing_Machine":300,
        "Install_Filter": 300,
        "Remove_Filter": 250,
        "Fix_Minor_Leak": 250,
        "Toilet_Flush_Replace": 400,
        "Install_Bathroom_Sink": 500,
        "Install_Toilet_Base": 400,
        "Install_Water_Pump":500,
        "Install_Bathroom_Accessories":350,

    },
    "Electricity": {
        
        "Fix_Short_Circuit": 300,
        "Change_Switch_Socket": 150,
        "Install_Chandelier": 250,
        "Install_Ceiling_Fan": 200,
        "Install_Exhaust_Fan": 250,
        "Install_Spotlight": 200,
        "TV_Mount_Install": 300,
        "Install_Wall_Fan": 250,
        "Install_Satellite_Dish": 400,
        "Remove_Satellite_Dish": 300,
    },
    "HVAC": {
        
        "AC_Clean_And_Wash": 300,
        "AC_Freon_Refill_1.5": 1200,
        "AC_Freon_Refill_2.25": 1400,
        "AC_Freon_Refill_3": 1600,
        "AC_Freon_Refill_5": 2400,
        "AC_Capacitor_Repair": 400,
        "AC_Single_Install_1.5": 800,
        "AC_Single_Install_2.25": 900,
        "AC_Single_Install_3": 1100,
        "AC_Single_Install_5": 1400,
        "Dismantle_And_Install_1.5":1200,
        "Dismantle_And_Install_2.25":1200,
        "Dismantle_And_Install_3":1400,
        "Dismantle_And_Install_5":1600,
        
    },
    "Carpentry": {
        
        "Fix_Door_Lock": 200,
        "Fix_Door_Hinges": 200,
        "Trim_Wooden_Door": 250,
        "Install_Curtains": 200,
        "Shelves_Install": 200,
    },
  "Other_Home_Services": {
      "Clean_Sofa": 300,
      "Deep_Clean_Apartment_2Rooms": 400,
      "Deep_Clean_Apartment_3Rooms": 600,
      
    },
}

# ============================================================
# 3. Zone configuration (Initial Market Hypothesis)
#    To be calibrated later with real market quotations.
# ============================================================
zone_classes = ["Class_A", "Class_B", "Class_C","Class_D"]
zone_probabilities = [0.20, 0.30, 0.30,0.20 ]

zone_multipliers = {
    "Class_A": 1.50,
    "Class_B": 1.35,
    "Class_C": 1.15,
    "Class_D": 1.00,
}

# ============================================================
# 4. Other pricing assumptions
# ============================================================
PEAK_HOUR_PROBABILITY = 0.35
WEEKEND_PROBABILITY = 0.25

PEAK_HOUR_INCREASE = 0.15
WEEKEND_INCREASE = 0.10

MIN_DISTANCE_KM = 1.0
MAX_DISTANCE_KM = 20.0
DISTANCE_FREE_THRESHOLD_KM = 1.5
DISTANCE_LABOR_ADJUSTMENT_PER_KM = 5.0

NOISE_STD_PERCENT = 0.08
PRICE_FLOOR_PERCENT_OF_BASE = 0.90

# ============================================================
# 5. Validate configuration
# ============================================================
if TOTAL_RECORDS <= 0:
    raise ValueError("TOTAL_RECORDS must be positive.")

if not np.isclose(sum(zone_probabilities), 1.0):
    raise ValueError("Zone probabilities must sum to 1.")

if set(zone_classes) != set(zone_multipliers):
    raise ValueError("Every zone class must have exactly one multiplier.")

for category, subcategories in services_config.items():
    if not subcategories:
        raise ValueError(f"{category} has no subcategories.")
    if any(price <= 0 for price in subcategories.values()):
        raise ValueError(f"{category} contains a non-positive base labor price.")


# ============================================================
# 6. Balanced sampling: equal records per SERVICE
# ============================================================
service_list = [
    (category, sub_category)
    for category, subs in services_config.items()
    for sub_category in subs
]

base_count = TOTAL_RECORDS // len(service_list)
remainder = TOTAL_RECORDS % len(service_list)

service_schedule = []
for index, service in enumerate(service_list):
    count = base_count + (1 if index < remainder else 0)
    service_schedule.extend([service] * count)

rng.shuffle(service_schedule)

# ============================================================
# 7. Generate synthetic records
# ============================================================
data_rows = []

for category, sub_category in service_schedule:
    base_labor_price = services_config[category][sub_category]

    zone = rng.choice(zone_classes, p=zone_probabilities)
    zone_multiplier = zone_multipliers[zone]

    distance_km = round(float(rng.uniform(MIN_DISTANCE_KM, MAX_DISTANCE_KM)), 1)
    distance_labor_adjustment = (
        max(0.0, distance_km - DISTANCE_FREE_THRESHOLD_KM) * DISTANCE_LABOR_ADJUSTMENT_PER_KM
    )

    is_peak_hour = int(rng.random() < PEAK_HOUR_PROBABILITY)
    is_weekend = int(rng.random() < WEEKEND_PROBABILITY)

    # Calculate final price
    price = (base_labor_price * zone_multiplier) + distance_labor_adjustment
    if is_peak_hour:
        price *= (1 + PEAK_HOUR_INCREASE)
    if is_weekend:
        price *= (1 + WEEKEND_INCREASE)

    # Add realistic market variance (noise)
    noise = rng.normal(0, price * NOISE_STD_PERCENT)
    final_price = max(base_labor_price * PRICE_FLOOR_PERCENT_OF_BASE, price + noise)

    data_rows.append({
        "Service_Category": category,
        "Sub_Category": sub_category,
        "Zone_Class": zone,
        "Distance_KM": distance_km,
        "Is_Peak_Hour": is_peak_hour,
        "Is_Weekend": is_weekend,
        "Final_Price_EGP": round(final_price, 2)
    })

    df = pd.DataFrame(data_rows)

# ============================================================
# 8. Sanity Checks & Export
# ============================================================
df.to_csv(OUTPUT_FILE, index=False)

print(f"✅ Dataset V1 generated successfully: '{OUTPUT_FILE}'")
print(f"📊 Total Records: {len(df)}")
print(f"❓ Missing Values: {df.isnull().sum().sum()}")
print(f"👯 Exact Duplicates: {df.duplicated().sum()}")
print("\n--- Category Distribution ---")
print(df["Service_Category"].value_counts())
print("\n--- Records per Service ---")
print(df["Sub_Category"].value_counts())
print("\n--- Zone Distribution ---")
print(df["Zone_Class"].value_counts(normalize=True).round(3))
print("\n--- Price Summary (EGP) ---")
print(df["Final_Price_EGP"].describe().round(2))