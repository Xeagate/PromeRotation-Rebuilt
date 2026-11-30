# Xaiver MCH rotation API — independent PromeRotation-style lanes

## Source review (2026-11-30)
- [PromeRotation RotationTemplate README](https://github.com/PromeRotation/RotationTemplate): coordinator, ordered GCD and oGCD resolvers, opener, event handler, QT/settings, job helper.
- [PromeRotation RotationTemplate InitRotation](https://github.com/PromeRotation/RotationTemplate/blob/main/initACR/Init/InitRotation.cs): the sample coordinator has NextGcd/NextOffGcd and traces, but is a template with TODOs.
- [PromeRotation API docs index](https://github.com/PromeRotation/PromeRotation-Docs/blob/main/API/README.md): public API documentation is partly a category skeleton; public types alone are not guaranteed stable.
- [PromeRotation SDK API15](https://github.com/PromeRotation/PromeRotation-SDK/tree/api15): explicitly targets XIVLauncherCN, not validated as a Global-client runtime/ACR contract.

## Implemented architecture
- `IXaiverSemanticRotation`: independent host-neutral rotation evaluation contract.
- `XaiverMachinistSemanticRotation`: wraps the existing MCH planner with separate GCD and oGCD outputs and the selected preparatory tool.
- `XaiverSemanticDecision`: evaluation lane, selected semantic intent, and a human-readable reason.
- Regression coverage: single-target Reassemble+Drill, one-slot oGCD suppression, AoE Overheat, no combat and invalid Heat.

## Intentional exclusions
This is **not** an implementation of PromeRotation's `IRotation`, `IDecisionResolver` or `PAction`. No borrowed source implementation, no CN-specific NuGet SDK dependency, no invented Global API signatures, no direct game process memory access or unattended action submission. It cannot register with the host or perform an actual live rotation.

## Next Global integration gates
1. Confirm an actual supported Global-compatible ACR host and versioned registration/lifecycle API.
2. Verify source-attributed, patch-specific MCH action/status data and read-only client data interfaces.
3. Implement scoped adapter lifecycle and test in the user's Global installation.
