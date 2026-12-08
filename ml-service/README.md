# SANY3Y: Smart Service Pricing Engine

Machine learning price estimation for on-demand home maintenance in Egypt. Given a service request, the engine returns a fair labour price in EGP, excluding spare parts and materials, and serves as the baseline for the platform's technician bidding system.

Two models are trained on the same features and the same split: **Random Forest** and **XGBoost**. Both use the same hybrid pricing architecture, and both land on nearly the same error. That agreement is the strongest evidence that the remaining error is a property of the dataset, not a weakness of either model.

All figures in this document come from the 8 December 2026 runs on 15,000 rows.

## Table of contents

1. [Overview](#1-overview)
2. [Key results](#2-key-results)
3. [Dataset](#3-dataset)
4. [Feature schema](#4-feature-schema)
5. [Preprocessing and encoding](#5-preprocessing-and-encoding)
6. [Hybrid pricing architecture](#6-hybrid-pricing-architecture)
7. [Models and hyperparameters](#7-models-and-hyperparameters)
8. [Training and evaluation](#8-training-and-evaluation)
9. [Performance by service category](#9-performance-by-service-category)
10. [Performance by zone class](#10-performance-by-zone-class)
11. [Pricing consistency](#11-pricing-consistency)
12. [Feature importance](#12-feature-importance)
13. [Limitations and assumptions](#13-limitations-and-assumptions)
14. [Reproducing the results](#14-reproducing-the-results)
15. [Output files](#15-output-files)

## 1. Overview

The engine predicts one number: the expected price of a maintenance request. It is built on a synthetic dataset shaped to follow the Egyptian market, and it is evaluated on a held-out test split that neither model ever saw during training or tuning.

Two design choices carry most of the result:

- **Distance is priced by rule, not by the model.** A deterministic fee (first 1.5 km free, then 5 EGP per km) is removed from the target before training and added back after prediction, so the tree learns pure labour pricing from context only.
- **Both models share one preprocessing pipeline and one split.** Every comparison in this document is made on the same 2,250 test rows.

## 2. Key results

| Metric | Random Forest | XGBoost |
| :--- | :---: | :---: |
| Test MAPE | 6.82% | 6.76% |
| Test MAE | 54.31 EGP | 53.62 EGP |
| Test RMSE | 88.60 EGP | 87.45 EGP |
| Test R2 | 0.9844 | 0.9848 |
| Test rows | 2,250 | 2,250 |
| Best CV score | 7.61% base-price MAPE | 6.76% hybrid MAPE |

The two models are practically equivalent: 0.06 percentage points apart in test MAPE, which is smaller than the sampling noise of a 2,250-row test set.

## 3. Dataset

The dataset is generated synthetically to follow the shape of the Egyptian market, with request volume distributed across trades, services and district classes.

| Property | Value |
| :--- | :--- |
| Rows | 15,000 |
| Columns | 7 |
| Services (`Sub_Category`) | 46 |
| Categories (`Service_Category`) | 5 |
| Zone classes (`Zone_Class`) | 4 (Class_A to Class_D) |
| Split | 10,500 train / 2,250 validation / 2,250 test |
| Missing values | 0 in every column |
| Duplicate rows | 1 (kept, no measurable effect) |

## 4. Feature schema

| Feature | Type | Description |
| :--- | :--- | :--- |
| `Service_Category` | Categorical | Main trade: Carpentry, Electricity, HVAC, Other_Home_Services, Plumbing |
| `Sub_Category` | Categorical | The specific job. 46 distinct services across HVAC, plumbing, electrical work, carpentry and cleaning |
| `Zone_Class` | Categorical | Socio-economic pricing tier of the district: Class_A, Class_B, Class_C, Class_D |
| `Distance_KM` | Numerical | Technician-to-customer distance in kilometres. Priced by the deterministic distance rule, outside the model |
| `Is_Peak_Hour` | Binary (0/1) | Request falls in a peak demand hour |
| `Is_Weekend` | Binary (0/1) | Request falls on a weekend |
| `Final_Price_EGP` | Target | Total price in EGP: labour plus distance fee, excluding spare parts |

## 5. Preprocessing and encoding

All transformations live inside a scikit-learn `ColumnTransformer` and `Pipeline`, fitted on the training split only. Training and inference therefore share one code path, and no information leaks across splits.

- `OneHotEncoder(handle_unknown="ignore")` on the three categorical columns: `Service_Category` (5) + `Sub_Category` (46) + `Zone_Class` (4) = **55 binary columns**.
- `Is_Peak_Hour` and `Is_Weekend` pass through unchanged as 0/1, giving **57 features** in total.
- No feature scaling. Tree ensembles split on threshold inequalities, not on distances or gradient magnitudes.
- `Distance_KM` is excluded from the model. The distance fee is subtracted from the target before training and added back by rule at prediction time.

## 6. Hybrid pricing architecture

A tree trained directly on `Distance_KM` partitions distance into intervals, so the learned price is a step function: it can drop as distance grows. Measured on Dataset V1 (25 services), 67.05% of the distance steps were non-monotonic, with a worst drop of 41.42 EGP. A customer who moves 1 km further and sees a lower quote is a product failure, not a rounding detail.

The fix is to split the work in two:

```text
distance_fee = max(0, Distance_KM - 1.5) * 5
final_price  = base_price_prediction + distance_fee
```

1. **Contextual model.** Predicts the clean base labour price from `Service_Category`, `Sub_Category`, `Zone_Class`, `Is_Peak_Hour` and `Is_Weekend`.
2. **Deterministic distance engine.** Charges the first 1.5 km as free, then 5.0 EGP per kilometre, and adds the fee to the base price.

Predicted price is therefore monotonic in distance by construction, not by luck of training.

### Pure Random Forest versus Hybrid Random Forest

| Behavioural metric | Pure Random Forest | Hybrid Random Forest |
| :--- | :---: | :---: |
| Distance monotonicity (950 steps) | 67.05% (313 drops) | **100.00% (0 drops)** |
| Worst price drop on a distance increase | -41.42 EGP | **0.00 EGP** |
| Zone order A above B above C | 24 / 25 | **25 / 25** |
| Surge uplift on peak and weekend | 22 / 25 | **25 / 25** |

> **Scope of this table.** It was measured on Dataset V1 (25 services, 10,000 rows), the previous generation of the data. No new sensitivity sweep was run on the current 46-service dataset. Treat it as evidence about the architecture, not as a measurement of the current model.

## 7. Models and hyperparameters

Both models were trained on the same data with `random_state=42`, so the split is identical: 10,500 training rows, 2,250 validation rows and 2,250 test rows. Every comparison in this document is made on those same test rows.

### Random Forest

Search: `GridSearchCV`, 3-fold `KFold`, 576 candidate combinations, 1,728 fits.

```text
n_estimators      = 300
max_depth         = 30
min_samples_split = 2
min_samples_leaf  = 2
max_features      = None
```

Cross-validated score: **7.61%** MAPE on the base price.

### XGBoost

Search: `RandomizedSearchCV`, 3-fold `KFold`, 40 candidate combinations, 120 fits.

```text
n_estimators      = 700
max_depth         = 6
learning_rate     = 0.05
min_child_weight  = 7
subsample         = 0.9
colsample_bytree  = 0.7
gamma             = 0.3
reg_alpha         = 0.1
reg_lambda        = 10
```

Cross-validated score: **6.76%** MAPE on the final price, after the distance fee is added.

> **The two CV scores are not the same metric.** Random Forest was tuned on MAPE of the base price (7.61%); XGBoost was tuned on MAPE of the final price including distance (6.76%). Do not compare them to each other. Compare the test figures in the next section, which are computed the same way on the same rows.

## 8. Training and evaluation

### Random Forest

| Split | Samples | MAE (EGP) | RMSE (EGP) | MAPE | R2 |
| :--- | :---: | :---: | :---: | :---: | :---: |
| Training | 10,500 | 51.50 | 85.66 | 6.33% | 0.9858 |
| Validation | 2,250 | 54.80 | 91.71 | 6.79% | 0.9833 |
| **Final Test** | **2,250** | **54.31** | **88.60** | **6.82%** | **0.9844** |

The gap between training (6.33%) and test (6.82%) is small, so there is no visible overfitting.

### XGBoost

| Split | Samples | MAE (EGP) | RMSE (EGP) | MAPE | WAPE | R2 |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: |
| Training | 10,500 | 52.02 | 86.04 | 6.46% | 6.33% | 0.9857 |
| Validation | 2,250 | 54.30 | 91.29 | 6.72% | 6.71% | 0.9835 |
| **Final Test** | **2,250** | **53.62** | **87.45** | **6.76%** | **6.53%** | **0.9848** |

Same pattern: training 6.46%, test 6.76%.

### Head to head on the 2,250 test rows

| Metric | Random Forest | XGBoost |
| :--- | :---: | :---: |
| MAE (EGP) | 54.31 | 53.62 |
| RMSE (EGP) | 88.60 | 87.45 |
| MAPE | 6.82% | 6.76% |
| R2 | 0.9844 | 0.9848 |
| Best CV score | 7.61% base-price MAPE | 6.76% hybrid MAPE |

The gap in MAPE is 0.06 percentage points, smaller than the sampling noise of the test set, so the honest reading is that the two models are equivalent. Do not claim one is better than the other.

What does separate them is the complexity each search chose. Random Forest settled on `max_depth = 30`, effectively an unregularised tree. XGBoost settled on `max_depth = 6` with `gamma = 0.3` and `reg_lambda = 10`, tightly constrained. One model free, one model constrained, both stopping at the same error. That is the strongest argument that the ceiling sits in the data.

## 9. Performance by service category

| Service_Category | Test samples | RF MAE (EGP) | RF MAPE | XGB MAE (EGP) | XGB MAPE |
| :--- | :---: | :---: | :---: | :---: | :---: |
| Carpentry | 227 | 22.47 | 6.71% | 21.53 | 6.44% |
| Electricity | 475 | 28.01 | 6.99% | 28.49 | 7.14% |
| HVAC | 677 | 107.99 | 6.50% | 106.55 | 6.41% |
| Other_Home_Services | 166 | 45.04 | 7.07% | 43.34 | 6.83% |
| Plumbing | 705 | 32.92 | 6.98% | 32.46 | 6.92% |

HVAC carries the highest MAE, around 107 EGP, because its jobs are far more expensive, yet its relative error of 6.4% is better than average. This is why MAE in EGP has to be read alongside MAPE, never on its own.

## 10. Performance by zone class

| Zone_Class | Test samples | RF MAE (EGP) | RF MAPE | XGB MAE (EGP) | XGB MAPE |
| :--- | :---: | :---: | :---: | :---: | :---: |
| Class_A | 455 | 60.14 | 6.69% | 58.84 | 6.51% |
| Class_B | 658 | 56.93 | 6.59% | 56.87 | 6.63% |
| Class_C | 689 | 53.26 | 7.00% | 52.72 | 6.96% |
| Class_D | 448 | 46.17 | 7.01% | 44.91 | 6.87% |

The spread across zones is narrow, from 6.51% to 7.01%. No zone is a failure case for either model.

## 11. Pricing consistency

A direct test of the pricing rules: one service, held at the median `Distance_KM`, while the zone and the peak and weekend flags change. Prices should rise from Class_D to Class_A, rise during peak hours, and rise at weekends.

### XGBoost: predicted price in EGP

| Peak / Weekend | Class_A | Class_B | Class_C | Class_D |
| :--- | :---: | :---: | :---: | :---: |
| Peak 0, Weekend 0 | 270.41 | 240.62 | 214.56 | 192.12 |
| Peak 0, Weekend 1 | 309.98 | 275.80 | 243.91 | 213.04 |
| Peak 1, Weekend 0 | 324.87 | 288.58 | 248.69 | 220.65 |
| Peak 1, Weekend 1 | 367.34 | 329.14 | 283.42 | 252.20 |

The values cover a single service: the most frequent category and the most frequent service in the dataset. This table is produced by the XGBoost script only; the Random Forest script does not print it.

Every row and column moves in the expected direction. The higher zone costs more, peak adds, the weekend adds, and both together are the most expensive case. The rules hold.

## 12. Feature importance

Permutation importance on the validation set, mean followed by standard deviation. Each value is how much MAPE worsens when that feature is shuffled.

| Feature | Random Forest | XGBoost |
| :--- | :---: | :---: |
| Service_Category | 0.8678 +/- 0.0132 | 0.7559 +/- 0.0103 |
| Sub_Category | 0.3131 +/- 0.0054 | 0.3943 +/- 0.0079 |
| Zone_Class | 0.0983 +/- 0.0014 | 0.0992 +/- 0.0015 |
| Is_Peak_Hour | 0.0341 +/- 0.0007 | 0.0351 +/- 0.0009 |
| Distance_KM | 0.0300 +/- 0.0010 | 0.0302 +/- 0.0011 |
| Is_Weekend | 0.0140 +/- 0.0008 | 0.0143 +/- 0.0009 |

> **Read the two category rows together.** `Service_Category` and `Sub_Category` are correlated: the trade and the service describe the same information at two levels. The importance of `Service_Category` is high because shuffling it produces impossible combinations, such as an air-conditioning service sitting inside the plumbing trade. The number does not mean the trade matters more than the service, and it should never be quoted on its own.

`Zone_Class` has clear importance, around 0.10, which makes sense because the price gap between districts is real. `Is_Peak_Hour` and `Is_Weekend` are lower because their effect is a small fraction of the total price. `Distance_KM` scores low because it never enters the tree: its effect arrives through the distance rule applied outside the model.

## 13. Limitations and assumptions

1. **Zone distribution is an assumption, not a source.** The proportions 0.20 / 0.30 / 0.30 / 0.20 for Class_A, Class_B, Class_C and Class_D were set by the project owner. No Egyptian study supplies this distribution. The defensible phrasing is that these are the expected request shares on the platform, and that population distribution is different. This is the weakest point in the work, so state it before anyone asks.
2. **The 6.8% is close to the data ceiling.** Generation injects roughly 8% noise, and the mean absolute error expected from noise at that level is about 6.4%. The model is near the lowest error the data allows without reducing the noise itself.
3. **A small leak from request timing.** Peak and weekend multiply the distance fee as well, and training subtracts the distance fee afterwards, so a small part of that multiplication remains inside the target. It is a fixed bias that does not disappear, and it explains part of the 6.8%.
4. **The categorical features are correlated.** `Service_Category` and `Sub_Category` describe the same information at two levels, so shuffling either one alone produces impossible combinations. The importance of `Service_Category` (0.8678 in Random Forest, 0.7559 in XGBoost) cannot be read in isolation.
5. **The two models are equivalent.** The difference in test MAPE is 0.06 percentage points, smaller than the sampling noise of 2,250 test rows, roughly 49 rows per service.
6. **R2 improved for a reason other than accuracy.** It moved from 0.9709 to 0.9848 because the price range widened after air-conditioning jobs entered the dataset with their own prices, not because the model became more accurate. The evidence is that MAPE barely moved: 6.78% before, 6.76% now.
7. **MAE is not comparable with the previous version.** It went from 22.63 EGP to 54.31 EGP because prices themselves are higher, not because the model got worse.
8. **One duplicate row.** The 15,000-row dataset contains one duplicate. It has no measurable effect on training or evaluation.

## 14. Reproducing the results

Requirements: `pandas`, `scikit-learn`, `xgboost`, `joblib`. Both scripts read `sany3y_synthetic_dataset_v1.csv` from the working directory.

```bash
# Random Forest: grid search, evaluation, writes to models/
python Random_Forest2.py

# XGBoost: randomized search, evaluation, writes to models/ and reports/
python XGBoost.py
```

## 15. Output files

| Path | Description |
| :--- | :--- |
| `models/sany3y_hybrid_model.joblib` | Random Forest: fitted pipeline plus distance settings (1.5 km free, 5 EGP per km) |
| `models/hybrid_xgboost_model.joblib` | XGBoost: same bundle, same distance settings |


---

Figures from the 8 December 2026 runs on 15,000 rows.
