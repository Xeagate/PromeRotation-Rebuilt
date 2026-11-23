# GitHub Actions Runner Allocation Diagnostics

Status: **CI still fails before runner assignment; no build or test step has executed**

## Latest repository evidence

On 2026-11-23, the latest checked CI run `45114594761` for commit `a56c928e24b6028d9d41367a51a8f440f4fa6596` failed across all four jobs. The same runner-allocation pattern is also present in run `45114172930` for commit `9034d31a1c7d0c011394af41a0b30eb9737cd663`:

- `core` (`ubuntu-latest`)
- `timeline` (`ubuntu-latest`)
- `windows-smoke` (`windows-latest`)
- `dalamud-api15` (`windows-2022`)

The GitHub Actions job API reports, for every job:

- `runner_id: 0`
- Empty `runner_name`
- `steps: []`
- Completion in approximately 2 seconds.

The same pattern is present across the immediately preceding commits and retries. No checkout, SDK setup, compilation, Node validation, or test step ran. These records do not establish either a source-code failure or a passing build.

## Public service status cross-check

The official [GitHub Status page](https://www.githubstatus.com/) was checked on 2026-11-23. It reported **All Systems Operational**, with Actions marked Operational and no incident reported for November 23.

This makes a currently declared broad GitHub Actions outage less likely, but it does not rule out an account-, repository-, or runner-pool-specific issue. No root cause can be confirmed from the repository job records alone.

## Account-level checks

The repository is private. GitHub's official [Actions billing documentation](https://docs.github.com/en/billing/concepts/product-billing/github-actions) explains that standard hosted runner usage for private repositories draws from the repository owner's included compute usage. If the included amount is consumed and there is no valid payment method, usage is blocked; configured budgets can also limit additional spending.

The repository connector cannot read the owner's billing dashboard, so none of the following is confirmed:

1. Whether the included compute allowance is exhausted.
2. Whether a budget or spending limit blocks usage.
3. Whether the account has a valid payment method or account restriction.
4. Whether the repository's Actions policy or hosted runner availability is restricted.

The repository owner can inspect **Settings → Billing and licensing → Usage** and the associated budgets/spending controls. Do not enable paid overage unless the owner independently chooses to incur those charges.

## Safe recovery choices

- If included usage is exhausted, wait for the billing-cycle reset or review billing configuration.
- A self-hosted runner can execute this private repository's CI without consuming GitHub-hosted runner minutes, but it requires installation and security maintenance on a machine controlled by the repository owner.
- Do not make the repository public merely to bypass billing; first review whether its source, history, and metadata are safe to publish.
- Do not keep rerunning jobs while they fail before runner assignment. Do not weaken or skip build/test jobs and call the result a pass.

## Release gate

Until a run has nonzero runner IDs, nonempty steps, and successful conclusions for all required jobs, the current source changes remain **unverified by CI**. Local verification is also unavailable in the current editing environment because the .NET SDK is not installed.
