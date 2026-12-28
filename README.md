# fugacity-thermo

Thermodynamic property library and vapor-liquid equilibrium (VLE) engine for [Fugacity](https://fugacity.io), written in [Blood](https://github.com/anomalyco/blood).

This repository exposes the thermodynamic equations, pure-component constants, binary interaction parameter (BIP) tables, phase-stability and flash routines, and external verification benchmarks so engineers can audit every calculation directly.

## Implemented Models (`thermo.blood`)

- **36-component industrial library:** Light hydrocarbons (C1–C8), olefins, aromatics, acid/permanent gases ($\text{H}_2$, $\text{N}_2$, $\text{CO}_2$, $\text{CO}$, $\text{H}_2\text{S}$, $\text{NH}_3$), water, alcohols, ketones, acids, esters, and polar solvents. Pure-component constants ($T_c, P_c, \omega, M_w, T_b, \Delta H_{\text{vap}}$, Antoine) are sourced from NIST Chemistry WebBook and $C_p^{\text{ig}}(T)$ polynomials ($T_{\text{ref}} = 298.15\text{ K}$) from Poling/Prausnitz 5th Ed.
- **Peng-Robinson EOS (1976):** Analytical Cardano/Vieta cubic $Z$ solver with Newton polish, van der Waals one-fluid mixing rules with a 12-pair literature $k_{ij}$ lookup table (`0.0` otherwise), fugacity coefficients $\ln \varphi_i$, enthalpy departure $h^{\text{dep}}$, Michelsen tangent-plane phase stability, and PT / PH flash.
- **NRTL (Renon-Prausnitz 1968):** Activity coefficients $\ln \gamma_i$ with $\tau_{ij} = a_{ij} + b_{ij}/T$ and a 10-pair DECHEMA binary table (`(0, 0, 0.3)` otherwise), Antoine vapor pressure, ideal vapor phase ($\varphi^V = 1$), and Watson $\Delta H_{\text{vap}}(T)$.
- **Stage calculation audit (`inspect_stage_thermo`):** Returns intermediate $K_i$, $\varphi_i^L / \gamma_i$, $\varphi_i^V$, $P_i^{\text{sat}}$, $Z^L, Z^V$, $h^L, h^V, h^{\text{dep}}$, and component fugacities $f_i^L, f_i^V$ for direct hand-checking.

## Verification

| Check | Result | Reference |
| --- | --- | --- |
| Propane $P_{\text{sat}}$ at `300.0 K` (PR-EOS) | `9.9778 bar` | `9.9740 bar` (NIST WebBook, `+0.04%`) |
| Ethanol–Water azeotrope at `1 atm` (NRTL) | `89.43 mol% · 78.17 °C` | `89.4 mol% · 78.2 °C` (DECHEMA / Perry's) |
| PT / PH flash round-trip & mass conservation | `< 1e-12` residual | Property tests (`std.Tape`) + unit tests |
| 5 column presets (`.dwxmz` files in `benchmarks/dwsim/`) | `0.05%–0.24%` duty error | DWSIM 11.1.0 (`benchmarks/dwsim/results.txt`) |

## Build & Test

Requires Blood `0.0.23+` and Clang 16+ (`clang` + `lld`).

```sh
blood check && blood lint && blood test
```

## Licensing

`fugacity-thermo` is dual-licensed:

1. **GNU Affero General Public License v3.0 (AGPL-3.0):** See [LICENSE](LICENSE). Free to read, audit, run, modify, and use in open-source projects or internal engineering verification under the terms of AGPL-3.0.
2. **Commercial License:** Required if you wish to embed or integrate `fugacity-thermo` into a closed-source product or commercial hosted service without the copyleft obligations of AGPL-3.0. Contact `feedback@fugacity.io` for commercial licensing.
