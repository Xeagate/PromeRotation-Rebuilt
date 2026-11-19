# GitHub Actions Runner Allocation Diagnostics

Status: **current CI runs are blocked before runner assignment; this is not a test result**

## Observed repository evidence

On 2026-11-19, the CI workflow run `44483284431` and the subsequent run `44483835306` failed across all four jobs:

- `core` (`ubuntu-latest`)
- `timeline` (`ubuntu-latest`)
- `windows-smoke` (`windows-latest`)
- `dalamud-api15` (`windows-2022`)

The GitHub Actions job API reports, for every job:

- `runner_id: 0`
- Empty `runner_name`
- `steps: []`
- Job completes in approximately 2–3 seconds.

The retry of run `44483284431` reproduced the same pattern. The new run after the MCH documentation commits also reproduced it. No checkout, SDK setup, compilation, Node validation, or test step ran.

Therefore, these failures do **not** establish a source-code or test failure. They also do not establish that the code passes.

## Triage

The repository is private. GitHub's official billing documentation states that private-repository GitHub-hosted runner usage draws from the repository owner's included compute allowance and that additional usage may be blocked when the allowance is exhausted and no valid payment method/budget permits overage.

Check the repository owner's GitHub **Settings → Billing and licensing → Usage** (or the billing overview) for:

1. Included compute usage and whether it is exhausted or blocked.
2. Any spending limit or budget that blocks additional usage.
3. Failed or overdue payments or account restrictions.
4. The next included-usage reset date.

The connected GitHub repository API used for this project does not expose the account's billing dashboard, so this repository-side inspection cannot confirm the billing cause. A GitHub Actions service incident is another possible cause; compare with the official GitHub Status page before attributing the failure.

Official reference: https://docs.github.com/en/billing/concepts/product-billing/github-actions

## Safe recovery choices

- If included usage is exhausted, wait for the billing-cycle reset or adjust the account's billing configuration only if the owner independently chooses to incur additional charges.
- A self-hosted runner can execute the private repository's CI without consuming GitHub-hosted runner minutes, but it requires installing and securing the runner on a machine controlled by the repository owner.
- Standard GitHub-hosted runners for public repositories have different billing treatment. Do not change this private repository's visibility merely to bypass CI billing; first review whether its source and history are safe to publish.

Do not repeatedly rerun jobs while the same pre-runner failure persists. Do not weaken or skip the build/test jobs and call the result a pass.

## Release gate

Until a run has nonzero runner IDs, nonempty steps, and successful conclusions for the required jobs, the current source changes remain **unverified by CI**. Local verification is also unavailable in the current editing environment because the .NET SDK is not installed.
